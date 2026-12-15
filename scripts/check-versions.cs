#!/usr/bin/env -S dotnet --
#:package Microsoft.CodeAnalysis.CSharp@5.12.0

// Checks the before and after code of every feature in data/csharp-features.json against
// the C# version the feature belongs to, so the versions page can say "needs C# 10" and prove it.
//
//   dotnet run scripts/check-versions.cs            check all features
//   dotnet run scripts/check-versions.cs -- -v      also list the features that passed
//   dotnet run scripts/check-versions.cs -- <id>    check one feature and print every diagnostic
//
// For a feature of version N (and the version P just before it):
//   - "after" must compile with LangVersion N
//   - "after" must NOT compile with LangVersion P, unless the feature sets "check": "none"
//     (library or runtime features with no compiler gate). Usually an error names the version
//     ("... is not available in C# P. Please use language version N or greater"); when a new
//     keyword only fails to parse on P, the feature is listed at the end to check by hand.
//   - "before", when present, must compile with LangVersion P
//   - "agent.code", the short form of "after" in the agent skill (skills/modern-csharp/SKILL.md),
//     must compile with LangVersion N and, like "after", not with P. It compiles as a program, so it
//     can start with top-level statements; a snippet with declarations only needs no Main.
// Each snippet is compiled on its own as a library (or as a program with "output": "exe"),
// with unsafe code allowed and a few common usings added after any global usings at the top.

using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

var verbose = args.Contains("-v");
var only = args.FirstOrDefault(a => !a.StartsWith('-'));
var root = Directory.GetCurrentDirectory();
while (!File.Exists(Path.Combine(root, "data", "csharp-features.json")) && Path.GetDirectoryName(root) is { } parent) root = parent;
var dataFile = Environment.GetEnvironmentVariable("FEATURES_FILE") is { Length: > 0 } custom ? custom : Path.Combine(root, "data", "csharp-features.json");
if (!File.Exists(dataFile)) { Console.Error.WriteLine("data/csharp-features.json not found"); return 2; }

string[] order = ["5", "6", "7", "7.1", "7.2", "7.3", "8", "9", "10", "11", "12", "13", "14", "15"];
string[] prelude = ["using System;", "using System.Collections.Generic;", "using System.Linq;", "using System.Text;", "using System.Threading.Tasks;"];

var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
    .Split(Path.PathSeparator)
    .Where(p => Path.GetFileName(p) is var n && (n.StartsWith("System.") || n is "mscorlib.dll" or "netstandard.dll" or "Microsoft.CSharp.dll" or "Microsoft.Win32.Primitives.dll"))
    .Select(p => (MetadataReference)MetadataReference.CreateFromFile(p))
    .ToList();

using var doc = JsonDocument.Parse(File.ReadAllText(dataFile), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
var features = doc.RootElement.GetProperty("features").EnumerateArray().ToList();

int passed = 0, failed = 0;
(int At, int Count) inserted = (0, 0);
var weak = new List<string>();
var ids = new HashSet<string>();
foreach (var f in features)
{
    var id = Str(f, "id") ?? "(no id)";
    if (only is not null && id != only) continue;
    var problems = new List<string>();
    if (!ids.Add(id)) problems.Add("duplicate id");

    var version = Str(f, "version");
    var at = Array.IndexOf(order, version);
    if (at < 1) { Report(id, version, [$"unknown version \"{version}\" (use one of {string.Join(", ", order[1..])})"]); failed++; continue; }
    var prev = order[at - 1];
    var exe = Str(f, "output") == "exe";
    var gate = Str(f, "check") != "none";
    var after = Str(f, "after");
    var before = Str(f, "before");

    if (string.IsNullOrWhiteSpace(after)) problems.Add("no \"after\" code");
    else
    {
        var onN = Compile(after, version!, exe);
        if (onN.Count > 0) problems.Add($"after does not compile with C# {version}:\n" + Lines(onN));
        var onP = Compile(after, prev, exe);
        if (gate)
        {
            if (onP.Count == 0) problems.Add($"after also compiles with C# {prev}, so the version is not proven (set \"check\": \"none\" only for features with no compiler gate)");
            else if (!onP.Any(d => d.GetMessage().Contains("language version", StringComparison.OrdinalIgnoreCase) || d.GetMessage().Contains("is not available in C#")))
                weak.Add($"{id} (C# {version}): fails on C# {prev} with {onP[0].Id}, not with a language-version error");
        }
        if (only is not null) { Console.WriteLine($"-- after, C# {version}:\n{Lines(onN)}\n-- after, C# {prev}:\n{Lines(onP)}"); }
    }
    if (!string.IsNullOrWhiteSpace(before))
    {
        var b = Compile(before, prev, exe);
        if (b.Count > 0) problems.Add($"before does not compile with C# {prev}:\n" + Lines(b));
        if (only is not null) Console.WriteLine($"-- before, C# {prev}:\n{Lines(b)}");
    }

    var agentCode = f.TryGetProperty("agent", out var agent) && agent.ValueKind == JsonValueKind.Object ? Str(agent, "code") : null;
    if (agentCode is not null)
    {
        var a = Compile(agentCode, version!, exe: true, needsMain: false);
        if (a.Count > 0) problems.Add($"agent.code does not compile with C# {version}:\n" + Lines(a));
        var aP = Compile(agentCode, prev, exe: true, needsMain: false);
        if (gate && aP.Count == 0) problems.Add($"agent.code also compiles with C# {prev}, so it does not show the C# {version} syntax");
        if (only is not null) Console.WriteLine($"-- agent.code, C# {version}:\n{Lines(a)}\n-- agent.code, C# {prev}:\n{Lines(aP)}");
    }

    if (problems.Count == 0) { passed++; if (verbose || only is not null) Console.WriteLine($"ok    C# {version,-4} {id}"); }
    else { failed++; Report(id, version, problems); }
}

if (weak.Count > 0) { Console.WriteLine("Proven by a parse error instead of a language-version error (a new keyword or syntax), check by hand:"); foreach (var w in weak) Console.WriteLine("    " + w); }
if (only is not null && passed + failed == 0) { Console.Error.WriteLine($"No feature with id \"{only}\""); return 2; }
Console.WriteLine($"{passed + failed} features: {passed} pass, {failed} fail");
return failed == 0 ? 0 : 1;

List<Diagnostic> Compile(string code, string langVersion, bool exe, bool needsMain = true)
{
    if (!LanguageVersionFacts.TryParse(langVersion, out var lv)) throw new InvalidOperationException($"Roslyn does not know C# {langVersion}");
    var lines = code.Replace("\r\n", "\n").Split('\n').ToList();
    var insertAt = 0;
    while (insertAt < lines.Count && (lines[insertAt].TrimStart().StartsWith("global using") || lines[insertAt].TrimStart().StartsWith("//") || lines[insertAt].Trim().Length == 0 || lines[insertAt].TrimStart().StartsWith("#nullable")))
        insertAt++;
    // only skip past global usings; if none were found, the prelude goes first
    if (!lines.Take(insertAt).Any(l => l.TrimStart().StartsWith("global using"))) insertAt = 0;
    var existing = new HashSet<string>(lines.Select(l => l.Trim()));
    var added = prelude.Where(u => !existing.Contains(u)).ToList();
    lines.InsertRange(insertAt, added);
    inserted = (insertAt, added.Count);
    var tree = CSharpSyntaxTree.ParseText(string.Join('\n', lines), new CSharpParseOptions(lv));
    var compilation = CSharpCompilation.Create("Feature", [tree], references,
        new CSharpCompilationOptions(exe ? OutputKind.ConsoleApplication : OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));
    // CS5001: a program with no Main, which a snippet of declarations only does not need
    return compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error && (needsMain || d.Id != "CS5001")).ToList();
}

// Line numbers as in the snippet, without the usings the checker added.
string Lines(List<Diagnostic> ds) => ds.Count == 0 ? "    (no errors)" : string.Join('\n', ds.Take(6).Select(d =>
{
    var line = d.Location.GetLineSpan().StartLinePosition.Line;
    if (line >= inserted.At + inserted.Count) line -= inserted.Count;
    return $"    {d.Id} line {line + 1}: {d.GetMessage()}";
}));
static string? Str(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
static void Report(string id, string? version, List<string> problems)
{
    Console.WriteLine($"FAIL  C# {version,-4} {id}");
    foreach (var p in problems) Console.WriteLine("    " + p.Replace("\n", "\n    "));
}
