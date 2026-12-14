#!/usr/bin/env -S dotnet --
#:package Microsoft.CodeAnalysis.CSharp@5.12.0

// Compiles every ```csharp block in docs/ with the C# compiler (Roslyn) and reports
// errors with the Markdown file and line, so a broken example fails CI.
//
//   dotnet run scripts/check-examples.cs            check all blocks
//   dotnet run scripts/check-examples.cs -- -v      also list the blocks that passed
//
// Most blocks are fragments, so each one is put together like this before it compiles:
//   - top-level statements stay at the top, type declarations move below them,
//     and loose members (methods, properties) go into a class or become local functions
//   - types declared in earlier blocks on the same page are available, as they are to a reader
//   - shared stand-ins (Person, Order, names, ...) come from scripts/examples/Prelude.cs,
//     unless the block or an earlier block declares a type with the same name
//   - any other name the block uses but never declares gets a stand-in of type dynamic,
//     so a misspelled variable name is not caught; type and syntax errors are
// Skip a block with ```csharp nocheck, and skip blocks with #: directives (file-based apps).
// An error on a line whose comment says "Error:" is expected and does not fail the check.
//
// One rule checks each block exactly as published, before any of the steps above:
// statements must come before type declarations (CS8803), so a copied block that
// is pasted into Program.cs does not fail on its order. Member fragments with
// `public` (CS0106 when pasted next to statements) are not checked here.
//
// Another rule (WIDTH) keeps code lines from wrapping on a desktop screen. Every
// line of every code block, in any language, has at most 66 characters in the
// pages directly in docs/, so it fits the code column on a desktop (on a phone,
// long lines still wrap). In docs/typescript/ the limit is 50 characters, so a
// line fits its column at 1280 px, where a TypeScript block and a C# block sit
// side by side. A tab counts as 4 characters. A longer line fails its block,
// even a block that is skipped. Put a long trailing comment on its own line
// above the code, or break the line. A comment with "Error:" must stay on its
// line, so make that comment shorter.

using System.Text;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

var verbose = args.Contains("-v");
var root = Directory.GetCurrentDirectory();
while (!Directory.Exists(Path.Combine(root, "docs")) && Path.GetDirectoryName(root) is { } parent) root = parent;
var docsDir = Path.Combine(root, "docs");

var parseOptions = new CSharpParseOptions(LanguageVersion.Preview);
var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
    .Split(Path.PathSeparator)
    .Where(p => Path.GetFileName(p) is var n && (n.StartsWith("System.") || n is "mscorlib.dll" or "netstandard.dll" or "Microsoft.CSharp.dll" or "Microsoft.Win32.Primitives.dll"))
    .Select(p => (MetadataReference)MetadataReference.CreateFromFile(p))
    .ToList();

const string GlobalUsings = """
    global using System;
    global using System.Collections.Concurrent;
    global using System.Collections.Generic;
    global using System.IO;
    global using System.Linq;
    global using System.Net.Http;
    global using System.Net.Http.Json;
    global using System.Numerics;
    global using System.Runtime.CompilerServices;
    global using System.Text;
    global using System.Text.Json;
    global using System.Text.RegularExpressions;
    global using System.Threading;
    global using System.Threading.Tasks;
    global using static __Stubs;
    """;

// Shared stand-in types, one per top-level declaration, so a block can override any of them.
var preludeFile = Path.Combine(root, "scripts", "examples", "Prelude.cs");
var preludeRoot = File.Exists(preludeFile) ? CSharpSyntaxTree.ParseText(File.ReadAllText(preludeFile), parseOptions).GetCompilationUnitRoot() : null;
// Typed stand-in variables (names, person, client...) from the __Stubs class in the prelude
var preludeFields = preludeRoot?.Members.OfType<ClassDeclarationSyntax>().FirstOrDefault(c => c.Identifier.Text == "__Stubs")?.Members
    .OfType<FieldDeclarationSyntax>()
    .Select(f => (Name: f.Declaration.Variables[0].Identifier.Text,
                  TypeNames: f.Declaration.Type.DescendantNodesAndSelf().OfType<SimpleNameSyntax>().Select(n => n.Identifier.Text).ToHashSet(),
                  Text: f.ToFullString().Trim()))
    .ToList() ?? [];
var preludeMethods = preludeRoot?.Members.OfType<ClassDeclarationSyntax>().FirstOrDefault(c => c.Identifier.Text == "__Stubs")?.Members
    .OfType<MethodDeclarationSyntax>().Select(m => m.ToFullString().Trim()).ToList() ?? [];
var preludeStubNames = preludeFields.Select(f => f.Name).ToHashSet();
var preludeTypes = File.Exists(preludeFile)
    ? CSharpSyntaxTree.ParseText(File.ReadAllText(preludeFile), parseOptions).GetCompilationUnitRoot().Members
        .OfType<BaseTypeDeclarationSyntax>().Where(t => t.Identifier.Text != "__Stubs").ToDictionary(t => t.Identifier.Text, t => t.ToFullString())
    : [];
preludeTypes = preludeTypes.Concat(File.Exists(preludeFile)
    ? CSharpSyntaxTree.ParseText(File.ReadAllText(preludeFile), parseOptions).GetCompilationUnitRoot().Members
        .OfType<DelegateDeclarationSyntax>().Select(d => KeyValuePair.Create(d.Identifier.Text, d.ToFullString()))
    : []).ToDictionary();

var blocks = new List<Block>();
// Code blocks in other languages (bash, xml...), checked only for their width
var otherBlocks = new List<Block>();
foreach (var file in Directory.EnumerateFiles(docsDir, "*.md", SearchOption.AllDirectories).Order())
{
    var rel = Path.GetRelativePath(root, file).Replace('\\', '/');
    var lines = File.ReadAllLines(file);
    for (var i = 0; i < lines.Length; i++)
    {
        var open = Regex.Match(lines[i], @"^```(\w*)(.*)$");
        if (!open.Success) continue;
        var start = i + 2; // 1-based line of the first code line
        var code = new List<string>();
        for (i++; i < lines.Length && !lines[i].StartsWith("```"); i++) code.Add(lines[i]);
        var block = new Block(rel, start, code, open.Groups[2].Value);
        if (open.Groups[1].Value == "csharp") blocks.Add(block);
        else otherBlocks.Add(block);
    }
}

var failed = 0;
var skipped = 0;
// Types declared in earlier blocks of the same page are visible to later blocks,
// the way a reader sees them: Dog is declared once and used further down.
var fileTypes = new Dictionary<string, Dictionary<string, string>>();
foreach (var block in blocks)
{
    if (!fileTypes.TryGetValue(block.File, out var earlierTypes)) fileTypes[block.File] = earlierTypes = [];
    var contextTypes = new Dictionary<string, string>(earlierTypes);
    var tooWide = TooWide(block);
    if (block.Meta.Contains("nocheck") || block.Lines.Any(l => l.StartsWith("#:")))
    {
        // A skipped block is not compiled, but its lines still have to fit.
        if (tooWide.Count == 0)
        {
            skipped++;
            continue;
        }
        failed++;
        Report(tooWide);
        continue;
    }
    var blockChunks = Split(block);
    var ns = FileNamespace(blockChunks);
    foreach (var (name, text) in DeclaredTypes(string.Join("\n", blockChunks.Where(c => c.Kind == Kind.Type).SelectMany(c => c.Text))))
        if (!Regex.IsMatch(text, @"\bpartial\b")) earlierTypes[name] = ns is null ? text : $"namespace {ns} {{\n{text}\n}}";
    var errors = tooWide.Concat(OrderAsPublished(block)).Concat(Check(block, contextTypes)).ToList();
    if (errors.Count == 0)
    {
        if (verbose) Console.WriteLine($"ok   {block.File}:{block.Start}");
        continue;
    }
    failed++;
    Report(errors);
}

// Blocks in other languages have only the width rule.
var otherFailed = 0;
foreach (var block in otherBlocks)
{
    var tooWide = TooWide(block);
    if (tooWide.Count == 0) continue;
    otherFailed++;
    Report(tooWide);
}

if (otherFailed > 0)
    Console.WriteLine($"\nOther code blocks with lines that are too long: {otherFailed}.");
Console.WriteLine($"\n{blocks.Count} C# blocks: {blocks.Count - failed - skipped} compile, {failed} with errors, {skipped} skipped.");
return failed + otherFailed == 0 ? 0 : 1;

void Report(IEnumerable<Problem> problems)
{
    foreach (var e in problems)
    {
        Console.WriteLine($"{e.File}:{e.Line}: {e.Id} {e.Message}");
        if (Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true")
            Console.WriteLine($"::error file={e.File},line={e.Line}::{e.Id} {e.Message}");
    }
}

// The longest code line a page allows: 66 characters in docs/*.md, 50 in
// docs/typescript/*.md (one of two columns at 1280 px), no limit elsewhere.
static int? MaxWidth(string file) => file.Split('/') switch
{
    ["docs", _] => 66,
    ["docs", "typescript", _] => 50,
    _ => null,
};

// Lines longer than the page allows. A tab counts as 4 characters, and an emoji
// counts as one.
List<Problem> TooWide(Block block)
{
    if (MaxWidth(block.File) is not { } max) return [];
    return block.Lines
        .Select((text, k) => (Line: block.Start + k, Width: text.Replace("\t", "    ").EnumerateRunes().Count()))
        .Where(x => x.Width > max)
        .Select(x => new Problem(block.File, x.Line, "WIDTH",
            $"The line has {x.Width} characters, more than {max}. Put a trailing comment on its own line above the code, or break the line."))
        .ToList();
}

// The block as a reader copies it: one file, no lines moved. Only CS8803 counts here,
// because a fragment may still need types or names from earlier blocks. The parser
// reports CS8803, so no compilation is needed.
List<Problem> OrderAsPublished(Block block)
{
    var tree = CSharpSyntaxTree.ParseText(string.Join("\n", block.Lines), parseOptions);
    return tree.GetDiagnostics().Where(d => d.Id == "CS8803")
        .Select(d => new Problem(block.File, block.Start + d.Location.GetLineSpan().StartLinePosition.Line, d.Id,
            "As published, a statement comes after a type declaration. Move the types below the statements."))
        .ToList();
}

List<Problem> Check(Block block, Dictionary<string, string> contextTypes)
{
    var chunks = Split(block);
    List<Problem>? best = null;
    foreach (var membersAsLocals in new[] { false, true })
    {
        if (membersAsLocals && !chunks.Any(c => c.Kind == Kind.Member)) break;
        var stubs = new Dictionary<string, string>();
        List<Problem> problems = [];
        for (var attempt = 0; attempt < 12; attempt++)
        {
            var (compilation, tree) = Build(block, chunks, stubs, membersAsLocals, contextTypes);
            var diagnostics = compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
            var changed = false;
            foreach (var d in diagnostics)
            {
                // A name the block uses but does not declare: add a stand-in.
                if (d.Id == "CS0103" && Regex.Match(d.GetMessage(), "'(\\w+)'") is { Success: true } m && !stubs.ContainsKey(m.Groups[1].Value) && !preludeStubNames.Contains(m.Groups[1].Value))
                {
                    stubs[m.Groups[1].Value] = "dynamic";
                    changed = true;
                }
                // A lambda passed to a dynamic stand-in (people.Where(p => ...)): make it a sequence.
                else if (d.Id is "CS1977" or "CS1976" && ReceiverName(tree, d) is { } name && stubs.TryGetValue(name, out var type) && type == "dynamic")
                {
                    stubs[name] = "List<dynamic>";
                    changed = true;
                }
                else if (d.Id is "CS8133" && tree.GetRoot().FindNode(d.Location.SourceSpan).DescendantNodesAndSelf().OfType<IdentifierNameSyntax>()
                             .Select(n => n.Identifier.Text).FirstOrDefault(stubs.ContainsKey) is { } deconstructed && stubs[deconstructed] == "dynamic")
                {
                    var inForeach = tree.GetRoot().FindNode(d.Location.SourceSpan).AncestorsAndSelf().OfType<ForEachVariableStatementSyntax>().Any();
                    stubs[deconstructed] = inForeach ? "Dictionary<dynamic, dynamic>" : "(dynamic, dynamic)";
                    changed = true;
                }
            }
            if (changed) continue;
            problems = diagnostics
                .Select(d => (d, span: d.Location.GetMappedLineSpan()))
                .Where(x => x.span.HasMappedPath && x.span.Path == block.File)
                .Where(x => !ExpectedError(block, x.span.StartLinePosition.Line + 1))
                .Select(x => new Problem(block.File, x.span.StartLinePosition.Line + 1, x.d.Id, x.d.GetMessage()))
                .Concat(diagnostics
                    .Where(d => !d.Location.GetMappedLineSpan().HasMappedPath || d.Location == Location.None)
                    .Select(d => new Problem(block.File, block.Start, d.Id, d.GetMessage())))
                .DistinctBy(p => (p.Line, p.Id))
                .ToList();
            break;
        }
        if (best is null || problems.Count < best.Count) best = problems;
        if (best.Count == 0) break;
    }
    return best!;
}

(CSharpCompilation, SyntaxTree) Build(Block block, List<Chunk> chunks, Dictionary<string, string> stubs, bool membersAsLocals, Dictionary<string, string> contextTypes)
{
    var sb = new StringBuilder();
    void Emit(Chunk c, string? firstLineReplacement = null)
    {
        sb.AppendLine($"#line {c.Line} \"{block.File}\"");
        for (var k = 0; k < c.Text.Count; k++)
            sb.AppendLine(k == 0 && firstLineReplacement is not null ? firstLineReplacement : c.Text[k]);
        sb.AppendLine("#line default");
    }

    foreach (var c in chunks.Where(c => c.Kind == Kind.Using)) Emit(c);
    var statements = chunks.Where(c => c.Kind == Kind.Statement || (membersAsLocals && c.Kind == Kind.Member)).ToList();
    foreach (var c in statements)
    {
        if (c.Kind == Kind.Member)
            Emit(c, Regex.Replace(c.Text[0], @"^(\s*)((public|private|protected|internal|override|virtual|sealed|abstract|new)\s+)+", "$1"));
        else
            Emit(c);
    }
    var fileNamespace = FileNamespace(chunks);
    if (fileNamespace is not null) sb.AppendLine($"namespace {fileNamespace} {{");
    foreach (var c in chunks.Where(c => c.Kind == Kind.Type)) Emit(c);
    if (fileNamespace is not null) sb.AppendLine("}");
    var members = chunks.Where(c => c.Kind == Kind.Member && !membersAsLocals).ToList();
    if (members.Count > 0)
    {
        sb.AppendLine("public partial class __Snippet {");
        foreach (var c in members) Emit(c);
        sb.AppendLine("}");
    }

    var source = sb.ToString();
    if (Environment.GetEnvironmentVariable("CHECK_DUMP") is { } dump && block.File.EndsWith(dump.Split(':')[0]) && dump.Split(':') is [_, var at] && block.Start == int.Parse(at))
        File.WriteAllText($"/tmp/dump-{block.Start}-{membersAsLocals}.cs", source);
    var tree = CSharpSyntaxTree.ParseText(source, parseOptions, path: "snippet.cs");
    // Only types in the global namespace replace stand-ins. A Customer inside
    // namespace MyApp.Business does not hide the stand-in Customer.
    var declared = tree.GetCompilationUnitRoot().Members
        .Select(n => n switch { BaseTypeDeclarationSyntax t => t.Identifier.Text, DelegateDeclarationSyntax d => d.Identifier.Text, _ => null })
        .Where(n => n is not null).ToHashSet();
    var globalContext = contextTypes.Where(kv => !kv.Value.StartsWith("namespace ")).Select(kv => kv.Key).ToHashSet();

    var stubSource = new StringBuilder("public static partial class __Stubs {\n");
    // A typed stand-in whose type the example replaces becomes dynamic.
    foreach (var f in preludeFields)
        stubSource.AppendLine(f.TypeNames.Any(n => declared.Contains(n) || globalContext.Contains(n)) ? $"  public static dynamic {f.Name} = null!;" : "  " + f.Text);
    foreach (var m in preludeMethods) stubSource.AppendLine("  " + m);
    foreach (var (name, type) in stubs) stubSource.AppendLine($"  public static {type} {name} = default!;");
    stubSource.AppendLine("}");
    foreach (var (name, text) in contextTypes)
        if (!declared.Contains(name)) stubSource.AppendLine(text);
    // A stand-in derived type is dropped when the example replaces its base with one it
    // cannot derive from as written (abstract members, sealed, closed, a record).
    var ownTypes = DeclaredTypes(string.Join("\n", chunks.Where(c => c.Kind == Kind.Type).SelectMany(c => c.Text))).GroupBy(t => t.Name).ToDictionary(g => g.Key, g => g.Last().Text);
    string? Replacement(string name) => ownTypes.TryGetValue(name, out var t) ? t : contextTypes.TryGetValue(name, out var c) ? c : null;
    foreach (var (name, text) in preludeTypes)
    {
        if (declared.Contains(name) || globalContext.Contains(name)) continue;
        var baseNames = Regex.Match(text, @"(?:class|record|struct)\s+\w+[^:{;]*:\s*(\w+)") is { Success: true } b ? new[] { b.Groups[1].Value } : [];
        if (baseNames.Any(bn => Replacement(bn) is { } r && Regex.IsMatch(r, @"\b(abstract|sealed|closed|record|union|interface)\b"))) continue;
        stubSource.AppendLine(text);
    }

    var trees = new[]
    {
        tree,
        CSharpSyntaxTree.ParseText(GlobalUsings, parseOptions, path: "usings.cs"),
        CSharpSyntaxTree.ParseText(stubSource.ToString(), parseOptions, path: "stubs.cs"),
    };
    var kind = statements.Count > 0 ? OutputKind.ConsoleApplication : OutputKind.DynamicallyLinkedLibrary;
    var options = new CSharpCompilationOptions(kind, allowUnsafe: true, nullableContextOptions: NullableContextOptions.Enable);
    return (CSharpCompilation.Create("Example", trees, references, options), tree);
}

static string? FileNamespace(List<Chunk> chunks) =>
    chunks.Where(c => c.Kind == Kind.Skip).Select(c => Regex.Match(c.Text[0].Trim(), @"^namespace\s+([\w.]+)\s*;")).FirstOrDefault(m => m.Success)?.Groups[1].Value;

IEnumerable<(string Name, string Text)> DeclaredTypes(string source)
{
    var root = CSharpSyntaxTree.ParseText(source, parseOptions).GetCompilationUnitRoot();
    // A block that does not parse adds nothing to the page context.
    if (root.GetDiagnostics().Any(d => d.Severity == DiagnosticSeverity.Error)) return [];
    return DeclaredTypesIn(root);
}

IEnumerable<(string Name, string Text)> DeclaredTypesIn(CompilationUnitSyntax root) =>
    root.Members
        .Select(m => m switch
        {
            BaseTypeDeclarationSyntax t => (t.Identifier.Text, t.ToFullString()),
            DelegateDeclarationSyntax d => (d.Identifier.Text, d.ToFullString()),
            _ => (null!, null!),
        })
        .Where(x => x.Item1 is not null);

static string? ReceiverName(SyntaxTree tree, Diagnostic d)
{
    var node = tree.GetRoot().FindNode(d.Location.SourceSpan);
    var invocation = node.AncestorsAndSelf().OfType<InvocationExpressionSyntax>().FirstOrDefault();
    ExpressionSyntax? e = invocation?.Expression;
    while (e is MemberAccessExpressionSyntax ma) e = ma.Expression;
    while (e is InvocationExpressionSyntax inv && inv.Expression is MemberAccessExpressionSyntax inner) e = inner.Expression;
    return (e as IdentifierNameSyntax)?.Identifier.Text;
}

static bool ExpectedError(Block block, int line)
{
    var index = line - block.Start;
    return index >= 0 && index < block.Lines.Count && Regex.IsMatch(block.Lines[index], @"//.*\bError:", RegexOptions.IgnoreCase);
}

// Splits a block into top-level pieces: using directives, statements, type declarations and members.
static List<Chunk> Split(Block block)
{
    var chunks = new List<Chunk>();
    var lines = block.Lines;
    var i = 0;
    while (i < lines.Count)
    {
        if (lines[i].TrimStart().StartsWith("/*"))
        {
            while (i < lines.Count && !lines[i].Contains("*/")) i++;
            i++;
            continue;
        }
        var code = StripComment(lines[i]).Trim();
        if (code.Length == 0 || code.StartsWith("#!") || code.StartsWith("#region") || code.StartsWith("#endregion"))
        {
            i++;
            continue;
        }
        var startLine = block.Start + i;
        var text = new List<string>();
        var depth = 0;
        var inRaw = false;
        var inVerbatim = false;
        // Attributes and leading comments stay with the declaration that follows.
        while (true)
        {
            var line = lines[i];
            text.Add(line);
            var c = StripComment(line);
            var rawQuotes = Regex.Matches(line, "\"\"\"").Count;
            if (rawQuotes % 2 == 1) inRaw = !inRaw;
            if (!inRaw && rawQuotes == 0)
            {
                // A verbatim string (@"...") that runs over more than one line
                var quotes = Regex.Replace(line, "\"\"", "").Count(ch => ch == '"');
                if (!inVerbatim && Regex.IsMatch(line, "(@\\$|\\$@|@)\"") && quotes % 2 == 1) inVerbatim = true;
                else if (inVerbatim && quotes % 2 == 1) inVerbatim = false;
            }
            depth += c.Count(ch => ch is '{' or '(' or '[') - c.Count(ch => ch is '}' or ')' or ']');
            var trimmed = c.Trim();
            i++;
            if (!inRaw && !inVerbatim && depth <= 0 && (trimmed.EndsWith(';') || trimmed.EndsWith('}')) && !trimmed.StartsWith('[') && !NextContinues(lines, i)) break;
            if (i >= lines.Count) break;
        }
        var first = text.Select(l => StripComment(l).Trim()).First(l => l.Length > 0 && !l.StartsWith('['));
        chunks.Add(new Chunk(Classify(first), startLine, text));
    }
    return chunks;
}

static bool NextContinues(List<string> lines, int i)
{
    while (i < lines.Count && StripComment(lines[i]).Trim().Length == 0) i++;
    if (i >= lines.Count) return false;
    var next = StripComment(lines[i]).Trim();
    return Regex.IsMatch(next, @"^(else\b|catch\b|finally\b|while\s*\(.*\)\s*;|\.|=>|\?|:|&&|\|\||\+|where\b|when\b)");
}

static Kind Classify(string first)
{
    if (Regex.IsMatch(first, @"^(global\s+)?using\s+(static\s+)?[\w.<>, ]+(\s*=\s*[^;]+)?;$") && !Regex.IsMatch(first, @"^using\s+(var|await)\b"))
        return Kind.Using;
    if (Regex.IsMatch(first, @"^namespace\s+[\w.]+\s*;")) return Kind.Skip;
    if (Regex.IsMatch(first, @"^namespace\b")) return Kind.Type;
    var modifiers = @"((public|private|protected|internal|file|static|abstract|sealed|partial|readonly|ref|unsafe|closed|new)\s+)*";
    if (Regex.IsMatch(first, "^" + modifiers + @"(class|struct|record|interface|enum|union|delegate)\b")) return Kind.Type;
    if (Regex.IsMatch(first, @"^(public|private|protected|internal|override|virtual|abstract|extern|required|event|const|~)\b")
        || Regex.IsMatch(first, @"^(static|async|unsafe|readonly)\b")
        || Regex.IsMatch(first, @"^\w[\w<>,\[\]?. ]*\s+(operator|this)\b"))
        return Kind.Member;
    return Kind.Statement;
}

static string StripComment(string line)
{
    var inString = false;
    for (var k = 0; k < line.Length - 1; k++)
    {
        if (line[k] == '"') inString = !inString;
        if (!inString && line[k] == '/' && line[k + 1] == '/') return line[..k];
    }
    return line;
}

record Block(string File, int Start, List<string> Lines, string Meta);
record Chunk(Kind Kind, int Line, List<string> Text);
record Problem(string File, int Line, string Id, string Message);
enum Kind { Using, Statement, Type, Member, Skip }
