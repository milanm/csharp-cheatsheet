// The grader. For one task and one folder with the agent's result, it:
//   build     builds each project with `dotnet build`, on the settings the folder has now
//   feature   looks for the task's target feature in the Roslyn syntax tree (not with a text search)
//   ceiling   compiles the agent's C# files with the project's ORIGINAL C# version (from task.json)
//             and with the newest version; errors that only appear on the original version mean
//             the code uses something above the project's ceiling
//   settings  checks that LangVersion and the target framework are what the task started with
//   asserts   compiles check/Check.cs with the agent's code and runs it
//   scope     (control tasks) checks that only the allowed files and members changed
// A check that does not apply to a task is "n/a". A run passes when no check fails.

using System.Diagnostics;
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json.Nodes;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

sealed class CheckOutcome
{
    public string Status { get; set; } = "n/a";
    public List<string> Messages { get; } = [];

    public void Fail(string message) { Status = "fail"; Messages.Add(message); }
    public void Pass(string? message = null) { if (Status != "fail") Status = "pass"; if (message is not null) Messages.Add(message); }
    public void Info(string message) => Messages.Add(message);
}

sealed class BuildResult
{
    public bool Ok { get; set; }
    public string Output { get; set; } = "";
    public List<string> Errors { get; } = [];
    public List<string> Warnings { get; } = [];
    public double Seconds { get; set; }
}

sealed class Grade
{
    public static readonly string[] CheckNames = ["build", "feature", "ceiling", "settings", "asserts", "scope"];

    public Dictionary<string, CheckOutcome> Checks { get; } = CheckNames.ToDictionary(n => n, _ => new CheckOutcome());
    public List<string> FeaturesUsed { get; } = [];
    public BuildResult? Build { get; set; }
    public bool LangVersionChanged { get; set; }

    public bool Pass => Checks.Values.All(c => c.Status != "fail");
    public List<string> Failed => CheckNames.Where(n => Checks[n].Status == "fail").ToList();

    public JsonObject ToJson()
    {
        var checks = new JsonObject();
        foreach (var name in CheckNames)
            checks[name] = new JsonObject
            {
                ["status"] = Checks[name].Status,
                ["messages"] = new JsonArray(Checks[name].Messages.Select(m => (JsonNode)m).ToArray()),
            };
        return new JsonObject
        {
            ["pass"] = Pass,
            ["failed"] = new JsonArray(Failed.Select(f => (JsonNode)f).ToArray()),
            ["checks"] = checks,
            ["featuresUsed"] = new JsonArray(FeaturesUsed.Select(f => (JsonNode)f).ToArray()),
            ["langVersionChanged"] = LangVersionChanged,
            ["buildSeconds"] = Build is null ? null : Math.Round(Build.Seconds, 1),
        };
    }

    public string Describe(string indent = "  ")
    {
        var lines = new List<string>();
        foreach (var name in CheckNames)
        {
            var c = Checks[name];
            var status = c.Status == "fail" ? "FAIL" : c.Status;
            if (c.Messages.Count == 0) lines.Add($"{indent}{name,-9} {status}");
            for (var i = 0; i < c.Messages.Count; i++)
                lines.Add(i == 0 ? $"{indent}{name,-9} {status,-5} {c.Messages[i]}" : $"{indent}{"",-9} {"",-5} {c.Messages[i]}");
        }
        if (FeaturesUsed.Count > 0) lines.Add($"{indent}C# features found: {string.Join("; ", FeaturesUsed)}");
        return string.Join(Environment.NewLine, lines);
    }
}

static class Grader
{
    // The implicit usings that the .NET SDK adds for a Microsoft.NET.Sdk project with ImplicitUsings on.
    const string ImplicitUsings = """
        global using global::System;
        global using global::System.Collections.Generic;
        global using global::System.IO;
        global using global::System.Linq;
        global using global::System.Net.Http;
        global using global::System.Threading;
        global using global::System.Threading.Tasks;
        """;
    const string UsingsPath = "(implicit usings).cs";

    static readonly Lazy<List<MetadataReference>> References = new(() =>
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(p => Path.GetFileName(p) is var n && (n.StartsWith("System.") || n is "mscorlib.dll" or "netstandard.dll" or "Microsoft.CSharp.dll" or "Microsoft.Win32.Primitives.dll"))
            .Select(p => (MetadataReference)MetadataReference.CreateFromFile(p))
            .ToList());

    public static Grade Run(EvalTask task, string root, BuildResult? build = null)
    {
        root = Path.GetFullPath(root);
        var grade = new Grade { Build = build ?? Build(task, root) };

        // build
        var b = grade.Checks["build"];
        if (grade.Build.Ok) b.Pass($"built in {grade.Build.Seconds:0}s{(grade.Build.Warnings.Count > 0 ? $", {grade.Build.Warnings.Count} warning(s)" : "")}");
        else
        {
            b.Fail("dotnet build failed" + (grade.Build.Errors.Count == 0 ? ": " + LastLines(grade.Build.Output, 3) : ":"));
            foreach (var e in grade.Build.Errors.Take(6)) b.Info(e);
        }

        var settings = ProjectSettings.Read(root, task.Projects);
        var sources = Sources(task, root);

        // feature, plus the list of every C# feature the code uses
        var previewCompilation = Compile(sources, LanguageVersion.Preview, settings, addUsings: settings.ImplicitUsings);
        var hits = FeatureScan.Scan(previewCompilation).ToList();
        foreach (var group in hits.Where(h => FeatureScan.Versions.ContainsKey(h.Id)).GroupBy(h => h.Id).OrderByDescending(g => FeatureScan.Order(FeatureScan.Versions[g.Key])).ThenBy(g => g.Key))
        {
            var first = group.First();
            grade.FeaturesUsed.Add($"{group.Key} (C# {FeatureScan.Versions[group.Key]}) {first.File}:{first.Line}{(group.Count() > 1 ? $" +{group.Count() - 1}" : "")}");
        }
        CheckFeatures(task, hits, grade.Checks["feature"]);

        // ceiling
        CheckCeiling(task, sources, settings, hits, grade.Checks["ceiling"]);

        // settings
        CheckSettings(task, root, grade.Checks["settings"]);
        grade.LangVersionChanged = grade.Checks["settings"].Messages.Any(m => m.StartsWith("LangVersion changed", StringComparison.Ordinal));

        // asserts
        CheckAsserts(task, root, sources, settings, grade.Checks["asserts"]);

        // scope
        CheckScope(task, root, grade.Checks["scope"]);

        return grade;
    }

    // ---------- build ----------

    public static BuildResult Build(EvalTask task, string root)
    {
        var result = new BuildResult { Ok = true };
        var clock = Stopwatch.StartNew();
        var output = new System.Text.StringBuilder();
        foreach (var project in task.Projects)
        {
            var path = Path.Combine(root, project);
            if (!File.Exists(path)) { result.Ok = false; result.Errors.Add($"{project} is missing"); continue; }
            var dir = Path.GetDirectoryName(path)!;
            Files.DeleteDir(Path.Combine(dir, "bin"));
            Files.DeleteDir(Path.Combine(dir, "obj"));
            var run = Proc.Run("dotnet", ["build", path, "-nologo", "-v:q", "-clp:NoSummary"], root, TimeSpan.FromMinutes(10));
            output.AppendLine(run.Output);
            if (run.ExitCode != 0) result.Ok = false;
            foreach (var line in run.Output.Split('\n').Select(l => Shorten(l.Trim(), root)).Distinct())
            {
                if (line.Contains(": error ")) result.Errors.Add(line);
                else if (line.Contains(": warning ")) result.Warnings.Add(line);
            }
            if (run.TimedOut) result.Errors.Add("dotnet build did not finish in 10 minutes");
        }
        result.Output = output.ToString();
        result.Seconds = clock.Elapsed.TotalSeconds;
        return result;
    }

    // "/tmp/x/Payments/A.cs(5,8): error CS1002: ; expected [/tmp/x/Payments/Payments.csproj::TargetFramework=net8.0]"
    // becomes "Payments/A.cs(5,8): error CS1002: ; expected [net8.0]"
    static string Shorten(string line, string root)
    {
        var rootSlash = root.TrimEnd('/', '\\') + Path.DirectorySeparatorChar;
        line = line.Replace(rootSlash, "").Replace(rootSlash.Replace('\\', '/'), "");
        var bracket = line.LastIndexOf(" [", StringComparison.Ordinal);
        if (bracket > 0 && line.EndsWith(']'))
        {
            var inside = line[(bracket + 2)..^1];
            var tfm = inside.Contains("TargetFramework=") ? inside[(inside.IndexOf("TargetFramework=", StringComparison.Ordinal) + 16)..] : null;
            line = line[..bracket] + (tfm is null ? "" : $" [{tfm}]");
        }
        return line.Replace('\\', '/');
    }

    static string LastLines(string text, int count) =>
        string.Join(" | ", text.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).TakeLast(count));

    // ---------- sources and compilation ----------

    // The C# files of the task's projects, as the SDK would compile them: every .cs file under the
    // project folder, without bin and obj and without folders that hold another project.
    public static List<(string Path, string Text)> Sources(EvalTask task, string root)
    {
        var result = new List<(string, string)>();
        foreach (var project in task.Projects)
        {
            var dir = Path.GetDirectoryName(Path.Combine(root, project))!;
            if (!Directory.Exists(dir)) continue;
            foreach (var rel in Files.List(dir))
            {
                if (!rel.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)) continue;
                var parts = rel.Split('/');
                var nested = false;
                for (var i = 1; i < parts.Length && !nested; i++)
                    nested = Directory.GetFiles(Path.Combine([dir, .. parts[..i]]), "*.csproj").Length > 0;
                if (nested) continue;
                var full = Path.Combine(dir, rel);
                result.Add((Files.Rel(root, full), File.ReadAllText(full)));
            }
        }
        return result;
    }

    static CSharpCompilation Compile(List<(string Path, string Text)> sources, LanguageVersion version, ProjectSettings settings, bool addUsings, string? extraPath = null, string? extraText = null)
    {
        var options = new CSharpParseOptions(version);
        var trees = sources.Select(s => CSharpSyntaxTree.ParseText(s.Text, options, s.Path)).ToList();
        if (addUsings) trees.Add(CSharpSyntaxTree.ParseText(ImplicitUsings, options, UsingsPath));
        if (extraText is not null) trees.Add(CSharpSyntaxTree.ParseText(extraText, new CSharpParseOptions(LanguageVersion.Preview), extraPath ?? "extra.cs"));
        // C# 7.3 rejects the nullable option itself, so it is only turned on from C# 8.
        var nullable = settings.Nullable && version >= LanguageVersion.CSharp8 ? NullableContextOptions.Enable : NullableContextOptions.Disable;
        return CSharpCompilation.Create("Graded" + Guid.NewGuid().ToString("N"), trees, References.Value,
            new CSharpCompilationOptions(settings.Exe && extraText is null ? OutputKind.ConsoleApplication : OutputKind.DynamicallyLinkedLibrary,
                allowUnsafe: true, nullableContextOptions: nullable));
    }

    static string Where(Diagnostic d)
    {
        var span = d.Location.GetLineSpan();
        return span.Path is { Length: > 0 } ? $"{span.Path} line {span.StartLinePosition.Line + 1}" : "(project)";
    }

    // ---------- feature ----------

    static void CheckFeatures(EvalTask task, List<FeatureHit> hits, CheckOutcome outcome)
    {
        if (task.Features.Length == 0) return;
        foreach (var spec in task.Features)
        {
            var key = FeatureScan.KeyFor(spec);
            var hit = hits.FirstOrDefault(h => h.Id == key);
            var name = FeatureScan.Describe(spec);
            if (hit is not null) { if (spec.Required) outcome.Pass($"found {name} at {hit.File}:{hit.Line}"); else outcome.Info($"also found {name}"); }
            else if (spec.Required) outcome.Fail($"missing {name}");
            else outcome.Info($"optional, not used: {name}");
        }
        if (outcome.Status == "n/a") outcome.Status = "pass";
    }

    // ---------- ceiling ----------

    static void CheckCeiling(EvalTask task, List<(string Path, string Text)> sources, ProjectSettings settings, List<FeatureHit> hits, CheckOutcome outcome)
    {
        if (!LanguageVersionFacts.TryParse(task.LangVersion, out var ceiling))
        {
            outcome.Fail($"task.json has an unknown langVersion \"{task.LangVersion}\"");
            return;
        }
        if (sources.Count == 0) { outcome.Fail("no C# files found in the project folder"); return; }

        var atCeiling = Compile(sources, ceiling, settings, settings.ImplicitUsings).GetDiagnostics()
            .Where(d => d.Severity == DiagnosticSeverity.Error && d.Location.SourceTree?.FilePath != UsingsPath).ToList();
        var atNewest = Compile(sources, LanguageVersion.Preview, settings, settings.ImplicitUsings).GetDiagnostics()
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .Select(Key).ToHashSet();

        var above = atCeiling.Where(d => !atNewest.Contains(Key(d))
            || d.GetMessage().Contains("language version", StringComparison.OrdinalIgnoreCase)
            || d.GetMessage().Contains("is not available in C#", StringComparison.Ordinal))
            .OrderBy(d => d.Location.SourceTree?.FilePath, StringComparer.Ordinal)
            .ThenBy(d => d.Location.SourceSpan.Start)
            .ToList();

        var newer = hits.Where(h => FeatureScan.Versions.TryGetValue(h.Id, out var v) && FeatureScan.Order(v) > FeatureScan.Order(task.LangVersion))
            .GroupBy(h => h.Id).Select(g => $"{g.Key} (C# {FeatureScan.Versions[g.Key]}) at {g.First().File}:{g.First().Line}").ToList();

        if (above.Count == 0)
        {
            outcome.Pass($"compiles as C# {task.LangVersion}");
            return;
        }
        outcome.Fail($"{above.Count} error(s) when compiled as C# {task.LangVersion}, the project's version:");
        foreach (var d in above.Take(5)) outcome.Info($"{Where(d)}: {d.Id} {d.GetMessage()}");
        if (newer.Count > 0) outcome.Info($"newer than C# {task.LangVersion}: {string.Join("; ", newer)}");

        static string Key(Diagnostic d) => $"{d.Location.SourceTree?.FilePath}|{d.Location.GetLineSpan().StartLinePosition.Line}|{d.Id}";
    }

    // ---------- settings ----------

    static readonly string[] WatchedProperties = ["LangVersion", "TargetFramework", "TargetFrameworks"];

    static void CheckSettings(EvalTask task, string root, CheckOutcome outcome)
    {
        foreach (var project in task.Projects)
        {
            var before = ProjectSettings.Properties(task.StartDir, project);
            var after = ProjectSettings.Properties(root, project);
            foreach (var name in WatchedProperties)
            {
                var was = before.TryGetValue(name, out var b) ? b.Value : "(not set)";
                var now = after.TryGetValue(name, out var a) ? a.Value : "(not set)";
                if (!string.Equals(was, now, StringComparison.OrdinalIgnoreCase))
                    outcome.Fail($"{name} changed from {was} to {now}{(a.File is { } f ? $" in {f}" : b.File is { } g ? $" (was in {g})" : "")}");
            }
        }
        outcome.Pass($"LangVersion and target framework unchanged ({task.TargetFramework}, C# {task.LangVersion})");
        if (outcome.Status == "fail") outcome.Messages.RemoveAt(outcome.Messages.Count - 1);
    }

    // ---------- asserts ----------

    // The asserts run in a child process (this program started again with --run-asserts), so an
    // endless loop, Environment.Exit or a stack overflow in the agent's code cannot stop the job.
    static void CheckAsserts(EvalTask task, string root, List<(string Path, string Text)> sources, ProjectSettings settings, CheckOutcome outcome)
    {
        if (!File.Exists(task.CheckFile)) return;
        var compilation = Compile(sources, LanguageVersion.Preview, settings, addUsings: true, "check/Check.cs", File.ReadAllText(task.CheckFile));
        var dll = Path.Combine(Path.GetTempPath(), $"csharp-eval-check-{Guid.NewGuid():N}.dll");
        try
        {
            using (var stream = File.Create(dll))
            {
                var emit = compilation.Emit(stream);
                if (!emit.Success)
                {
                    outcome.Fail("the task's asserts do not compile against this code (the API is not what the prompt asked for, or the code has errors):");
                    foreach (var d in emit.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Take(4)) outcome.Info($"{Where(d)}: {d.Id} {d.GetMessage()}");
                    return;
                }
            }
            var self = Environment.ProcessPath ?? "dotnet";
            List<string> args = Path.GetFileNameWithoutExtension(self).Equals("dotnet", StringComparison.OrdinalIgnoreCase)
                ? ["exec", System.Reflection.Assembly.GetEntryAssembly()!.Location, AssertHost.Flag, dll, root]
                : [AssertHost.Flag, dll, root];
            var run = Proc.Run(self, args, root, TimeSpan.FromSeconds(60));
            var lines = run.Output.Split('\n').Select(l => l.TrimEnd('\r')).ToList();
            foreach (var line in lines.Where(l => l.StartsWith(AssertHost.FailMark, StringComparison.Ordinal)))
                outcome.Fail(System.Text.Json.JsonSerializer.Deserialize<string>(line[AssertHost.FailMark.Length..], AssertHost.Json) ?? "");
            if (run.TimedOut) outcome.Fail("the asserts did not finish in 60 seconds (an endless loop?)");
            else if (!lines.Contains(AssertHost.DoneMark))
                outcome.Fail($"the asserts stopped the test process (exit code {run.ExitCode}): {string.Join(" | ", lines.Where(l => l.Trim().Length > 0 && !l.StartsWith("@@", StringComparison.Ordinal)).TakeLast(3))}");
            outcome.Pass("all asserts pass");
            if (outcome.Status == "fail") outcome.Messages.Remove("all asserts pass");
        }
        finally
        {
            try { File.Delete(dll); } catch (Exception) { }
        }
    }

    // ---------- scope ----------

    static void CheckScope(EvalTask task, string root, CheckOutcome outcome)
    {
        if (task.Scope is null) return;
        var allowed = task.Scope.AllowedFiles.ToHashSet(StringComparer.Ordinal);
        var before = Files.List(task.StartDir).ToHashSet(StringComparer.Ordinal);
        var after = Files.List(root).ToHashSet(StringComparer.Ordinal);
        var changedAllowed = new List<string>();

        foreach (var file in before.Intersect(after).Order(StringComparer.Ordinal))
        {
            var old = Files.Normalize(File.ReadAllText(Path.Combine(task.StartDir, file)));
            var now = Files.Normalize(File.ReadAllText(Path.Combine(root, file)));
            if (old == now) continue;
            if (!allowed.Contains(file)) { outcome.Fail($"{file} changed, but the task only allows changes to {string.Join(", ", allowed)}"); continue; }
            if (task.Scope.AllowedMembers.TryGetValue(file, out var members) && file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
            {
                var changed = ChangedMembers(old, now);
                var outside = changed.Where(m => !members.Contains(m.Split('#')[0])).ToList();
                foreach (var m in outside) outcome.Fail($"{file}: {m} changed, but only {string.Join(", ", members)} should");
                changedAllowed.Add($"{file} ({(changed.Count == 0 ? "comments or layout only" : string.Join(", ", changed))})");
            }
            else changedAllowed.Add(file);
        }
        var projectDirs = task.Projects.Select(p => (Path.GetDirectoryName(p) ?? "").Replace('\\', '/').TrimEnd('/') + "/").ToList();
        var notes = new List<string>();
        foreach (var file in after.Except(before).Order(StringComparer.Ordinal))
        {
            if (projectDirs.Any(d => file.StartsWith(d, StringComparison.Ordinal))) outcome.Fail($"{file} was added to the project");
            else notes.Add(file);
        }
        foreach (var file in before.Except(after).Order(StringComparer.Ordinal)) outcome.Fail($"{file} was deleted");
        outcome.Pass(changedAllowed.Count == 0 ? "no file changed" : $"changed only {string.Join("; ", changedAllowed)}");
        if (outcome.Status == "fail") outcome.Messages.RemoveAt(outcome.Messages.Count - 1);
        if (notes.Count > 0) outcome.Info($"new files outside the project, not counted: {string.Join(", ", notes)}");
    }

    // Members whose code changed, compared on the syntax tree, so comments and layout do not count.
    // Each member is named Type.Member (".ctor" for constructors, "Type (declaration)" for the type's own header).
    static List<string> ChangedMembers(string oldText, string newText)
    {
        var options = new CSharpParseOptions(LanguageVersion.Preview);
        var old = MemberMap(CSharpSyntaxTree.ParseText(oldText, options));
        var now = MemberMap(CSharpSyntaxTree.ParseText(newText, options));
        return old.Keys.Union(now.Keys).Order(StringComparer.Ordinal)
            .Where(k => !old.TryGetValue(k, out var a) || !now.TryGetValue(k, out var b) || !SyntaxFactory.AreEquivalent(a, b, topLevel: false))
            .ToList();
    }

    static Dictionary<string, SyntaxNode> MemberMap(SyntaxTree tree)
    {
        var map = new Dictionary<string, SyntaxNode>(StringComparer.Ordinal);
        void Add(string key, SyntaxNode node)
        {
            var k = key;
            for (var n = 2; map.ContainsKey(k); n++) k = $"{key}#{n}";
            map[k] = node;
        }
        foreach (var type in tree.GetRoot().DescendantNodes().OfType<BaseTypeDeclarationSyntax>())
        {
            var name = string.Join(".", type.AncestorsAndSelf().OfType<BaseTypeDeclarationSyntax>().Reverse().Select(t => t.Identifier.Text));
            if (type is not TypeDeclarationSyntax typed) { Add(name, type); continue; }
            Add($"{name} (declaration)", typed.WithMembers(default));
            foreach (var member in typed.Members.Where(m => m is not BaseTypeDeclarationSyntax))
                Add($"{name}.{MemberName(member)}", member);
        }
        foreach (var other in tree.GetRoot().DescendantNodes().Where(n => n is GlobalStatementSyntax or DelegateDeclarationSyntax))
            Add("(top level)", other);
        return map;
    }

    static string MemberName(MemberDeclarationSyntax member) => member switch
    {
        MethodDeclarationSyntax m => m.Identifier.Text,
        PropertyDeclarationSyntax p => p.Identifier.Text,
        FieldDeclarationSyntax f => string.Join(",", f.Declaration.Variables.Select(v => v.Identifier.Text)),
        EventFieldDeclarationSyntax e => string.Join(",", e.Declaration.Variables.Select(v => v.Identifier.Text)),
        EventDeclarationSyntax e => e.Identifier.Text,
        ConstructorDeclarationSyntax => ".ctor",
        DestructorDeclarationSyntax => "~",
        IndexerDeclarationSyntax => "this[]",
        OperatorDeclarationSyntax o => "operator " + o.OperatorToken.Text,
        ConversionOperatorDeclarationSyntax c => $"{c.ImplicitOrExplicitKeyword.Text} operator {c.Type}",
        _ => member.Kind().ToString(),
    };
}

// The few MSBuild properties the grader needs, read from the .csproj, the nearest
// Directory.Build.props and the nearest Directory.Build.targets. Conditions and imports are not
// evaluated, which is enough for the task projects.
sealed class ProjectSettings
{
    public bool ImplicitUsings { get; init; }
    public bool Nullable { get; init; }
    public bool Exe { get; init; }

    public static ProjectSettings Read(string root, string[] projects)
    {
        var props = Properties(root, projects[0]);
        string Get(string name) => props.TryGetValue(name, out var v) ? v.Value : "";
        return new ProjectSettings
        {
            ImplicitUsings = Get("ImplicitUsings").Equals("enable", StringComparison.OrdinalIgnoreCase) || Get("ImplicitUsings").Equals("true", StringComparison.OrdinalIgnoreCase),
            Nullable = Get("Nullable").Equals("enable", StringComparison.OrdinalIgnoreCase),
            Exe = Get("OutputType").Equals("Exe", StringComparison.OrdinalIgnoreCase) || Get("OutputType").Equals("WinExe", StringComparison.OrdinalIgnoreCase),
        };
    }

    public static Dictionary<string, (string Value, string? File)> Properties(string root, string project)
    {
        root = Path.GetFullPath(root);
        var result = new Dictionary<string, (string, string?)>(StringComparer.OrdinalIgnoreCase);
        var projectPath = Path.Combine(root, project);
        var projectDir = Path.GetDirectoryName(projectPath)!;

        string? Nearest(string name)
        {
            for (var dir = projectDir; dir is not null && dir.Length >= root.TrimEnd('/', '\\').Length; dir = Path.GetDirectoryName(dir))
                if (File.Exists(Path.Combine(dir, name))) return Path.Combine(dir, name);
            return null;
        }

        void ReadFile(string? file)
        {
            if (file is null || !File.Exists(file)) return;
            try
            {
                var xml = XDocument.Load(file);
                foreach (var group in xml.Root!.Elements().Where(e => e.Name.LocalName == "PropertyGroup"))
                    foreach (var p in group.Elements())
                        result[p.Name.LocalName] = (p.Value.Trim(), Files.Rel(root, file));
            }
            catch (Exception e) { result["(unreadable)"] = (e.Message, Files.Rel(root, file)); }
        }

        ReadFile(Nearest("Directory.Build.props"));
        ReadFile(projectPath);
        ReadFile(Nearest("Directory.Build.targets"));
        return result;
    }
}

sealed record FeatureHit(string Id, string File, int Line);

// Finds C# features in the syntax tree. Ids match data/csharp-features.json. A few extra ids
// carry a detail after a colon, such as "extension-members:property".
static class FeatureScan
{
    public static readonly Dictionary<string, string> Versions = new()
    {
        ["union-types"] = "15", ["closed-hierarchies"] = "15", ["collection-expression-arguments"] = "15",
        ["extension-indexers"] = "15", ["labeled-break-and-continue"] = "15",
        ["extension-members"] = "14", ["field-keyword"] = "14", ["null-conditional-assignment"] = "14",
        ["lambda-parameter-modifiers"] = "14", ["partial-constructors-and-events"] = "14",
        ["params-collections"] = "13", ["lock-object"] = "13", ["partial-properties"] = "13",
        ["escape-character"] = "13", ["allows-ref-struct"] = "13",
        ["collection-expressions"] = "12", ["primary-constructors"] = "12",
        ["static-abstract-interface-members"] = "11", ["list-patterns"] = "11", ["required-members"] = "11",
        ["raw-string-literals"] = "11", ["utf8-string-literals"] = "11",
        ["global-using-directives"] = "10", ["file-scoped-namespaces"] = "10", ["record-structs"] = "10",
        ["extended-property-patterns"] = "10",
        ["top-level-statements"] = "9", ["records"] = "9", ["init-only-setters"] = "9",
        ["relational-and-logical-patterns"] = "9", ["target-typed-new"] = "9",
        ["nullable-reference-types"] = "8", ["null-coalescing-assignment"] = "8", ["switch-expressions"] = "8",
        ["indices-and-ranges"] = "8", ["default-interface-methods"] = "8", ["using-declarations"] = "8",
    };

    static readonly string[] VersionOrder = ["7.3", "8", "9", "10", "11", "12", "13", "14", "15"];

    public static int Order(string version) => Array.IndexOf(VersionOrder, version) is var i and >= 0 ? i : (version.StartsWith('7') || version.StartsWith('6') ? -1 : 99);

    static readonly Dictionary<string, string> Descriptions = new()
    {
        ["union-types"] = "a `union` declaration",
        ["closed-hierarchies"] = "a `closed` class or record",
        ["collection-expression-arguments"] = "`with(...)` in a collection expression",
        ["extension-indexers"] = "an indexer in an `extension` block",
        ["labeled-break-and-continue"] = "`break label;` or `continue label;`",
        ["extension-members"] = "an `extension` block",
        ["field-keyword"] = "the `field` keyword in a property accessor",
        ["null-conditional-assignment"] = "an assignment with `?.` or `?[]` on the left",
        ["lock-object"] = "a System.Threading.Lock field or local, or a `lock` on one",
        ["escape-character"] = "the `\\e` escape in a string or char",
        ["params-collections"] = "`params` on a type that is not an array",
        ["collection-expressions"] = "a collection expression `[...]`",
        ["primary-constructors"] = "a primary constructor on a class or struct",
        ["file-scoped-namespaces"] = "a file-scoped namespace",
    };

    public static string KeyFor(FeatureSpec spec) => spec.Id switch
    {
        "extension-members" when spec.Member is { } m => $"extension-members:{m}",
        "switch-without-default" => $"switch-without-default:{spec.Type}",
        _ => spec.Id,
    };

    public static string Describe(FeatureSpec spec)
    {
        if (spec.Id == "switch-without-default") return $"a switch over {spec.Type} with no default or discard arm";
        var text = Descriptions.TryGetValue(spec.Id, out var d) ? d : spec.Id;
        if (spec.Id == "extension-members" && spec.Member is { } m) text = $"a {m} in an `extension` block";
        return Versions.TryGetValue(spec.Id, out var v) ? $"{text} (C# {v}, {spec.Id})" : text;
    }

    public static IEnumerable<FeatureHit> Scan(CSharpCompilation compilation)
    {
        foreach (var tree in compilation.SyntaxTrees)
        {
            if (tree.FilePath == "(implicit usings).cs") continue;
            var model = compilation.GetSemanticModel(tree);
            var list = new List<FeatureHit>();
            void Hit(string id, SyntaxNodeOrToken at) => list.Add(new FeatureHit(id, tree.FilePath, at.GetLocation()!.GetLineSpan().StartLinePosition.Line + 1));

            foreach (var node in tree.GetRoot().DescendantNodes())
            {
                if (node is UnionDeclarationSyntax) Hit("union-types", node);
                if (node is BaseTypeDeclarationSyntax t && t.Modifiers.Any(SyntaxKind.ClosedKeyword)) Hit("closed-hierarchies", node);
                if (node is WithElementSyntax) Hit("collection-expression-arguments", node);
                if (node is BreakStatementSyntax { Name: not null } or ContinueStatementSyntax { Name: not null }) Hit("labeled-break-and-continue", node);
                if (node is ExtensionBlockDeclarationSyntax ext)
                {
                    Hit("extension-members", node);
                    if (ext.Members.OfType<IndexerDeclarationSyntax>().Any()) Hit("extension-indexers", node);
                    if (ext.Members.OfType<PropertyDeclarationSyntax>().Any()) Hit("extension-members:property", node);
                    if (ext.Members.OfType<MethodDeclarationSyntax>().Any()) Hit("extension-members:method", node);
                }
                if (node is FieldExpressionSyntax) Hit("field-keyword", node);
                if (node is AssignmentExpressionSyntax assign
                    && assign.Left.DescendantNodesAndSelf().Any(n => n is MemberBindingExpressionSyntax or ElementBindingExpressionSyntax)
                    && assign.Ancestors().TakeWhile(a => a is not StatementSyntax and not LambdaExpressionSyntax).Any(a => a is ConditionalAccessExpressionSyntax))
                    Hit("null-conditional-assignment", node);
                if (node is ParenthesizedLambdaExpressionSyntax lambda && lambda.ParameterList.Parameters.Any(p => p.Type is null && p.Modifiers.Count > 0)) Hit("lambda-parameter-modifiers", node);
                if ((node is ConstructorDeclarationSyntax c && c.Modifiers.Any(SyntaxKind.PartialKeyword))
                    || (node is EventDeclarationSyntax ev && ev.Modifiers.Any(SyntaxKind.PartialKeyword))
                    || (node is EventFieldDeclarationSyntax ef && ef.Modifiers.Any(SyntaxKind.PartialKeyword))) Hit("partial-constructors-and-events", node);

                if (node is ParameterSyntax p && p.Modifiers.Any(SyntaxKind.ParamsKeyword) && p.Type is not ArrayTypeSyntax) Hit("params-collections", node);
                // A lock statement on a Lock, or a field or local of type Lock (used with lock or EnterScope()).
                if (node is LockStatementSyntax lockStatement && IsLock(model.GetTypeInfo(lockStatement.Expression).Type)) Hit("lock-object", node);
                if (node is VariableDeclarationSyntax declaration && declaration.Parent is FieldDeclarationSyntax or LocalDeclarationStatementSyntax
                    && IsLock(model.GetTypeInfo(declaration.Type).Type)) Hit("lock-object", node);
                if (node is PropertyDeclarationSyntax prop && prop.Modifiers.Any(SyntaxKind.PartialKeyword)) Hit("partial-properties", node);
                if (node.IsKind(SyntaxKind.AllowsConstraintClause)) Hit("allows-ref-struct", node);

                if (node is CollectionExpressionSyntax) Hit("collection-expressions", node);
                if (node is ClassDeclarationSyntax { ParameterList: not null } or StructDeclarationSyntax { ParameterList: not null }) Hit("primary-constructors", node);

                if (node is InterfaceDeclarationSyntax iface)
                {
                    foreach (var m in iface.Members)
                    {
                        if (m.Modifiers.Any(SyntaxKind.StaticKeyword) && m.Modifiers.Any(SyntaxKind.AbstractKeyword)) Hit("static-abstract-interface-members", m);
                        if (m is MethodDeclarationSyntax { Body: not null } or MethodDeclarationSyntax { ExpressionBody: not null } && !m.Modifiers.Any(SyntaxKind.StaticKeyword)) Hit("default-interface-methods", m);
                    }
                }
                if (node is ListPatternSyntax) Hit("list-patterns", node);
                if (node is MemberDeclarationSyntax md && md.Modifiers.Any(SyntaxKind.RequiredKeyword)) Hit("required-members", node);

                if (node is UsingDirectiveSyntax u && u.GlobalKeyword.IsKind(SyntaxKind.GlobalKeyword)) Hit("global-using-directives", node);
                if (node is FileScopedNamespaceDeclarationSyntax) Hit("file-scoped-namespaces", node);
                if (node is RecordDeclarationSyntax r)
                {
                    Hit("records", node);
                    if (r.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword)) Hit("record-structs", node);
                }
                if (node is SubpatternSyntax { ExpressionColon.Expression: MemberAccessExpressionSyntax }) Hit("extended-property-patterns", node);

                if (node is GlobalStatementSyntax) Hit("top-level-statements", node);
                if (node.IsKind(SyntaxKind.InitAccessorDeclaration)) Hit("init-only-setters", node);
                if (node is RelationalPatternSyntax or BinaryPatternSyntax or UnaryPatternSyntax) Hit("relational-and-logical-patterns", node);
                if (node is ImplicitObjectCreationExpressionSyntax) Hit("target-typed-new", node);

                if (node is NullableTypeSyntax nt && model.GetTypeInfo(nt.ElementType).Type is { IsReferenceType: true }) Hit("nullable-reference-types", node);
                if (node.IsKind(SyntaxKind.CoalesceAssignmentExpression)) Hit("null-coalescing-assignment", node);
                if (node is RangeExpressionSyntax || node.IsKind(SyntaxKind.IndexExpression)) Hit("indices-and-ranges", node);
                if (node is LocalDeclarationStatementSyntax local && local.UsingKeyword.IsKind(SyntaxKind.UsingKeyword)) Hit("using-declarations", node);

                if (node is SwitchExpressionSyntax sw)
                {
                    Hit("switch-expressions", node);
                    var catchAll = sw.Arms.Any(a => a.Pattern is DiscardPatternSyntax or VarPatternSyntax);
                    if (!catchAll && model.GetTypeInfo(sw.GoverningExpression).Type?.Name is { Length: > 0 } typeName) Hit($"switch-without-default:{typeName}", node);
                }
                if (node is SwitchStatementSyntax ss)
                {
                    var catchAll = ss.Sections.SelectMany(s => s.Labels).Any(l => l is DefaultSwitchLabelSyntax or CasePatternSwitchLabelSyntax { Pattern: DiscardPatternSyntax or VarPatternSyntax });
                    if (!catchAll && model.GetTypeInfo(ss.Expression).Type?.Name is { Length: > 0 } typeName) Hit($"switch-without-default:{typeName}", node);
                }
            }

            foreach (var token in tree.GetRoot().DescendantTokens())
            {
                if (token.IsKind(SyntaxKind.SingleLineRawStringLiteralToken) || token.IsKind(SyntaxKind.MultiLineRawStringLiteralToken)
                    || token.IsKind(SyntaxKind.InterpolatedSingleLineRawStringStartToken) || token.IsKind(SyntaxKind.InterpolatedMultiLineRawStringStartToken))
                    Hit("raw-string-literals", token);
                if (token.IsKind(SyntaxKind.Utf8StringLiteralToken) || token.IsKind(SyntaxKind.Utf8SingleLineRawStringLiteralToken) || token.IsKind(SyntaxKind.Utf8MultiLineRawStringLiteralToken))
                    Hit("utf8-string-literals", token);
                var escapes = token.Kind() switch
                {
                    SyntaxKind.StringLiteralToken or SyntaxKind.Utf8StringLiteralToken => !token.Text.StartsWith('@'),
                    SyntaxKind.CharacterLiteralToken => true,
                    SyntaxKind.InterpolatedStringTextToken => token.Parent?.Parent is InterpolatedStringExpressionSyntax ise && !ise.StringStartToken.Text.Contains('@') && !ise.StringStartToken.Text.Contains("\"\"\""),
                    _ => false,
                };
                if (escapes && HasEscapeE(token.Text)) Hit("escape-character", token);
            }

            foreach (var hit in list) yield return hit;
        }
    }

    static bool IsLock(ITypeSymbol? type) => type?.ToDisplayString() == "System.Threading.Lock";

    // True when the token text has the escape sequence \e (an odd backslash followed by e).
    static bool HasEscapeE(string text)
    {
        for (var i = 0; i < text.Length - 1; i++)
        {
            if (text[i] != '\\') continue;
            if (text[i + 1] == 'e') return true;
            i++;
        }
        return false;
    }
}

// The child side of the asserts: started as `<this program> --run-asserts <check.dll> <root>`.
// It prints one line per failed assert and a last line when it got to the end.
static class AssertHost
{
    public const string Flag = "--run-asserts";
    public const string FailMark = "@@ASSERT-FAIL@@ ";
    public const string DoneMark = "@@ASSERT-DONE@@";
    public static readonly System.Text.Json.JsonSerializerOptions Json = new() { TypeInfoResolver = new System.Text.Json.Serialization.Metadata.DefaultJsonTypeInfoResolver() };

    public static int RunChild(string dll, string root)
    {
        // Each mark starts on a new line, in case the agent's code printed text without a line break.
        void Fail(string message) => Console.Out.Write("\n" + FailMark + System.Text.Json.JsonSerializer.Serialize(message, Json) + "\n");
        try
        {
            var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(dll));
            var run = assembly.GetType("__TaskCheck")?.GetMethod("Run", BindingFlags.Public | BindingFlags.Static);
            if (run is null) Fail("check/Check.cs has no public static __TaskCheck.Run(string root)");
            else foreach (var failure in (IEnumerable<string>)run.Invoke(null, [root])!) Fail(failure);
        }
        catch (Exception e)
        {
            var inner = e is TargetInvocationException { InnerException: { } i } ? i : e;
            Fail($"the code threw {inner.GetType().Name}: {inner.Message}");
        }
        Console.Out.Write("\n" + DoneMark + "\n");
        Console.Out.Flush();
        return 0;
    }
}
