#!/usr/bin/env -S dotnet --
#:package Microsoft.CodeAnalysis.CSharp@5.12.0
#:property PublishAot=false
#:include lib/Tasks.cs
#:include lib/Grader.cs
#:include lib/Transcript.cs

// Grades one folder against one task, without running an agent. Use it to check a result by
// hand, or a solution you wrote yourself.
//
//   dotnet run eval/agents/grade.cs -- <folder> --task <id>
//   dotnet run eval/agents/grade.cs -- <folder> --task <id> --transcript <transcript.jsonl> --json
//
//   <folder>        the task's project after the changes: the same layout as tasks/<id>/start
//   --task <id>     the task to grade against (a folder name under eval/agents/tasks)
//   --transcript    also read a claude stream-json transcript (skill use, the agent's own builds)
//   --json          print the result as JSON instead of text
//   --in-place      grade the folder itself; by default the grader works on a copy, because
//                   it deletes bin and obj before it builds
//
// Exit code: 0 when every check passes or does not apply, 1 when a check fails, 2 on bad input.

using System.Text.Json;
using System.Text.Json.Nodes;

// The grader starts itself again with --run-asserts to run a task's asserts in their own process.
if (args.Length == 3 && args[0] == AssertHost.Flag) return AssertHost.RunChild(args[1], args[2]);

var folder = args.FirstOrDefault(a => !a.StartsWith("--") && !IsValueOf(a));
var taskId = Value("--task");
var transcriptPath = Value("--transcript");
var asJson = args.Contains("--json");
var inPlace = args.Contains("--in-place");

if (folder is null || taskId is null || args.Contains("--help") || args.Contains("-h"))
{
    Console.Error.WriteLine("Usage: dotnet run eval/agents/grade.cs -- <folder> --task <id> [--transcript <file>] [--json] [--in-place]");
    return 2;
}

var here = (string?)AppContext.GetData("EntryPointFileDirectoryPath") ?? Directory.GetCurrentDirectory();
var taskDir = Path.Combine(here, "tasks", taskId);
if (!File.Exists(Path.Combine(taskDir, "task.json")))
{
    Console.Error.WriteLine($"No task \"{taskId}\" in {Path.Combine(here, "tasks")}. Tasks: {string.Join(", ", Directory.GetDirectories(Path.Combine(here, "tasks")).Select(Path.GetFileName))}");
    return 2;
}
if (!Directory.Exists(folder)) { Console.Error.WriteLine($"Folder not found: {folder}"); return 2; }

var task = EvalTask.Load(taskDir);
var root = Path.GetFullPath(folder);
string? copy = null;
if (!inPlace)
{
    // The copy sits one level below its own folder, which holds the nuget.config.
    copy = Path.Combine(Path.GetTempPath(), "csharp-eval-grade-" + Guid.NewGuid().ToString("N")[..8]);
    Directory.CreateDirectory(copy);
    File.WriteAllText(Path.Combine(copy, "nuget.config"), NuGetConfig.Text);
    root = Path.Combine(copy, "work");
    Files.CopySources(Path.GetFullPath(folder), root);
}

try
{
    var grade = Grader.Run(task, root);
    var transcript = transcriptPath is null ? null : TranscriptInfo.Read(transcriptPath, "modern-csharp");
    if (asJson)
    {
        var json = new JsonObject { ["task"] = task.Id, ["folder"] = Path.GetFullPath(folder), ["grade"] = grade.ToJson() };
        if (transcript is not null) json["transcript"] = transcript.ToJson();
        Console.WriteLine(json.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
    }
    else
    {
        Console.WriteLine($"{task.Id}: {task.Title}");
        Console.WriteLine($"  {task.TargetFramework}, C# {task.LangVersion}, {Path.GetFullPath(folder)}");
        Console.WriteLine(grade.Describe());
        if (transcript is not null)
        {
            Console.WriteLine($"  transcript: model {transcript.Model ?? "?"}, skill available {YesNo(transcript.SkillAvailable)}, skill loaded {YesNo(transcript.SkillLoaded)}"
                + $", agent builds {transcript.Builds.Count} (first {Ok(transcript.FirstBuildOk)}, last {Ok(transcript.LastBuildOk)})"
                + $", turns {transcript.Turns?.ToString() ?? "?"}, cost {(transcript.CostUsd is { } c ? $"${c:0.00}" : "?")}");
        }
        Console.WriteLine(grade.Pass ? "PASS" : $"FAIL ({string.Join(", ", grade.Failed)})");
    }
    return grade.Pass ? 0 : 1;
}
finally
{
    if (copy is not null) Files.DeleteDir(copy);
}

string? Value(string name) => Array.IndexOf(args, name) is var i and >= 0 && i + 1 < args.Length ? args[i + 1] : null;
bool IsValueOf(string a) => Array.IndexOf(args, a) is var i and > 0 && args[i - 1] is "--task" or "--transcript";
static string YesNo(bool b) => b ? "yes" : "no";
static string Ok(bool? b) => b switch { true => "ok", false => "failed", null => "none" };
