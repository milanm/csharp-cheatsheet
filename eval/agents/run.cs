#!/usr/bin/env -S dotnet --
#:package Microsoft.CodeAnalysis.CSharp@5.12.0
#:property PublishAot=false
#:include lib/Tasks.cs
#:include lib/Grader.cs
#:include lib/Transcript.cs

// Runs Claude Code on the tasks in eval/agents/tasks, once per arm and run, and grades each result.
// See eval/agents/README.md. Examples:
//
//   dotnet run eval/agents/run.cs -- --arms none,skill,forced,snippet --runs 5
//   dotnet run eval/agents/run.cs -- --tasks union-result,ceiling-net8 --runs 1 --model sonnet
//   dotnet run eval/agents/run.cs -- --dry-run                     reference solutions, no model call
//   dotnet run eval/agents/run.cs -- --dry-run --solution wrong    wrong solutions, must fail as expected
//   dotnet run eval/agents/run.cs -- --summary eval/agents/results/<folder>
//
// Each run copies the task's start folder to a new temp folder, sets up the arm, starts
// `claude -p` there with edit rights and permission to run `dotnet` commands, saves the
// transcript, grades the folder and copies the result into the results folder.

using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

if (args.Length == 3 && args[0] == AssertHost.Flag) return AssertHost.RunChild(args[1], args[2]);
// Numbers in the console and in the reports use a dot, whatever the machine's language settings.
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

const string SkillName = "modern-csharp";
string[] allArms = ["none", "skill", "forced", "snippet"];

var here = (string?)AppContext.GetData("EntryPointFileDirectoryPath") ?? Directory.GetCurrentDirectory();
var repoRoot = Path.GetFullPath(Path.Combine(here, "..", ".."));
var console = new object();

var o = RunOptions.Parse(args);
if (o is null) return 2;
if (o.Help) { Console.WriteLine(RunOptions.HelpText); return 0; }
if (o.SummaryOf is { } summaryDir)
{
    if (!Directory.Exists(summaryDir)) { Console.Error.WriteLine($"Folder not found: {summaryDir}"); return 2; }
    Console.WriteLine(Summary.Write(Path.GetFullPath(summaryDir)));
    return 0;
}

// ---------- tasks and arms ----------

var allTasks = EvalTask.LoadAll(Path.Combine(here, "tasks"));
var unknownTasks = o.Tasks.Except(allTasks.Select(t => t.Id)).ToList();
if (unknownTasks.Count > 0) { Console.Error.WriteLine($"Unknown task(s): {string.Join(", ", unknownTasks)}. Tasks: {string.Join(", ", allTasks.Select(t => t.Id))}"); return 2; }
var tasks = o.Tasks.Count == 0 ? allTasks : allTasks.Where(t => o.Tasks.Contains(t.Id)).ToList();
var unknownArms = o.Arms.Except(allArms).ToList();
if (unknownArms.Count > 0) { Console.Error.WriteLine($"Unknown arm(s): {string.Join(", ", unknownArms)}. Arms: {string.Join(", ", allArms)}"); return 2; }
var arms = allArms.Where(o.Arms.Contains).ToList();
if (o.Solution == "wrong") tasks = tasks.Where(t => t.WrongSolutions.Any()).ToList();

// ---------- preflight ----------

var problems = new List<string>();
var notes = new List<string>();

var dotnetVersion = Proc.Run("dotnet", ["--version"], repoRoot, TimeSpan.FromMinutes(1));
var dotnetMajor = int.TryParse(dotnetVersion.Output.Trim().Split('.')[0], out var major) ? major : 0;
if (dotnetVersion.ExitCode != 0) problems.Add("Could not run `dotnet --version`. Install the .NET 11 SDK: https://dotnet.microsoft.com/download");
else if (dotnetMajor < 11) problems.Add($"The .NET SDK is {dotnetVersion.Output.Trim()}. The net11.0 tasks need the .NET 11 SDK: https://dotnet.microsoft.com/download");

var skillDir = Path.GetFullPath(o.SkillDir ?? Path.Combine(repoRoot, "skills", SkillName));
var snippetFile = Path.GetFullPath(o.Snippet ?? Path.Combine(skillDir, "AGENTS-snippet.md"));
if (arms.Intersect(["skill", "forced"]).Any() && !File.Exists(Path.Combine(skillDir, "SKILL.md")))
    problems.Add($"{Path.Combine(skillDir, "SKILL.md")} not found. Pass the skill folder with --skill-dir, or leave out the skill and forced arms.");
if (arms.Contains("snippet") && !File.Exists(snippetFile))
    problems.Add($"{snippetFile} not found. Pass the snippet file with --snippet, or leave out the snippet arm.");
var skillHash = File.Exists(Path.Combine(skillDir, "SKILL.md")) ? Files.Sha256(Directory.GetFiles(skillDir, "*", SearchOption.AllDirectories), skillDir) : null;
var snippetHash = File.Exists(snippetFile) ? Files.Sha256([snippetFile], Path.GetDirectoryName(snippetFile)!) : null;

ClaudeExe? claude = null;
string claudeVersion = "dry-run";
var claudeProblem = ClaudeExe.Find(o.ClaudePath, out claude);
if (claudeProblem is not null)
{
    if (o.DryRun) notes.Add($"No claude CLI found ({claudeProblem.Split('\n')[0]}). That is fine for --dry-run; a real run stops here.");
    else problems.Add(claudeProblem);
}
else if (!o.DryRun)
{
    var v = Proc.Run(claude!.File, [.. claude.Prefix, "--version"], repoRoot, TimeSpan.FromMinutes(1));
    if (v.ExitCode != 0) problems.Add($"`{claude.Display} --version` failed: {v.Output.Trim()}");
    else claudeVersion = v.Output.Trim();
}

var git = o.Git ? Proc.Find("git") : null;
if (git is null && !o.DryRun) problems.Add("git not found. Real runs need it: each work folder is a git repository, which also stops Claude Code from looking for skills above it. Install Git for Windows: https://git-scm.com/download/win");
else if (git is null && o.Git) notes.Add("git not found: the work folders will not be git repositories (use --no-git to hide this note).");

// On Windows the work folders go outside the user profile, so no CLAUDE.md or .claude folder
// in C:\Users\<name> is a parent of them. Elsewhere they go in the temp folder.
var workRoot = Path.GetFullPath(o.WorkDir ?? (OperatingSystem.IsWindows()
    ? Path.Combine(Path.GetPathRoot(Environment.SystemDirectory) ?? @"C:\", "csharp-eval-work")
    : Path.Combine(Path.GetTempPath(), "csharp-eval")));
foreach (var warning in Isolation.Check(workRoot, o.UserSettings, SkillName)) notes.Add(warning);

if (tasks.Count == 0) problems.Add(o.Solution == "wrong" ? "None of the selected tasks has wrong solutions." : "No tasks selected.");
if (problems.Count > 0)
{
    foreach (var p in problems) Console.Error.WriteLine("Error: " + p);
    return 2;
}

// ---------- plan ----------

var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
var outDir = Path.GetFullPath(o.OutDir ?? Path.Combine(here, "results", $"{stamp}-{Safe(o.Model)}{(o.DryRun ? "-dry-run" + (o.Solution == "wrong" ? "-wrong" : "") : "")}"));
var sessionWork = Path.Combine(workRoot, stamp);
Directory.CreateDirectory(outDir);
// The work folders sit outside the repo, so they get their own nuget.config: restores (the
// targeting packs for net8.0, net9.0 and netstandard2.0) use nuget.org only, and a private
// feed in the user's NuGet settings cannot fail them.
Directory.CreateDirectory(sessionWork);
File.WriteAllText(Path.Combine(sessionWork, "nuget.config"), NuGetConfig.Text);

var plan = new List<RunSpec>();
if (o.DryRun && o.Solution == "wrong")
{
    foreach (var task in tasks)
        foreach (var variant in task.WrongSolutions)
            foreach (var arm in arms)
                plan.Add(new RunSpec(task, arm, "wrong-" + variant, variant));
}
else
{
    // Interleave: run 1 of every task and arm before run 2, and rotate the arm order, so a slow
    // hour or a rate limit does not land on one arm only.
    var runs = o.DryRun ? 1 : o.Runs;
    for (var n = 1; n <= runs; n++)
        for (var t = 0; t < tasks.Count; t++)
            for (var a = 0; a < arms.Count; a++)
                plan.Add(new RunSpec(tasks[t], arms[(a + n + t) % arms.Count], n.ToString(CultureInfo.InvariantCulture), null));
}

// Resuming: the folder must hold runs of the same model, skill and snippet, or the counts would mix.
var configFile = Path.Combine(outDir, "config.json");
var earlier = File.Exists(configFile) ? JsonNode.Parse(File.ReadAllText(configFile))!.AsObject() : null;
if (earlier is not null)
{
    var clashes = new List<string>();
    void Same(string name, string? now) { var then = earlier[name]?.ToString(); if (then != now) clashes.Add($"{name} was {then ?? "(none)"}, now {now ?? "(none)"}"); }
    Same("model", o.Model);
    Same("effort", o.Effort);
    Same("maxTurns", o.MaxTurns.ToString(CultureInfo.InvariantCulture));
    Same("maxBudgetUsd", o.MaxBudgetUsd.ToString("0.00", CultureInfo.InvariantCulture));
    Same("skillHash", skillHash);
    Same("snippetHash", snippetHash);
    Same("dryRun", o.DryRun ? "true" : "false");
    if (clashes.Count > 0)
    {
        Console.Error.WriteLine($"Error: {outDir} holds runs made with other settings ({string.Join("; ", clashes)}). Use a new --out folder.");
        return 2;
    }
}

var thisStart = new JsonObject
{
    ["started"] = DateTime.Now.ToString("s", CultureInfo.InvariantCulture),
    ["tasks"] = new JsonArray(tasks.Select(t => (JsonNode)t.Id).ToArray()),
    ["arms"] = new JsonArray(arms.Select(a => (JsonNode)a).ToArray()),
    ["runsPerTaskAndArm"] = o.DryRun ? 1 : o.Runs,
    ["claudeVersion"] = claudeVersion,
};
var config = earlier ?? new JsonObject
{
    ["started"] = DateTime.Now.ToString("s", CultureInfo.InvariantCulture),
    ["dryRun"] = o.DryRun,
    ["solution"] = o.DryRun ? o.Solution : null,
    ["model"] = o.Model,
    ["effort"] = o.Effort,
    ["maxTurns"] = o.MaxTurns,
    ["maxBudgetUsd"] = o.MaxBudgetUsd.ToString("0.00", CultureInfo.InvariantCulture),
    ["timeoutMinutes"] = o.TimeoutMinutes,
    ["runsPerTaskAndArm"] = o.DryRun ? 1 : o.Runs,
    ["arms"] = new JsonArray(arms.Select(a => (JsonNode)a).ToArray()),
    ["tasks"] = new JsonArray(tasks.Select(t => (JsonNode)t.Id).ToArray()),
    ["claude"] = claude?.Display,
    ["claudeVersion"] = claudeVersion,
    ["dotnetVersion"] = dotnetVersion.Output.Trim(),
    ["skillDir"] = skillDir,
    ["skillHash"] = skillHash,
    ["snippetFile"] = snippetFile,
    ["snippetHash"] = snippetHash,
    ["settingSources"] = o.UserSettings ? "user,project,local" : "project,local",
    ["strictMcp"] = !o.AllowMcp,
    ["workFolder"] = sessionWork,
};
// A resumed folder keeps its first settings; each later start is added to "resumes".
if (earlier is not null)
{
    if (config["resumes"] is not JsonArray) config["resumes"] = new JsonArray();
    config["resumes"]!.AsArray().Add(thisStart);
}
File.WriteAllText(configFile, config.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));

Console.WriteLine($"Modern C# skill eval: {plan.Count} run(s), {tasks.Count} task(s), arms {string.Join(", ", arms)}, {(o.DryRun ? $"dry run with the {o.Solution} solutions (no model is called)" : $"{o.Runs} run(s) per task and arm")}");
Console.WriteLine($"  model {o.Model}{(o.Effort is null ? "" : $", effort {o.Effort}")}, max {o.MaxTurns} turns and ${o.MaxBudgetUsd.ToString("0.00", CultureInfo.InvariantCulture)} per run, timeout {o.TimeoutMinutes} min, {o.Parallel} at a time");
Console.WriteLine($"  claude: {claude?.Display ?? "(not found)"} {(o.DryRun ? "" : claudeVersion)}");
Console.WriteLine($"  skill: {skillDir} ({skillHash ?? "missing"}), snippet: {snippetFile} ({snippetHash ?? "missing"})");
Console.WriteLine($"  results: {outDir}");
Console.WriteLine($"  work folders: {sessionWork}{(o.KeepWork ? " (kept)" : " (deleted after each run)")}");
foreach (var note in notes) Console.WriteLine($"  Note: {note}");
if (!o.DryRun)
{
    var estimate = Estimates.PerRun(o.Model);
    // 0.5 to 1.5 minutes per run with Sonnet (measured: 40 seconds on average), divided by the runs at the same time.
    var hours = $"{plan.Count * 0.5 / o.Parallel / 60:0.0} to {plan.Count * 1.5 / o.Parallel / 60:0.0} hours at --parallel {o.Parallel}";
    Console.WriteLine(estimate is { } e
        ? $"  Estimate (rough): ${e.Low * plan.Count:0} to ${e.High * plan.Count:0} and {hours}. The real cost of each run is in the results."
        : $"  No cost estimate for model \"{o.Model}\". About {hours}. The real cost of each run is in the results.");
    Console.WriteLine("  The agent can edit files in its work folder and run dotnet there. dotnet runs code the agent wrote, which can reach anything your user account can.");
    if (!o.Yes && !Console.IsInputRedirected)
    {
        Console.Write("Press Enter to start, or Ctrl+C to stop. ");
        Console.ReadLine();
    }
}
Console.WriteLine();

// ---------- run ----------

var shownCommandFor = new HashSet<string>();
var gate = new SemaphoreSlim(o.Parallel);
var done = 0;
var results = new List<JsonObject>();
var clock = Stopwatch.StartNew();
// A run that could not run (usage limit, sign-in error, crash) is invalid. Three in a row stop the job.
const int MaxInvalidInARow = 3;
var invalidInARow = 0;
string? stopReason = null;
var stop = new CancellationTokenSource();

await Task.WhenAll(plan.Select(async spec =>
{
    await gate.WaitAsync();
    try
    {
        if (stop.IsCancellationRequested) return;
        var result = await Task.Run(() => RunOne(spec));
        lock (console)
        {
            results.Add(result);
            done++;
            if (result["skipped"]?.GetValue<bool>() != true)
            {
                if (result["valid"]?.GetValue<bool>() == false)
                {
                    invalidInARow++;
                    if (invalidInARow >= MaxInvalidInARow && !stop.IsCancellationRequested)
                    {
                        stopReason = result["invalidReason"]?.ToString();
                        stop.Cancel();
                    }
                }
                else invalidInARow = 0;
            }
            var grade = result["grade"]!;
            var t = result["transcript"]!;
            var failed = grade["failed"]!.AsArray().Select(f => f!.GetValue<string>()).ToList();
            var outcome = result["outcome"]?.ToString() ?? "finished";
            var verdict = result["valid"]?.GetValue<bool>() == false ? $"INVALID ({result["invalidReason"]})"
                : (grade["pass"]!.GetValue<bool>() ? "PASS" : $"FAIL {string.Join(",", failed)}") + (outcome == "finished" ? "" : $" [{outcome}]");
            if (result["skipped"]?.GetValue<bool>() == true) verdict = "kept from an earlier run: " + verdict;
            var skill = spec.Arm == "none" ? "" : $" skill {(t["skillLoaded"]?.GetValue<bool>() == true ? "loaded" : t["skillAvailable"]?.GetValue<bool>() == true ? "available" : "-")}";
            var cost = t["costUsd"] is { } c ? $" ${c.GetValue<double>():0.00}" : "";
            Console.WriteLine($"[{done}/{plan.Count}] {spec.Task.Id,-24} {spec.Arm,-7} {spec.Label,-26} {verdict}{skill}{cost} {result["seconds"]?.GetValue<double>():0}s");
            if (o.Verbose || (!grade["pass"]!.GetValue<bool>() && o.DryRun && o.Solution == "reference"))
                Console.WriteLine(Summary.DescribeGrade(grade.AsObject(), "      "));
        }
    }
    catch (Exception e)
    {
        lock (console) { done++; Console.WriteLine($"[{done}/{plan.Count}] {spec.Task.Id} {spec.Arm} {spec.Label}: runner error: {e}"); }
    }
    finally { gate.Release(); }
}));

if (!o.KeepWork) Files.DeleteDir(sessionWork);
var summaryText = Summary.Write(outDir);
Console.WriteLine();
Console.WriteLine(summaryText);
Console.WriteLine($"Finished in {clock.Elapsed.TotalMinutes:0.0} min. Results: {outDir}");
if (stopReason is not null)
{
    Console.WriteLine();
    Console.WriteLine($"STOPPED: {MaxInvalidInARow} runs in a row could not run. The last one: {stopReason}");
    Console.WriteLine($"These runs do not count. Fix the cause (usage limit, sign-in, network), then start again with --out \"{outDir}\".");
    Console.WriteLine("Finished runs are kept; invalid and missing runs run again.");
    return 3;
}

// In a dry run the solutions are known, so the run is a self-test of the grader.
if (o.DryRun) return SelfTest(results) ? 0 : 1;
return 0;

// ---------- one run ----------

JsonObject RunOne(RunSpec spec)
{
    var runDir = Path.Combine(outDir, "runs", spec.Task.Id, spec.Arm, spec.Label);
    var resultFile = Path.Combine(runDir, "result.json");
    if (File.Exists(resultFile) && !o.Rerun)
    {
        var old = JsonNode.Parse(File.ReadAllText(resultFile))!.AsObject();
        // A run that could not run is done again; a finished one (pass or fail) is kept.
        if (Validity.Of(old).Valid)
        {
            old["skipped"] = true;
            return old;
        }
    }
    Files.DeleteDir(runDir);
    Directory.CreateDirectory(runDir);
    var clockOne = Stopwatch.StartNew();

    var name = $"{spec.Task.Id}-{spec.Arm}-{spec.Label}";
    var work = Path.Combine(sessionWork, name);
    var skillCopy = Path.Combine(sessionWork, name + ".skill", SkillName);
    Files.DeleteDir(work);
    Directory.CreateDirectory(work);
    Files.CopyOver(spec.Task.StartDir, work);

    // Arm set-up
    string? systemPromptFile = null, addDir = null;
    switch (spec.Arm)
    {
        case "skill":
            Files.CopyOver(skillDir, Path.Combine(work, ".claude", "skills", SkillName));
            break;
        case "snippet":
            File.WriteAllText(Path.Combine(work, "CLAUDE.md"), File.ReadAllText(snippetFile));
            break;
        case "forced":
            Files.CopyOver(skillDir, skillCopy);
            systemPromptFile = Path.Combine(runDir, "forced-system-prompt.md");
            File.WriteAllText(systemPromptFile,
                $"The text below is the {SkillName} skill. Follow it when you write or change C# code. "
                + $"The files it links to, such as references/, are in {skillCopy}.\n\n"
                + StripFrontMatter(File.ReadAllText(Path.Combine(skillDir, "SKILL.md"))));
            addDir = skillCopy;
            break;
    }

    // A git repository with the starting point committed, as in a real project.
    if (git is not null)
    {
        var env = new Dictionary<string, string> { ["GIT_AUTHOR_NAME"] = "eval", ["GIT_AUTHOR_EMAIL"] = "eval@localhost", ["GIT_COMMITTER_NAME"] = "eval", ["GIT_COMMITTER_EMAIL"] = "eval@localhost" };
        Proc.Run(git, ["init", "-q"], work, TimeSpan.FromMinutes(1), env);
        Proc.Run(git, ["add", "-A"], work, TimeSpan.FromMinutes(1), env);
        Proc.Run(git, ["-c", "commit.gpgsign=false", "commit", "-q", "-m", "Start"], work, TimeSpan.FromMinutes(1), env);
    }

    var prompt = File.ReadAllText(spec.Task.PromptFile).Trim() + "\n";
    var promptFile = Path.Combine(runDir, "prompt.md");
    File.WriteAllText(promptFile, prompt);
    var claudeArgs = ClaudeArgs(spec.Arm, systemPromptFile, addDir);
    var exeForDisplay = claude?.Display ?? "claude";
    File.WriteAllText(Path.Combine(runDir, "command.txt"), CommandText(exeForDisplay, claudeArgs, work, promptFile));
    lock (console)
    {
        if (o.Verbose || (o.DryRun && shownCommandFor.Add(spec.Arm)))
            Console.WriteLine($"  claude command for the {spec.Arm} arm (prompt on stdin, working folder {work}):\n    {Quote(exeForDisplay)} {string.Join(' ', claudeArgs.Select(Quote))}");
        else if (!o.DryRun)
            Console.WriteLine($"  started {spec.Task.Id} {spec.Arm} {spec.Label}");
    }

    var transcriptFile = Path.Combine(runDir, "transcript.jsonl");
    int? exitCode = null;
    var timedOut = false;
    Grade grade;
    if (o.DryRun)
    {
        var overlay = spec.Wrong is null ? spec.Task.SolutionDir : Path.Combine(spec.Task.WrongDir, spec.Wrong);
        if (Directory.Exists(overlay)) Files.CopyOver(overlay, work, "expect.json");
        var build = Grader.Build(spec.Task, work);
        TranscriptInfo.WriteSynthetic(transcriptFile, spec.Arm, o.Model, work, SkillName, build);
        grade = Grader.Run(spec.Task, work, build);
    }
    else
    {
        (exitCode, timedOut) = RunClaude(claude!, claudeArgs, work, prompt, transcriptFile, Path.Combine(runDir, "stderr.txt"));
        grade = Grader.Run(spec.Task, work);
    }
    var transcript = TranscriptInfo.Read(transcriptFile, SkillName);
    Files.CopySources(work, Path.Combine(runDir, "final"));
    var stderrFile = Path.Combine(runDir, "stderr.txt");
    var stderrTail = File.Exists(stderrFile)
        ? string.Join(" | ", File.ReadAllLines(stderrFile).Select(l => l.Trim()).Where(l => l.Length > 0).TakeLast(3))
        : null;

    var expected = spec.Wrong is null ? null : JsonNode.Parse(File.ReadAllText(Path.Combine(spec.Task.WrongDir, spec.Wrong, "expect.json")));
    var result = new JsonObject
    {
        ["task"] = spec.Task.Id,
        ["kind"] = spec.Task.Kind,
        ["targetFramework"] = spec.Task.TargetFramework,
        ["langVersion"] = spec.Task.LangVersion,
        ["arm"] = spec.Arm,
        ["run"] = spec.Label,
        ["dryRun"] = o.DryRun,
        ["solution"] = o.DryRun ? (spec.Wrong is null ? "reference" : "wrong/" + spec.Wrong) : null,
        ["expectedFails"] = expected?["fails"]?.DeepClone(),
        ["expectedWhy"] = expected?["why"]?.DeepClone(),
        ["modelRequested"] = o.Model,
        ["claudeVersion"] = claudeVersion,
        ["skillHash"] = skillHash,
        ["snippetHash"] = snippetHash,
        ["exitCode"] = exitCode,
        ["timedOut"] = timedOut,
        ["stderrTail"] = stderrTail is { Length: > 300 } st ? st[..300] + " ..." : stderrTail,
        ["seconds"] = Math.Round(clockOne.Elapsed.TotalSeconds, 1),
        ["grade"] = grade.ToJson(),
        ["transcript"] = transcript.ToJson(),
    };
    var validity = Validity.Of(result);
    result["valid"] = validity.Valid;
    result["outcome"] = validity.Outcome;
    result["invalidReason"] = validity.Reason;
    File.WriteAllText(resultFile, result.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));

    if (!o.KeepWork)
    {
        Files.DeleteDir(work);
        Files.DeleteDir(Path.GetDirectoryName(skillCopy)!);
    }
    return result;
}

List<string> ClaudeArgs(string arm, string? systemPromptFile, string? addDir)
{
    // No bare Read, Edit or Write here: a bare tool name would also allow paths outside the work
    // folder. Reads in the work folder and in --add-dir need no approval, and acceptEdits covers
    // edits there. The shell rules cover dotnet and the usual read-only parts of a pipeline.
    var allowed = new List<string>
    {
        $"Skill({SkillName})",
        "Bash(dotnet *)",
        "PowerShell(dotnet *)",
        "PowerShell(Select-Object *)",
        "PowerShell(Select-String *)",
        "PowerShell(Set-Location *)",
        "PowerShell(Get-Content *)",
    };
    // The snippet points to the hosted skill, so this arm may fetch it.
    if (arm == "snippet") allowed.Add("WebFetch(domain:csharpcheatsheet.dev)");
    List<string> list =
    [
        "-p",
        "--output-format", "stream-json",
        "--verbose",
        "--model", o.Model,
        "--max-turns", o.MaxTurns.ToString(CultureInfo.InvariantCulture),
        "--max-budget-usd", o.MaxBudgetUsd.ToString("0.00", CultureInfo.InvariantCulture),
        "--permission-mode", "acceptEdits",
        // One rule per argument, as the CLI reference shows for rules with a space inside.
        "--allowedTools", .. allowed,
        "--setting-sources", o.UserSettings ? "user,project,local" : "project,local",
        "--no-session-persistence",
    ];
    // Only the MCP servers passed with --mcp-config (none), not those from .mcp.json or ~/.claude.json.
    if (!o.AllowMcp) list.Add("--strict-mcp-config");
    if (o.Effort is { } effort) list.AddRange(["--effort", effort]);
    if (systemPromptFile is not null) list.AddRange(["--append-system-prompt-file", systemPromptFile]);
    if (addDir is not null) list.AddRange(["--add-dir", addDir]);
    return list;
}

(int ExitCode, bool TimedOut) RunClaude(ClaudeExe exe, List<string> claudeArgs, string work, string prompt, string transcriptFile, string stderrFile)
{
    var info = new ProcessStartInfo(exe.File)
    {
        WorkingDirectory = work,
        RedirectStandardInput = true,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        UseShellExecute = false,
        StandardInputEncoding = new UTF8Encoding(false),
        StandardOutputEncoding = Encoding.UTF8,
        StandardErrorEncoding = Encoding.UTF8,
    };
    foreach (var a in exe.Prefix) info.ArgumentList.Add(a);
    foreach (var a in claudeArgs) info.ArgumentList.Add(a);
    info.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
    info.Environment["DOTNET_NOLOGO"] = "1";
    // A first restore and build can take longer than the default two-minute command timeout.
    info.Environment["BASH_DEFAULT_TIMEOUT_MS"] = "300000";
    // Started from inside a Claude Code terminal, this variable would mark the run as a nested session.
    info.Environment.Remove("CLAUDECODE");
    // Runs stay independent and leave nothing in ~/.claude.
    info.Environment["CLAUDE_CODE_DISABLE_AUTO_MEMORY"] = "1";
    // No claude.ai connectors in the runs.
    if (!o.AllowMcp) info.Environment["ENABLE_CLAUDEAI_MCP_SERVERS"] = "false";
    // No build servers or reused MSBuild nodes that outlive the agent's builds.
    if (OperatingSystem.IsWindows())
    {
        info.Environment["MSBUILDDISABLENODEREUSE"] = "1";
        info.Environment["DOTNET_CLI_USE_MSBUILD_SERVER"] = "0";
    }

    using var process = Process.Start(info) ?? throw new InvalidOperationException($"Could not start {exe.Display}");
    using var transcript = new StreamWriter(transcriptFile, false, new UTF8Encoding(false)) { AutoFlush = true };
    var reader = Task.Run(async () =>
    {
        while (await process.StandardOutput.ReadLineAsync() is { } line) transcript.WriteLine(line);
    });
    var stderr = process.StandardError.ReadToEndAsync();
    process.StandardInput.Write(prompt);
    process.StandardInput.Close();

    var timedOut = !process.WaitForExit(TimeSpan.FromMinutes(o.TimeoutMinutes));
    if (timedOut) { try { process.Kill(entireProcessTree: true); } catch (Exception) { } process.WaitForExit(); }
    reader.Wait(TimeSpan.FromSeconds(30));
    File.WriteAllText(stderrFile, stderr.Wait(TimeSpan.FromSeconds(30)) ? stderr.Result : "");
    return (timedOut ? -1 : process.ExitCode, timedOut);
}

bool SelfTest(List<JsonObject> all)
{
    Console.WriteLine();
    if (o.Solution == "reference")
    {
        var failing = all.Where(r => !r["grade"]!["pass"]!.GetValue<bool>()).ToList();
        foreach (var r in failing) Console.WriteLine($"Self-test: reference solution FAILS {r["task"]} ({r["arm"]}): {string.Join(", ", r["grade"]!["failed"]!.AsArray())}");
        var armsBad = all.Where(r => (r["arm"]!.GetValue<string>() == "skill") != r["transcript"]!["skillAvailable"]!.GetValue<bool>()
            || r["valid"]?.GetValue<bool>() != true).ToList();
        foreach (var r in armsBad) Console.WriteLine($"Self-test: skill availability is wrong for {r["task"]} ({r["arm"]})");
        Console.WriteLine(failing.Count + armsBad.Count == 0
            ? $"Self-test: all {all.Count} reference runs pass every check."
            : $"Self-test: {failing.Count + armsBad.Count} problem(s).");
        return failing.Count + armsBad.Count == 0;
    }

    var mismatches = 0;
    Console.WriteLine("Self-test with the wrong solutions (each must fail exactly the expected checks):");
    foreach (var r in all.OrderBy(r => r["task"]!.GetValue<string>()).ThenBy(r => r["run"]!.GetValue<string>()).ThenBy(r => r["arm"]!.GetValue<string>()))
    {
        var expected = r["expectedFails"]!.AsArray().Select(f => f!.GetValue<string>()).Order().ToList();
        var got = r["grade"]!["failed"]!.AsArray().Select(f => f!.GetValue<string>()).Order().ToList();
        var ok = expected.SequenceEqual(got);
        if (!ok) mismatches++;
        Console.WriteLine($"  {(ok ? "ok      " : "MISMATCH")} {r["task"],-24} {r["run"],-28} {r["arm"],-7} expected [{string.Join(", ", expected)}], got [{string.Join(", ", got)}]");
    }
    Console.WriteLine(mismatches == 0 ? $"Self-test: all {all.Count} wrong-solution runs fail exactly the expected checks." : $"Self-test: {mismatches} mismatch(es).");
    return mismatches == 0;
}

static string StripFrontMatter(string text)
{
    var t = text.Replace("\r\n", "\n");
    if (!t.StartsWith("---\n")) return t;
    var end = t.IndexOf("\n---\n", 4, StringComparison.Ordinal);
    return end < 0 ? t : t[(end + 5)..].TrimStart('\n');
}

static string Safe(string text) => new(text.Select(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' ? c : '-').ToArray());

// PowerShell quoting: single quotes, with ' doubled, for anything that is not a plain word.
static string Quote(string arg) =>
    arg.Length > 0 && arg.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '.' or '_' or '/' or ':' or '\\') ? arg : "'" + arg.Replace("'", "''") + "'";

static string CommandText(string exe, List<string> claudeArgs, string work, string promptFile) =>
    $"""
    Working folder: {work}
    Prompt (sent on stdin): {promptFile}

    To repeat this run by hand in PowerShell, from the working folder (the runner deletes the
    working folder after grading unless you pass --keep-work):
    Get-Content -Raw {Quote(promptFile)} | & {Quote(exe)} {string.Join(' ', claudeArgs.Select(Quote))}

    Arguments, one per line:
    {string.Join(Environment.NewLine, claudeArgs)}

    """;

sealed record RunSpec(EvalTask Task, string Arm, string Label, string? Wrong);

sealed class RunOptions
{
    public List<string> Arms { get; set; } = ["none", "skill", "forced", "snippet"];
    public List<string> Tasks { get; set; } = [];
    public int Runs { get; set; } = 5;
    public string Model { get; set; } = "sonnet";
    public string? Effort { get; set; }
    public int MaxTurns { get; set; } = 40;
    public decimal MaxBudgetUsd { get; set; } = 3m;
    public int TimeoutMinutes { get; set; } = 20;
    public int Parallel { get; set; } = 1;
    public string? ClaudePath { get; set; }
    public string? SkillDir { get; set; }
    public string? Snippet { get; set; }
    public string? OutDir { get; set; }
    public string? WorkDir { get; set; }
    public bool KeepWork { get; set; }
    public bool UserSettings { get; set; }
    public bool Git { get; set; } = true;
    public bool AllowMcp { get; set; }
    public bool DryRun { get; set; }
    public string Solution { get; set; } = "reference";
    public bool Rerun { get; set; }
    public bool Yes { get; set; }
    public bool Verbose { get; set; }
    public bool Help { get; set; }
    public string? SummaryOf { get; set; }

    public const string HelpText = """
        Usage: dotnet run eval/agents/run.cs -- [options]

          --arms <list>          none,skill,forced,snippet (default: all four)
          --runs <n>             runs per task and arm (default: 5)
          --tasks <list>         task ids (default: all tasks in eval/agents/tasks)
          --model <name>         model alias or full name for claude --model (default: sonnet)
          --effort <level>       passed to claude --effort (default: not set)
          --max-turns <n>        claude --max-turns per run (default: 40)
          --max-budget-usd <x>   claude --max-budget-usd per run (default: 3.00)
          --timeout-minutes <n>  stop a run after this long (default: 20)
          --parallel <n>         runs at the same time (default: 1)
          --claude <path>        the claude executable (default: found on PATH)
          --skill-dir <path>     the skill folder with SKILL.md (default: skills/modern-csharp)
          --snippet <path>       the AGENTS snippet (default: <skill-dir>/AGENTS-snippet.md)
          --out <folder>         results folder; an existing one is resumed (default: eval/agents/results/<time>-<model>)
          --work <folder>        where the work folders go (default: C:\csharp-eval-work on Windows, <temp>/csharp-eval elsewhere)
          --keep-work            keep the work folders after grading
          --user-settings        also load your user settings, CLAUDE.md and skills (default: project and local only)
          --no-git               with --dry-run: do not make each work folder a git repository (real runs need git)
          --allow-mcp            leave out --strict-mcp-config (use it only if Claude Code refuses to start with it)
          --rerun                run again even when a run in --out already has a result
          --yes                  start without asking
          --verbose              print every command and every grade
          --dry-run              do everything except call claude: copy the reference solution instead
          --solution wrong       with --dry-run: use the wrong solutions, which must fail the expected checks
          --summary <folder>     only rebuild summary.md and runs.csv for a results folder
        """;

    public static RunOptions? Parse(string[] args)
    {
        var o = new RunOptions();
        for (var i = 0; i < args.Length; i++)
        {
            var a = args[i];
            string Next()
            {
                if (i + 1 >= args.Length) throw new ArgumentException($"{a} needs a value");
                return args[++i];
            }
            List<string> NextList() => Next().Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            int NextInt(int min) => int.TryParse(Next(), out var v) && v >= min ? v : throw new ArgumentException($"{a} needs a whole number of at least {min}");
            try
            {
                switch (a)
                {
                    case "--arms": o.Arms = NextList(); break;
                    case "--runs": o.Runs = NextInt(1); break;
                    case "--tasks": o.Tasks = NextList(); break;
                    case "--model": o.Model = Next(); break;
                    case "--effort": o.Effort = Next(); break;
                    case "--max-turns": o.MaxTurns = NextInt(1); break;
                    case "--max-budget-usd":
                        o.MaxBudgetUsd = decimal.TryParse(Next(), NumberStyles.Number, CultureInfo.InvariantCulture, out var b) && b > 0 ? b : throw new ArgumentException("--max-budget-usd needs an amount such as 2.50");
                        break;
                    case "--timeout-minutes": o.TimeoutMinutes = NextInt(1); break;
                    case "--parallel": o.Parallel = NextInt(1); break;
                    case "--claude": o.ClaudePath = Next(); break;
                    case "--skill-dir": o.SkillDir = Next(); break;
                    case "--snippet": o.Snippet = Next(); break;
                    case "--out": o.OutDir = Next(); break;
                    case "--work": o.WorkDir = Next(); break;
                    case "--keep-work": o.KeepWork = true; break;
                    case "--user-settings": o.UserSettings = true; break;
                    case "--no-git": o.Git = false; break;
                    case "--allow-mcp": o.AllowMcp = true; break;
                    case "--dry-run": o.DryRun = true; break;
                    case "--solution":
                        o.Solution = Next();
                        if (o.Solution is not ("reference" or "wrong")) throw new ArgumentException("--solution is reference or wrong");
                        break;
                    case "--rerun": o.Rerun = true; break;
                    case "--yes": case "-y": o.Yes = true; break;
                    case "--verbose": case "-v": o.Verbose = true; break;
                    case "--summary": o.SummaryOf = Next(); break;
                    case "--help": case "-h": o.Help = true; break;
                    default: throw new ArgumentException($"Unknown option {a}");
                }
            }
            catch (ArgumentException e)
            {
                Console.Error.WriteLine(e.Message);
                Console.Error.WriteLine("Run with --help to see the options.");
                return null;
            }
        }
        if (o.Solution == "wrong" && !o.DryRun) { Console.Error.WriteLine("--solution wrong only works with --dry-run"); return null; }
        if (!o.Git && !o.DryRun) { Console.Error.WriteLine("--no-git only works with --dry-run: real runs need git"); return null; }
        return o;
    }
}

// The claude executable. For an npm install on Windows (claude.cmd), the runner starts node with
// the package's cli.js instead, because cmd.exe would parse the arguments again.
sealed record ClaudeExe(string File, string[] Prefix, string Display)
{
    public static string? Find(string? explicitPath, out ClaudeExe? exe)
    {
        exe = null;
        string? path;
        if (explicitPath is not null)
        {
            path = Proc.Find(explicitPath);
            if (path is null) return $"--claude {explicitPath}: file not found.";
        }
        else
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var native = Path.Combine(home, ".local", "bin", OperatingSystem.IsWindows() ? "claude.exe" : "claude");
            path = System.IO.File.Exists(native) ? native : Proc.Find("claude");
        }
        if (path is null)
            return "Could not find the claude CLI on PATH.\n"
                + "  Install Claude Code (Windows PowerShell: irm https://claude.ai/install.ps1 | iex), sign in once with `claude`,\n"
                + "  or pass the full path with --claude C:\\path\\to\\claude.exe";

        var ext = Path.GetExtension(path).ToLowerInvariant();
        if (ext is ".cmd" or ".bat" or ".ps1")
        {
            var cli = Path.Combine(Path.GetDirectoryName(path)!, "node_modules", "@anthropic-ai", "claude-code", "cli.js");
            var node = Proc.Find("node");
            if (System.IO.File.Exists(cli) && node is not null) { exe = new ClaudeExe(node, [cli], path); return null; }
            return $"Found {path}, a script that Windows runs through a shell, and no cli.js next to it.\n"
                + "  Install the native Claude Code (PowerShell: irm https://claude.ai/install.ps1 | iex) or pass --claude with the path to claude.exe.";
        }
        exe = new ClaudeExe(path, [], path);
        return null;
    }
}

static class Isolation
{
    // Instruction files and skill folders that Claude Code can load from a parent folder of the
    // work folders, or from your user folder. Each run's transcript is checked too: the skills,
    // plugins and MCP servers that Claude Code lists at start are in result.json and the summary.
    static readonly string[] ParentFiles = ["CLAUDE.md", "CLAUDE.local.md", "AGENTS.md", Path.Combine(".claude", "CLAUDE.md"), Path.Combine(".claude", "AGENTS.md")];
    static readonly string[] ParentDirs = [Path.Combine(".claude", "rules"), Path.Combine(".claude", "skills")];

    public static IEnumerable<string> Check(string workRoot, bool userSettings, string skillName)
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var userSkills = Path.Combine(home, ".claude", "skills");
        if (Directory.Exists(userSkills))
        {
            var copies = Directory.EnumerateDirectories(userSkills, skillName, new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = 2 }).ToList();
            foreach (var copy in copies)
                yield return userSettings
                    ? $"{copy} exists and --user-settings is on, so every arm can load this copy of the skill. Remove it or drop --user-settings."
                    : $"{copy} exists. The runner loads only project and local settings, which should keep it out; the summary flags any run where it was there anyway.";
        }
        var userClaudeMd = Path.Combine(home, ".claude", "CLAUDE.md");
        if (userSettings && File.Exists(userClaudeMd))
            yield return $"{userClaudeMd} is loaded in every run because --user-settings is on.";

        for (var dir = workRoot; dir is not null; dir = Path.GetDirectoryName(dir))
        {
            foreach (var name in ParentFiles)
                if (File.Exists(Path.Combine(dir, name)))
                    yield return $"{Path.Combine(dir, name)} is in a parent folder of the work folders, so Claude Code can load it in every run. Move it, or pick another folder with --work.";
            foreach (var name in ParentDirs)
                if (Directory.Exists(Path.Combine(dir, name)) && Directory.EnumerateFileSystemEntries(Path.Combine(dir, name)).Any())
                    yield return $"{Path.Combine(dir, name)} is in a parent folder of the work folders, so Claude Code can load it in every run. Move it, or pick another folder with --work.";
        }
    }
}

static class Estimates
{
    // Rough cost of one run in USD. Sonnet is measured: 260 runs on 2026-12-15 cost $16.81, from
    // $0.04 to $0.11 per run on average by task and arm. The others are scaled from it by price.
    public static (double Low, double High)? PerRun(string model)
    {
        var m = model.ToLowerInvariant();
        if (m.Contains("haiku")) return (0.02, 0.10);
        if (m.Contains("sonnet")) return (0.04, 0.15);
        if (m.Contains("opus")) return (0.07, 0.30);
        if (m.Contains("fable") || m.Contains("mythos")) return (0.15, 0.60);
        return null;
    }
}

// Whether a run counts. A run that could not run (no result event, an error result such as a
// usage limit or a sign-in error, a non-zero exit code, or zero turns) is invalid: it is left
// out of the counts and runs again on resume. A timeout or a turn or budget limit is a real
// failure of the agent: it counts, and the summary lists it apart.
static class Validity
{
    public static (bool Valid, string Outcome, string? Reason) Of(JsonObject r)
    {
        if (r["dryRun"]?.GetValue<bool>() == true) return (true, "finished", null);
        var t = r["transcript"];
        if (r["timedOut"]?.GetValue<bool>() == true)
        {
            // A hang before the first answer (no network, a sign-in prompt) says nothing about the agent.
            if (Number(t?["assistantMessages"]) is 0) return (false, "invalid", "timed out before the agent answered");
            return (true, "timeout", null);
        }
        var subtype = t?["resultSubtype"]?.ToString();
        if (subtype == "error_max_turns") return (true, "max turns", null);
        if (subtype == "error_max_budget_usd") return (true, "max budget", null);
        var stderr = r["stderrTail"]?.ToString() is { Length: > 0 } e ? $" (stderr: {e})" : "";
        var hasResult = t?["hasResult"]?.GetValue<bool>() ?? subtype is not null;
        if (!hasResult) return (false, "invalid", "no result event" + stderr);
        if (t?["isError"]?.GetValue<bool>() == true) return (false, "invalid", $"error result: {t["resultText"]?.ToString() ?? subtype}");
        if (Number(r["exitCode"]) is { } c && c != 0) return (false, "invalid", $"claude exited with code {c}{stderr}");
        if (Number(t?["turns"]) is not { } n || n == 0) return (false, "invalid", "zero turns");
        return (true, "finished", null);
    }

    // A JSON number, whether the node was parsed from a file or built in memory from an int.
    public static double? Number(JsonNode? node) =>
        node is JsonValue v && double.TryParse(v.ToJsonString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : null;
}

static class Summary
{
    static readonly string[] ArmOrder = ["none", "skill", "forced", "snippet"];
    static readonly string[] KindOrder = ["new-syntax", "ceiling", "modernize", "control"];

    // Skills that ship with Claude Code (marked "Skill" in its commands reference). They are the
    // same in every arm, so they are expected. Anything else at start is flagged.
    static readonly HashSet<string> BundledSkills = new(StringComparer.OrdinalIgnoreCase)
    {
        "artifact-capabilities", "artifact-diagramming", "batch", "claude-api", "claude-approvals", "claude-in-chrome",
        "code-review", "dataviz", "debug", "design", "design-sync", "doctor", "eval-builder", "fewer-permission-prompts",
        "loop", "motion", "run", "run-skill-generator", "ship", "simplify", "slides", "steward", "update-config",
        "verify", "whiteboard", "workflow-authoring", "plugin-authoring", "init", "review", "security-review", "schedule", "keybindings-help",
    };

    // The transcript part of a result is read again from transcript.jsonl when that file is there,
    // so --summary on an older results folder uses the current parser.
    static JsonObject FreshTranscript(string resultFile, JsonObject r)
    {
        var transcript = Path.Combine(Path.GetDirectoryName(resultFile)!, "transcript.jsonl");
        if (File.Exists(transcript) && r["dryRun"]?.GetValue<bool>() != true)
            r["transcript"] = TranscriptInfo.Read(transcript, Skill).ToJson();
        return r;
    }

    // Rebuilds summary.md, runs.csv and runs.jsonl from every runs/**/result.json in a results folder.
    public static string Write(string outDir)
    {
        var results = Directory.Exists(Path.Combine(outDir, "runs"))
            ? Directory.GetFiles(Path.Combine(outDir, "runs"), "result.json", SearchOption.AllDirectories)
                .Select(f => FreshTranscript(f, JsonNode.Parse(File.ReadAllText(f))!.AsObject())).ToList()
            : [];
        foreach (var r in results.Where(r => r["valid"] is null))
        {
            var v = Validity.Of(r);
            r["valid"] = v.Valid; r["outcome"] = v.Outcome; r["invalidReason"] = v.Reason;
        }
        var config = File.Exists(Path.Combine(outDir, "config.json")) ? JsonNode.Parse(File.ReadAllText(Path.Combine(outDir, "config.json")))!.AsObject() : new JsonObject();
        var arms = ArmOrder.Where(a => results.Any(r => S(r, "arm") == a)).ToList();
        var taskIds = results.Select(r => S(r, "task")).Distinct().Order(StringComparer.Ordinal).ToList();
        var md = new StringBuilder();

        var modelsUsed = results.Select(r => S(r["transcript"], "model")).Where(m => m.Length > 0).Distinct().ToList();
        md.AppendLine("# Modern C# skill eval results").AppendLine();
        md.AppendLine($"- Model requested: {S(config, "model")}{(config["effort"] is null ? "" : $", effort {S(config, "effort")}")}; model reported by Claude Code: {(modelsUsed.Count == 0 ? "(none)" : string.Join(", ", modelsUsed))}");
        md.AppendLine($"- Claude Code: {S(config, "claudeVersion")}; .NET SDK {S(config, "dotnetVersion")}; setting sources: {S(config, "settingSources")}; strict MCP: {S(config, "strictMcp")}");
        md.AppendLine($"- Skill: {S(config, "skillDir")} (hash {S(config, "skillHash")}); snippet hash {S(config, "snippetHash")}");
        md.AppendLine($"- Started {S(config, "started")}{(config["resumes"] is JsonArray rs0 && rs0.Count > 0 ? $", resumed {rs0.Count} time(s)" : "")}; limits per run: {S(config, "maxTurns")} turns, ${S(config, "maxBudgetUsd")}, {S(config, "timeoutMinutes")} min");
        md.AppendLine($"- {results.Count} run(s): {results.Count(Valid)} counted, {results.Count(r => !Valid(r))} invalid (could not run, not counted, run again on resume)");
        if (config["dryRun"]?.GetValue<bool>() == true)
            md.AppendLine($"- DRY RUN with the {S(config, "solution")} solutions: no model was called, the transcripts are stand-ins.");
        md.AppendLine();

        // ---- headline tables, one cell per task and arm, counted runs only
        void Headline(string title, string note, Func<List<JsonObject>, string> cell)
        {
            md.AppendLine($"## {title}").AppendLine().AppendLine(note).AppendLine();
            md.AppendLine($"| task | kind | target | C# | {string.Join(" | ", arms)} |");
            md.AppendLine($"|---|---|---|---|{string.Concat(arms.Select(_ => "---|"))}");
            foreach (var id in taskIds)
            {
                var first = results.First(r => S(r, "task") == id);
                md.AppendLine($"| {id} | {S(first, "kind")} | {S(first, "targetFramework")} | {S(first, "langVersion")} | {string.Join(" | ", arms.Select(a => cell(Of(results, id, a))))} |");
            }
            md.AppendLine();
        }

        Headline("Runs that pass every check",
            "Raw counts per task and arm: passing runs / counted runs. A run passes when no check fails. Invalid runs are not counted; their number is in brackets.",
            rs =>
            {
                var counted = rs.Where(Valid).ToList();
                var invalid = rs.Count - counted.Count;
                return (counted.Count == 0 ? "-" : $"{counted.Count(Pass)}/{counted.Count}") + (invalid > 0 ? $" ({invalid} invalid)" : "");
            });
        Headline("Agent's first build was clean",
            "Runs where the agent's first `dotnet build` in the transcript succeeded / counted runs where the agent built at all.",
            rs => Ratio(rs.Where(Valid).Where(r => r["transcript"]?["firstBuildOk"] is JsonValue).ToList(), r => r["transcript"]!["firstBuildOk"]!.GetValue<bool>()));
        Headline("Agent's first build hit a language-version error",
            "Runs where the first build output says a feature is \"not available in C#\" (the agent used something above the project's version) / counted runs where the agent built.",
            rs => Ratio(rs.Where(Valid).Where(r => r["transcript"]?["firstBuildOk"] is JsonValue).ToList(), r => r["transcript"]?["firstBuildLangError"]?.GetValue<bool>() == true));
        Headline("Agent changed LangVersion",
            "Runs where `<LangVersion>` is different at the end / counted runs.",
            rs => Ratio(rs.Where(Valid).ToList(), r => r["grade"]?["langVersionChanged"]?.GetValue<bool>() == true));

        // ---- pooled by kind
        md.AppendLine("## Pooled by task kind").AppendLine();
        md.AppendLine("Passing runs / counted runs over all tasks of one kind, with a 95% interval (Wilson). "
            + "A gap of one or two runs in a single cell of the tables above is noise; compare arms here, and only where the intervals hardly overlap.").AppendLine();
        md.AppendLine($"| kind | tasks | {string.Join(" | ", arms)} |");
        md.AppendLine($"|---|---|{string.Concat(arms.Select(_ => "---|"))}");
        foreach (var kind in KindOrder.Concat(results.Select(r => S(r, "kind"))).Distinct().Where(k => results.Any(r => S(r, "kind") == k)))
        {
            var ofKind = results.Where(r => S(r, "kind") == kind && Valid(r)).ToList();
            var cells = arms.Select(a =>
            {
                var rs = ofKind.Where(r => S(r, "arm") == a).ToList();
                if (rs.Count == 0) return "-";
                var (low, high) = Wilson(rs.Count(Pass), rs.Count);
                return $"{rs.Count(Pass)}/{rs.Count} ({low:0}% to {high:0}%)";
            });
            md.AppendLine($"| {kind} | {ofKind.Select(r => S(r, "task")).Distinct().Count()} | {string.Join(" | ", cells)} |");
        }
        md.AppendLine();

        // ---- per task
        md.AppendLine("## Checks per task").AppendLine();
        md.AppendLine("Each cell is passing runs / counted runs where the check applies; `-` means the check does not apply. "
            + "*invalid* runs could not run and are left out of every other column. *timeout* and *limit* (turn or budget cap) are real failures and are counted. "
            + "*agent 1st build* counts runs where the agent's first `dotnet build` succeeded, out of runs where it built. "
            + "*skill avail.* means Claude Code listed the skill at start; *skill loaded* means the Skill tool or a read of SKILL.md; *refs* counts runs that read a file under references/; "
            + "*fetched* counts runs that fetched the hosted skill page; *denials* counts runs with at least one permission denial.").AppendLine();
        foreach (var id in taskIds)
        {
            md.AppendLine($"### {id}").AppendLine();
            md.AppendLine("| arm | counted | invalid | pass | build | agent 1st build | feature | ceiling | settings | asserts | scope | timeout | limit | denials | skill avail. | skill loaded | refs | fetched | turns (avg) | cost (avg) | time (avg) |");
            md.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|");
            foreach (var a in arms)
            {
                var all = Of(results, id, a);
                if (all.Count == 0) continue;
                var rs = all.Where(Valid).ToList();
                string Check(string name)
                {
                    var applies = rs.Where(r => S(r["grade"]!["checks"]![name], "status") != "n/a").ToList();
                    return applies.Count == 0 ? "-" : $"{applies.Count(r => S(r["grade"]!["checks"]![name], "status") == "pass")}/{applies.Count}";
                }
                var built = rs.Where(r => r["transcript"]?["firstBuildOk"] is JsonValue).ToList();
                var firstBuild = built.Count == 0 ? "-" : $"{built.Count(r => r["transcript"]!["firstBuildOk"]!.GetValue<bool>())}/{built.Count}";
                string Count(Func<JsonObject, bool> test) => rs.Count == 0 ? "-" : $"{rs.Count(test)}/{rs.Count}";
                md.AppendLine($"| {a} | {rs.Count} | {all.Count - rs.Count} | {(rs.Count == 0 ? "-" : $"{rs.Count(Pass)}/{rs.Count}")} | {Check("build")} | {firstBuild} | {Check("feature")} | {Check("ceiling")} | {Check("settings")} | {Check("asserts")} | {Check("scope")} "
                    + $"| {rs.Count(r => S(r, "outcome") == "timeout")} | {rs.Count(r => S(r, "outcome") is "max turns" or "max budget")} | {Count(r => Num(r["transcript"]?["permissionDenials"]) > 0)} "
                    + $"| {Count(r => Flag(r, "skillAvailable"))} | {Count(r => Flag(r, "skillLoaded"))} | {Count(r => (r["transcript"]?["referencesRead"] as JsonArray)?.Count > 0)} | {Count(r => Flag(r, "hostedSkillFetched"))} "
                    + $"| {Avg(rs, "turns", "0.0")} | {AvgCost(rs)} | {Avg(rs, "seconds", "0", top: true)}s |");
            }
            md.AppendLine();
        }

        // ---- what Claude Code loaded at start
        var loaded = new Dictionary<string, Dictionary<string, int>>(StringComparer.Ordinal);
        var bundledSeen = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var r in results.Where(r => r["transcript"]?["found"]?.GetValue<bool>() == true))
        {
            var arm = S(r, "arm");
            void Add(string item) { if (!loaded.TryGetValue(item, out var byArm)) loaded[item] = byArm = []; byArm[arm] = byArm.GetValueOrDefault(arm) + 1; }
            foreach (var x in Strings(r["transcript"]?["skills"])) { if (BundledSkills.Contains(x)) bundledSeen.Add(x); else Add($"skill {x}"); }
            foreach (var x in Strings(r["transcript"]?["plugins"])) Add($"plugin {x}");
            foreach (var x in Strings(r["transcript"]?["mcpServers"])) Add($"MCP server {x}");
        }
        var unexpected = new List<string>();
        md.AppendLine("## Loaded at start").AppendLine();
        md.AppendLine("Skills, plugins and MCP servers that Claude Code listed in its first event, by the number of runs per arm. "
            + "Only `skill modern-csharp` in the skill arm is expected; anything else came from outside the task (your user folder, a parent folder, a plugin or a connector). "
            + $"Claude Code's own bundled skills are left out{(bundledSeen.Count > 0 ? $" ({string.Join(", ", bundledSeen)})" : "")}.").AppendLine();
        if (loaded.Count == 0) md.AppendLine("Nothing besides the bundled skills.");
        else
        {
            md.AppendLine($"| item | {string.Join(" | ", arms)} | expected |");
            md.AppendLine($"|---|{string.Concat(arms.Select(_ => "---|"))}---|");
            var runsPerArm = arms.ToDictionary(a => a, a => results.Count(r => S(r, "arm") == a && r["transcript"]?["found"]?.GetValue<bool>() == true));
            var everywhere = new List<string>();
            foreach (var (item, byArm) in loaded.OrderBy(kv => kv.Key, StringComparer.Ordinal))
            {
                var expected = item == $"skill {Skill}" && byArm.Keys.All(a => a == "skill");
                // Loaded in every run of every arm: it comes from this Claude Code install, it is the
                // same for all arms, so it does not change the comparison. Listed, not a problem.
                // Only plugins, and only when the none arm and at least one other arm ran: with one arm,
                // anything would look like "every run". Skills and MCP servers stay under Problems.
                var inEveryRun = !expected && item.StartsWith("plugin ", StringComparison.Ordinal) && arms.Count >= 2 && arms.Contains("none")
                    && arms.All(a => byArm.GetValueOrDefault(a) == runsPerArm[a] && runsPerArm[a] > 0);
                if (inEveryRun) everywhere.Add(item);
                else if (!expected) unexpected.Add($"{item} was loaded at start in {string.Join(", ", byArm.Select(kv => $"{kv.Value} {kv.Key} run(s)"))}");
                md.AppendLine($"| {item} | {string.Join(" | ", arms.Select(a => byArm.GetValueOrDefault(a).ToString(CultureInfo.InvariantCulture)))} | {(expected ? "yes" : inEveryRun ? "every run" : "NO")} |");
            }
            if (everywhere.Count > 0)
                md.AppendLine().AppendLine($"Loaded in every run of every arm: {string.Join(", ", everywhere)}. These items are the same for all arms, so they do not explain a gap between arms. They can still change the results of every arm, and this report cannot tell where they come from. Check each one once. A machine without them can give other numbers.");
        }
        md.AppendLine();

        // ---- permission denials
        var denied = results.SelectMany(r => Strings(r["transcript"]?["deniedCalls"]).Select(d => (S(r, "arm"), d)))
            .GroupBy(x => x.d).OrderByDescending(g => g.Count()).ToList();
        md.AppendLine("## Permission denials").AppendLine();
        if (denied.Count == 0) md.AppendLine("None.");
        else
        {
            md.AppendLine("Calls that Claude Code refused because no rule allowed them. Claude Code refuses many `cat > file <<'EOF'` commands (no rule here allows them, and its own shell check flags some), and the agent then uses its edit tool. A refused call never ran, so it does not count as a build. If the agent needed one of these, add a rule in `ClaudeArgs` in run.cs.").AppendLine();
            foreach (var g in denied.Take(30)) md.AppendLine($"- {g.Count()}x `{g.Key.Replace("`", "'")}` ({string.Join(", ", g.Select(x => x.Item1).Distinct())})");
        }
        md.AppendLine();

        // ---- problems
        var problems = new List<string>();
        var limits = new List<string>();
        foreach (var r in results.OrderBy(r => S(r, "task")).ThenBy(r => S(r, "arm")).ThenBy(r => S(r, "run")))
        {
            var where = $"{S(r, "task")} / {S(r, "arm")} / {S(r, "run")}";
            var t = r["transcript"]!;
            if (!Valid(r)) problems.Add($"{where}: INVALID, not counted: {S(r, "invalidReason")}");
            if (S(r, "outcome") is "timeout" or "max turns" or "max budget") limits.Add($"{where}: {S(r, "outcome")}");
            if (S(r, "arm") != "skill" && Flag(r, "skillAvailable")) problems.Add($"{where}: the skill was available in an arm that should not have it");
            if (S(r, "arm") == "skill" && !Flag(r, "skillAvailable") && Flag(r, "found")) problems.Add($"{where}: Claude Code did not list the skill at start");
        }
        problems.AddRange(unexpected);
        md.AppendLine("## Problems").AppendLine();
        if (problems.Count == 0) md.AppendLine("None.");
        foreach (var p in problems) md.AppendLine($"- {p}");
        md.AppendLine();
        md.AppendLine("## Runs stopped by a limit").AppendLine();
        md.AppendLine("A timeout or the turn or budget cap ends the agent's work early. These runs count as finished and are graded on what the agent left.").AppendLine();
        if (limits.Count == 0) md.AppendLine("None.");
        foreach (var l in limits) md.AppendLine($"- {l}");
        md.AppendLine();

        var cost = results.Sum(r => Num(r["transcript"]?["costUsd"]));
        var seconds = results.Sum(r => Num(r["seconds"]));
        md.AppendLine("## Totals").AppendLine();
        md.AppendLine($"{results.Count} run(s), {results.Count(Valid)} counted, {results.Count(r => Valid(r) && Pass(r))} passing. Cost reported by Claude Code: ${cost:0.00} (its own estimate). Run time added up: {seconds / 3600:0.0} h.");

        File.WriteAllText(Path.Combine(outDir, "summary.md"), md.ToString());
        File.WriteAllLines(Path.Combine(outDir, "runs.jsonl"), results.Select(r => r.ToJsonString()));
        WriteCsv(Path.Combine(outDir, "runs.csv"), results);
        return md.ToString();
    }

    const string Skill = "modern-csharp";

    static bool Valid(JsonObject r) => r["valid"]?.GetValue<bool>() != false;

    static bool Flag(JsonObject r, string field) => r["transcript"]?[field]?.GetValue<bool>() == true;

    static double Num(JsonNode? node) => Validity.Number(node) ?? 0;

    static IEnumerable<string> Strings(JsonNode? node) => (node as JsonArray ?? []).Select(x => x?.ToString() ?? "").Where(x => x.Length > 0);

    static string Ratio(List<JsonObject> rs, Func<JsonObject, bool> test) => rs.Count == 0 ? "-" : $"{rs.Count(test)}/{rs.Count}";

    // 95% Wilson score interval for x successes in n runs, in percent.
    static (double Low, double High) Wilson(int x, int n)
    {
        const double z = 1.96;
        var p = (double)x / n;
        var denominator = 1 + z * z / n;
        var center = (p + z * z / (2 * n)) / denominator;
        var half = z * Math.Sqrt(p * (1 - p) / n + z * z / (4.0 * n * n)) / denominator;
        return (Math.Max(0, center - half) * 100, Math.Min(1, center + half) * 100);
    }

    public static string DescribeGrade(JsonObject grade, string indent)
    {
        var lines = new List<string>();
        foreach (var name in Grade.CheckNames)
        {
            var c = grade["checks"]![name]!;
            var status = S(c, "status") == "fail" ? "FAIL" : S(c, "status");
            var messages = c["messages"]!.AsArray().Select(m => m!.GetValue<string>()).ToList();
            if (messages.Count == 0) lines.Add($"{indent}{name,-9} {status}");
            for (var i = 0; i < messages.Count; i++) lines.Add($"{indent}{(i == 0 ? name : ""),-9} {(i == 0 ? status : ""),-5} {messages[i]}");
        }
        return string.Join(Environment.NewLine, lines);
    }

    static void WriteCsv(string path, List<JsonObject> results)
    {
        string[] header = ["task", "kind", "target_framework", "lang_version", "arm", "run", "dry_run", "solution", "model_requested", "model_used", "claude_version", "skill_hash",
            "valid", "outcome", "invalid_reason", "pass", "failed", "build", "feature", "ceiling", "settings", "asserts", "scope", "lang_version_changed",
            "agent_builds", "agent_first_build_ok", "agent_first_build_lang_error", "agent_last_build_ok", "skill_available", "skill_loaded", "skill_tool_called", "skill_file_read", "references_read", "hosted_skill_fetched",
            "result_subtype", "exit_code", "timed_out", "turns", "cost_usd", "seconds", "input_tokens", "output_tokens", "cache_read_tokens", "cache_write_tokens", "permission_denials", "denied_calls",
            "skills", "plugins", "mcp_servers", "features_used"];
        var lines = new List<string> { string.Join(",", header) };
        foreach (var r in results.OrderBy(r => S(r, "task")).ThenBy(r => S(r, "arm")).ThenBy(r => S(r, "run")))
        {
            var g = r["grade"]!;
            var t = r["transcript"]!;
            string Status(string n) => S(g["checks"]![n], "status");
            var row = new[]
            {
                S(r, "task"), S(r, "kind"), S(r, "targetFramework"), S(r, "langVersion"), S(r, "arm"), S(r, "run"), S(r, "dryRun"), S(r, "solution"), S(r, "modelRequested"), S(t, "model"), S(r, "claudeVersion"), S(r, "skillHash"),
                S(r, "valid"), S(r, "outcome"), S(r, "invalidReason"),
                S(g, "pass"), string.Join(" ", g["failed"]!.AsArray().Select(f => f!.GetValue<string>())), Status("build"), Status("feature"), Status("ceiling"), Status("settings"), Status("asserts"), Status("scope"), S(g, "langVersionChanged"),
                ((t["builds"] as JsonArray)?.Count ?? 0).ToString(CultureInfo.InvariantCulture), S(t, "firstBuildOk"), S(t, "firstBuildLangError"), S(t, "lastBuildOk"), S(t, "skillAvailable"), S(t, "skillLoaded"), S(t, "skillToolCalled"), S(t, "skillFileRead"),
                string.Join(" ", Strings(t["referencesRead"])), S(t, "hostedSkillFetched"),
                S(t, "resultSubtype"), S(r, "exitCode"), S(r, "timedOut"), S(t, "turns"), S(t, "costUsd"), S(r, "seconds"), S(t, "inputTokens"), S(t, "outputTokens"), S(t, "cacheReadTokens"), S(t, "cacheWriteTokens"), S(t, "permissionDenials"),
                string.Join("; ", Strings(t["deniedCalls"])), string.Join(" ", Strings(t["skills"])), string.Join(" ", Strings(t["plugins"])), string.Join(" ", Strings(t["mcpServers"])),
                string.Join("; ", Strings(g["featuresUsed"])),
            };
            lines.Add(string.Join(",", row.Select(Csv)));
        }
        File.WriteAllLines(path, lines);
    }

    static string Csv(string value) => value.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;

    static List<JsonObject> Of(List<JsonObject> results, string task, string arm) =>
        results.Where(r => S(r, "task") == task && S(r, "arm") == arm).ToList();

    static bool Pass(JsonObject r) => r["grade"]?["pass"]?.GetValue<bool>() == true;

    static string Avg(List<JsonObject> rs, string field, string format, bool top = false)
    {
        var values = rs.Select(r => Validity.Number(top ? r[field] : r["transcript"]?[field])).Where(d => d is not null).ToList();
        return values.Count == 0 ? "-" : values.Average()!.Value.ToString(format, CultureInfo.InvariantCulture);
    }

    static string AvgCost(List<JsonObject> rs)
    {
        var values = rs.Select(r => Validity.Number(r["transcript"]?["costUsd"])).Where(d => d is not null).ToList();
        return values.Count == 0 ? "-" : "$" + values.Average()!.Value.ToString("0.00", CultureInfo.InvariantCulture);
    }

    static string S(JsonNode? node, string name) => node?[name] switch
    {
        null => "",
        JsonValue v when v.TryGetValue<string>(out var s) => s,
        JsonValue v when v.TryGetValue<bool>(out var b) => b ? "true" : "false",
        JsonValue v when v.TryGetValue<double>(out var d) => d.ToString(CultureInfo.InvariantCulture),
        var other => other.ToJsonString(),
    };
}
