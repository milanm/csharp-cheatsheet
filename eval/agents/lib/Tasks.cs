// Shared by run.cs and grade.cs: reads tasks/<id>/task.json and holds the file helpers.

using System.Text;
using System.Text.Json.Nodes;

sealed record FeatureSpec(string Id, bool Required, string? Type, string? Member);

sealed record ScopeSpec(string[] AllowedFiles, Dictionary<string, string[]> AllowedMembers);

sealed class EvalTask
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string Kind { get; init; }
    public required string TargetFramework { get; init; }
    public required string LangVersion { get; init; }
    public required string[] Projects { get; init; }
    public required FeatureSpec[] Features { get; init; }
    public ScopeSpec? Scope { get; init; }
    public required string Dir { get; init; }

    public string StartDir => Path.Combine(Dir, "start");
    public string SolutionDir => Path.Combine(Dir, "solution");
    public string WrongDir => Path.Combine(Dir, "wrong");
    public string PromptFile => Path.Combine(Dir, "prompt.md");
    public string CheckFile => Path.Combine(Dir, "check", "Check.cs");

    public IEnumerable<string> WrongSolutions =>
        Directory.Exists(WrongDir) ? Directory.GetDirectories(WrongDir).Select(d => Path.GetFileName(d)!).Order() : [];

    public static EvalTask Load(string dir)
    {
        var file = Path.Combine(dir, "task.json");
        var json = JsonNode.Parse(File.ReadAllText(file)) ?? throw new InvalidDataException($"{file} is empty");
        string Need(string name) => json[name]?.GetValue<string>() ?? throw new InvalidDataException($"{file} has no \"{name}\"");

        var features = (json["features"] as JsonArray ?? []).Select(f => new FeatureSpec(
            f!["id"]!.GetValue<string>(),
            f["required"]?.GetValue<bool>() ?? true,
            f["type"]?.GetValue<string>(),
            f["member"]?.GetValue<string>())).ToArray();

        ScopeSpec? scope = null;
        if (json["scope"] is JsonObject s)
        {
            var allowedFiles = (s["allowedFiles"] as JsonArray ?? []).Select(x => x!.GetValue<string>()).ToArray();
            var allowedMembers = new Dictionary<string, string[]>();
            if (s["allowedMembers"] is JsonObject m)
                foreach (var (path, names) in m)
                    allowedMembers[path] = (names as JsonArray ?? []).Select(x => x!.GetValue<string>()).ToArray();
            scope = new ScopeSpec(allowedFiles, allowedMembers);
        }

        var task = new EvalTask
        {
            Id = Need("id"),
            Title = Need("title"),
            Kind = Need("kind"),
            TargetFramework = Need("targetFramework"),
            LangVersion = Need("langVersion"),
            Projects = (json["projects"] as JsonArray ?? []).Select(x => x!.GetValue<string>()).ToArray(),
            Features = features,
            Scope = scope,
            Dir = Path.GetFullPath(dir),
        };
        if (task.Id != Path.GetFileName(Path.TrimEndingDirectorySeparator(task.Dir)))
            throw new InvalidDataException($"{file}: id \"{task.Id}\" does not match the folder name");
        if (task.Projects.Length == 0) throw new InvalidDataException($"{file} lists no projects");
        return task;
    }

    public static List<EvalTask> LoadAll(string tasksDir) =>
        Directory.GetDirectories(tasksDir)
            .Where(d => File.Exists(Path.Combine(d, "task.json")))
            .Order(StringComparer.Ordinal)
            .Select(Load)
            .ToList();
}

static class Files
{
    // Folders that are never part of what the agent wrote: build output, tool folders, the skill copy.
    public static readonly string[] IgnoredDirs = ["bin", "obj", ".git", ".vs", ".vscode", ".idea", ".claude", "TestResults", "node_modules"];

    // Files at the root of a work folder that the arm set-up adds (snippet arm) or that tools create.
    public static readonly string[] IgnoredRootFiles = ["CLAUDE.md", "CLAUDE.local.md"];

    public static bool IsIgnored(string relativePath)
    {
        var parts = relativePath.Replace('\\', '/').Split('/');
        if (parts.Take(parts.Length - 1).Any(p => IgnoredDirs.Contains(p, StringComparer.OrdinalIgnoreCase))) return true;
        if (parts.Length == 1 && IgnoredRootFiles.Contains(parts[0], StringComparer.OrdinalIgnoreCase)) return true;
        return parts[^1].EndsWith(".user", StringComparison.OrdinalIgnoreCase);
    }

    // Relative paths with forward slashes, sorted, without ignored folders.
    public static List<string> List(string root)
    {
        if (!Directory.Exists(root)) return [];
        var result = new List<string>();
        var pending = new Stack<string>();
        pending.Push(root);
        while (pending.Count > 0)
        {
            var dir = pending.Pop();
            foreach (var file in Directory.GetFiles(dir))
            {
                var rel = Rel(root, file);
                if (!IsIgnored(rel)) result.Add(rel);
            }
            foreach (var sub in Directory.GetDirectories(dir))
                if (!IgnoredDirs.Contains(Path.GetFileName(sub), StringComparer.OrdinalIgnoreCase)) pending.Push(sub);
        }
        result.Sort(StringComparer.Ordinal);
        return result;
    }

    public static string Rel(string root, string path) => Path.GetRelativePath(root, path).Replace('\\', '/');

    // Copies a folder over another one. Files named in skip are left out.
    public static void CopyOver(string from, string to, params string[] skip)
    {
        foreach (var file in Directory.GetFiles(from, "*", SearchOption.AllDirectories))
        {
            var rel = Path.GetRelativePath(from, file);
            if (skip.Contains(rel.Replace('\\', '/'))) continue;
            var target = Path.Combine(to, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target, overwrite: true);
        }
    }

    // Copies the files the agent left (no bin, obj, .git) so they can be read after the work folder is gone.
    public static void CopySources(string from, string to)
    {
        foreach (var rel in List(from))
        {
            var target = Path.Combine(to, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(Path.Combine(from, rel), target, overwrite: true);
        }
    }

    // Deletes a folder even when it holds read-only files (git objects on Windows).
    public static void DeleteDir(string path)
    {
        if (!Directory.Exists(path)) return;
        foreach (var file in Directory.GetFiles(path, "*", SearchOption.AllDirectories))
            File.SetAttributes(file, FileAttributes.Normal);
        for (var attempt = 1; ; attempt++)
        {
            try { Directory.Delete(path, recursive: true); return; }
            catch (Exception) when (attempt < 5) { Thread.Sleep(500 * attempt); }
            catch (Exception e) { Console.Error.WriteLine($"Could not delete {path}: {e.Message}"); return; }
        }
    }

    // Text for comparing two versions of a file: same line endings, no trailing spaces.
    public static string Normalize(string text) =>
        string.Join('\n', text.Replace("\r\n", "\n").Split('\n').Select(l => l.TrimEnd())).TrimEnd('\n');

    public static string Sha256(IEnumerable<string> files, string root)
    {
        using var sha = System.Security.Cryptography.SHA256.Create();
        foreach (var file in files.Order(StringComparer.Ordinal))
        {
            var name = Encoding.UTF8.GetBytes(Rel(root, file) + "\n");
            sha.TransformBlock(name, 0, name.Length, null, 0);
            var bytes = Encoding.UTF8.GetBytes(Normalize(File.ReadAllText(file)));
            sha.TransformBlock(bytes, 0, bytes.Length, null, 0);
        }
        sha.TransformFinalBlock([], 0, 0);
        return Convert.ToHexString(sha.Hash!)[..12].ToLowerInvariant();
    }
}

sealed record ProcResult(int ExitCode, string Output, bool TimedOut);

static class Proc
{
    // Runs a program and returns its exit code with stdout and stderr together.
    public static ProcResult Run(string file, IEnumerable<string> args, string workingDir, TimeSpan timeout, IDictionary<string, string>? env = null)
    {
        var info = new System.Diagnostics.ProcessStartInfo(file)
        {
            WorkingDirectory = workingDir,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var a in args) info.ArgumentList.Add(a);
        info.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        info.Environment["DOTNET_NOLOGO"] = "1";
        info.Environment["DOTNET_SKIP_FIRST_TIME_EXPERIENCE"] = "1";
        // On Windows, no build servers or reused MSBuild nodes that outlive the run and hold files
        // in the work folder. Elsewhere they make the grading builds several times faster.
        if (OperatingSystem.IsWindows())
        {
            info.Environment["MSBUILDDISABLENODEREUSE"] = "1";
            info.Environment["DOTNET_CLI_USE_MSBUILD_SERVER"] = "0";
        }
        if (env is not null) foreach (var (k, v) in env) info.Environment[k] = v;

        using var process = System.Diagnostics.Process.Start(info) ?? throw new InvalidOperationException($"Could not start {file}");
        var output = new StringBuilder();
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        var timedOut = !process.WaitForExit(timeout);
        if (timedOut) { try { process.Kill(entireProcessTree: true); } catch (Exception) { } process.WaitForExit(); }
        output.Append(stdout.Result).Append(stderr.Result);
        return new ProcResult(timedOut ? -1 : process.ExitCode, output.ToString(), timedOut);
    }

    // Finds a program on PATH, trying the Windows extensions in PATHEXT order.
    public static string? Find(string name)
    {
        if (Path.IsPathRooted(name) || name.Contains('/') || name.Contains('\\')) return File.Exists(name) ? Path.GetFullPath(name) : null;
        var extensions = OperatingSystem.IsWindows()
            ? (Environment.GetEnvironmentVariable("PATHEXT") ?? ".COM;.EXE;.BAT;.CMD").Split(';', StringSplitOptions.RemoveEmptyEntries).Prepend("").ToArray()
            : [""];
        foreach (var dir in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
            foreach (var ext in extensions)
            {
                var candidate = Path.Combine(dir.Trim('"'), name + ext);
                if (File.Exists(candidate) && (OperatingSystem.IsWindows() ? ext.Length > 0 : true)) return candidate;
            }
        return null;
    }
}

// The same settings as nuget.config at the repo root. The work folders and the grader's copies
// sit outside the repo, so they get this file: restores use nuget.org only, and a private feed
// in the user's own NuGet settings cannot fail them.
static class NuGetConfig
{
    public const string Text = """
        <?xml version="1.0" encoding="utf-8"?>
        <configuration>
          <packageSources>
            <clear />
            <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
          </packageSources>
          <packageSourceMapping>
            <clear />
          </packageSourceMapping>
          <disabledPackageSources>
            <clear />
          </disabledPackageSources>
        </configuration>
        """;
}
