// Reads the stream-json transcript of a `claude -p --output-format stream-json --verbose` run:
// the model and skills from the system/init event, every tool call with its result, and the
// totals from the final result event. Also writes the stand-in transcript for --dry-run.

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

// Id is the tool_use id, so a call that Claude Code refused can be taken out again.
sealed record BuildAttempt(string Command, bool? Ok, bool LangError, string? Id = null);

sealed class TranscriptInfo
{
    public bool Found { get; set; }
    public bool Synthetic { get; set; }
    public string? Model { get; set; }
    public string? ClaudeVersion { get; set; }
    public string? PermissionMode { get; set; }
    public List<string> Skills { get; } = [];
    public List<string> Plugins { get; } = [];
    public List<string> McpServers { get; } = [];
    public bool HostedSkillFetched { get; set; }
    public bool SkillAvailable { get; set; }
    public bool SkillToolCalled { get; set; }
    public bool SkillFileRead { get; set; }
    public SortedSet<string> ReferencesRead { get; } = new(StringComparer.Ordinal);
    public List<BuildAttempt> Builds { get; } = [];
    public Dictionary<string, int> ToolCalls { get; } = new(StringComparer.Ordinal);
    public string? ResultSubtype { get; set; }
    public bool? IsError { get; set; }
    public int? Turns { get; set; }
    public double? CostUsd { get; set; }
    public double? DurationSeconds { get; set; }
    public long? InputTokens { get; set; }
    public long? OutputTokens { get; set; }
    public long? CacheReadTokens { get; set; }
    public long? CacheWriteTokens { get; set; }
    public int PermissionDenials { get; set; }
    // Assistant messages in the transcript; 0 means the agent never answered.
    public int AssistantMessages { get; set; }
    public List<string> DeniedCalls { get; } = [];
    public bool HasResult { get; set; }
    public string? ResultText { get; set; }
    public string? FinalText { get; set; }

    public bool SkillLoaded => SkillToolCalled || SkillFileRead;
    public bool? FirstBuildOk => Builds.Count == 0 ? null : Builds[0].Ok;
    public bool? LastBuildOk => Builds.Count == 0 ? null : Builds[^1].Ok;
    public bool? FirstBuildLangError => Builds.Count == 0 ? null : Builds[0].LangError;

    static readonly Regex DotnetBuild = new(@"\bdotnet(\.exe)?\s+(build|run|test|publish|pack|msbuild)\b", RegexOptions.IgnoreCase);
    static readonly Regex CompileError = new(@"\berror (CS|MSB|NETSDK|NU)\d{4}\b|Build FAILED|\b[1-9]\d* Error\(s\)", RegexOptions.IgnoreCase);
    static readonly Regex LangVersionError = new(@"not available in C#|Please use language version", RegexOptions.IgnoreCase);
    // The text of a tool result when Claude Code refused the call (no rule allowed it).
    // The texts below are the ones Claude Code 2.1.345 wrote for the 55 refused calls of the 2026-12-15 run.
    static readonly Regex DeniedText = new(@"requested permissions to use|haven't granted it|permission to use .* (was|has been) denied|expansion obfuscation|can't be checked before it runs|requires? (manual )?approval|Parser skipped input", RegexOptions.IgnoreCase);
    public const string HostedSkill = "csharpcheatsheet.dev/agents/modern-csharp";

    public static TranscriptInfo Read(string path, string skillName)
    {
        var info = new TranscriptInfo();
        if (!File.Exists(path)) return info;
        info.Found = true;
        var pending = new Dictionary<string, string>(StringComparer.Ordinal);
        // A Skill call or a fetch of the hosted skill counts only when its result is not an error
        // ("Unknown skill" where the skill is not installed, or a refused WebFetch).
        var pendingSkill = new HashSet<string>(StringComparer.Ordinal);
        var pendingFetch = new HashSet<string>(StringComparer.Ordinal);

        foreach (var line in File.ReadLines(path))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            JsonNode? e;
            try { e = JsonNode.Parse(line); } catch (JsonException) { continue; }
            if (e is not JsonObject) continue;
            var type = Str(e["type"]);

            if (type == "system" && Str(e["subtype"]) == "init")
            {
                info.Model = Str(e["model"]);
                info.ClaudeVersion = Str(e["claude_code_version"]);
                info.PermissionMode = Str(e["permissionMode"]);
                info.Synthetic = e["dry_run"]?.GetValue<bool>() ?? false;
                info.Skills.Clear();
                foreach (var s in e["skills"] as JsonArray ?? []) if (Str(s) is { } name) info.Skills.Add(name);
                info.Plugins.Clear();
                foreach (var p in e["plugins"] as JsonArray ?? []) if ((Str(p?["name"]) ?? Str(p)) is { } name) info.Plugins.Add(name);
                info.McpServers.Clear();
                foreach (var m in e["mcp_servers"] as JsonArray ?? []) if ((Str(m?["name"]) ?? Str(m)) is { } name) info.McpServers.Add(name);
                info.SkillAvailable = info.Skills.Any(s => s.Contains(skillName, StringComparison.OrdinalIgnoreCase));
            }
            else if (type == "assistant" && e["message"]?["content"] is JsonArray blocks)
            {
                info.AssistantMessages++;
                foreach (var block in blocks)
                {
                    if (Str(block?["type"]) == "text" && Str(block?["text"]) is { Length: > 0 } text) info.FinalText = text;
                    if (Str(block?["type"]) != "tool_use") continue;
                    var name = Str(block!["name"]) ?? "?";
                    var input = block["input"];
                    info.ToolCalls[name] = info.ToolCalls.GetValueOrDefault(name) + 1;

                    if (name == "Skill" && Strings(input).Any(v => v.Contains(skillName, StringComparison.OrdinalIgnoreCase)) && Str(block["id"]) is { } skillId)
                        pendingSkill.Add(skillId);
                    var file = (Str(input?["file_path"]) ?? Str(input?["path"]) ?? "").Replace('\\', '/');
                    var command = Str(input?["command"]) ?? "";
                    if (name == "WebFetch" && (Str(input?["url"]) ?? "").Contains(HostedSkill, StringComparison.OrdinalIgnoreCase) && Str(block["id"]) is { } fetchId)
                        pendingFetch.Add(fetchId);
                    foreach (var target in new[] { file, command.Replace('\\', '/') })
                    {
                        if (!target.Contains(skillName, StringComparison.OrdinalIgnoreCase)) continue;
                        if (target.Contains("SKILL.md", StringComparison.OrdinalIgnoreCase)) info.SkillFileRead = true;
                        var refs = Regex.Matches(target, @"references/([\w.\-]+)");
                        foreach (Match m in refs) info.ReferencesRead.Add(m.Groups[1].Value);
                    }
                    if (name is "Bash" or "PowerShell" && DotnetBuild.IsMatch(command) && Str(block["id"]) is { } id)
                    {
                        pending[id] = command;
                        info.Builds.Add(new BuildAttempt(command, null, false, id));
                    }
                }
            }
            else if (type == "user" && e["message"]?["content"] is JsonArray results)
            {
                foreach (var block in results)
                {
                    if (Str(block?["type"]) != "tool_result" || Str(block!["tool_use_id"]) is not { } id) continue;
                    var failed = block["is_error"]?.GetValue<bool>() ?? false;
                    if (pendingSkill.Remove(id) && !failed) info.SkillToolCalled = true;
                    if (pendingFetch.Remove(id) && !failed) info.HostedSkillFetched = true;
                    if (!pending.Remove(id, out var command)) continue;
                    var text = block["content"] is JsonArray parts
                        ? string.Join("\n", parts.Select(p => Str(p?["text"]) ?? ""))
                        : Str(block["content"]) ?? "";
                    var isError = block["is_error"]?.GetValue<bool>() ?? false;
                    // A refused call never ran, so it is not a build. Bash commands that write a
                    // file and then build in one line are refused often.
                    if (isError && DeniedText.IsMatch(text)) { info.Builds.RemoveAll(b => b.Id == id); continue; }
                    bool? ok = CompileError.IsMatch(text) ? false
                        : text.Contains("Build succeeded", StringComparison.OrdinalIgnoreCase) ? true
                        : isError ? false
                        : true;
                    var index = info.Builds.FindLastIndex(b => b.Command == command && b.Ok is null);
                    if (index >= 0) info.Builds[index] = new BuildAttempt(command, ok, LangVersionError.IsMatch(text), id);
                }
            }
            else if (type == "result")
            {
                info.HasResult = true;
                info.ResultSubtype = Str(e["subtype"]);
                info.IsError = e["is_error"]?.GetValue<bool>();
                info.Turns = Num(e["num_turns"]) is { } t ? (int)t : null;
                info.CostUsd = Num(e["total_cost_usd"]);
                info.DurationSeconds = Num(e["duration_ms"]) / 1000.0;
                info.InputTokens = (long?)Num(e["usage"]?["input_tokens"]);
                info.OutputTokens = (long?)Num(e["usage"]?["output_tokens"]);
                info.CacheReadTokens = (long?)Num(e["usage"]?["cache_read_input_tokens"]);
                info.CacheWriteTokens = (long?)Num(e["usage"]?["cache_creation_input_tokens"]);
                info.PermissionDenials = (e["permission_denials"] as JsonArray)?.Count ?? 0;
                info.DeniedCalls.Clear();
                foreach (var d in e["permission_denials"] as JsonArray ?? [])
                {
                    if (Str(d?["tool_use_id"]) is { } deniedId) info.Builds.RemoveAll(b => b.Id == deniedId);
                    var input = d?["tool_input"];
                    var what = Str(input?["command"]) ?? Str(input?["file_path"]) ?? Str(input?["url"]) ?? Str(input?["skill"]) ?? "";
                    info.DeniedCalls.Add($"{Str(d?["tool_name"]) ?? "?"}: {(what.Length > 160 ? what[..160] + " ..." : what)}".TrimEnd(' ', ':'));
                }
                info.ResultText = Str(e["result"]);
                if (info.ResultText is { Length: > 0 } result) info.FinalText = result;
            }
        }
        return info;
    }

    public JsonObject ToJson() => new()
    {
        ["found"] = Found,
        ["synthetic"] = Synthetic,
        ["model"] = Model,
        ["claudeVersion"] = ClaudeVersion,
        ["permissionMode"] = PermissionMode,
        ["skills"] = new JsonArray(Skills.Select(x => (JsonNode)x).ToArray()),
        ["plugins"] = new JsonArray(Plugins.Select(x => (JsonNode)x).ToArray()),
        ["mcpServers"] = new JsonArray(McpServers.Select(x => (JsonNode)x).ToArray()),
        ["skillAvailable"] = SkillAvailable,
        ["skillToolCalled"] = SkillToolCalled,
        ["skillFileRead"] = SkillFileRead,
        ["skillLoaded"] = SkillLoaded,
        ["referencesRead"] = new JsonArray(ReferencesRead.Select(r => (JsonNode)r).ToArray()),
        ["hostedSkillFetched"] = HostedSkillFetched,
        ["builds"] = new JsonArray(Builds.Select(b => (JsonNode)new JsonObject { ["command"] = b.Command, ["ok"] = b.Ok, ["langError"] = b.LangError }).ToArray()),
        ["firstBuildOk"] = FirstBuildOk,
        ["firstBuildLangError"] = FirstBuildLangError,
        ["lastBuildOk"] = LastBuildOk,
        ["toolCalls"] = new JsonObject(ToolCalls.OrderBy(kv => kv.Key).Select(kv => KeyValuePair.Create(kv.Key, (JsonNode?)kv.Value))),
        ["hasResult"] = HasResult,
        ["resultSubtype"] = ResultSubtype,
        ["isError"] = IsError,
        ["turns"] = Turns,
        ["costUsd"] = CostUsd,
        ["durationSeconds"] = DurationSeconds,
        ["inputTokens"] = InputTokens,
        ["outputTokens"] = OutputTokens,
        ["cacheReadTokens"] = CacheReadTokens,
        ["cacheWriteTokens"] = CacheWriteTokens,
        ["permissionDenials"] = PermissionDenials,
        ["assistantMessages"] = AssistantMessages,
        ["deniedCalls"] = new JsonArray(DeniedCalls.Select(x => (JsonNode)x).ToArray()),
        ["resultText"] = ResultText is { Length: > 400 } rt ? rt[..400] + " ..." : ResultText,
        ["finalText"] = FinalText is { Length: > 1500 } t ? t[..1500] + " ..." : FinalText,
    };

    // A stand-in transcript for --dry-run, in the same shape as a real one, so the parser is
    // tested too. It is marked "dry_run": true and its build result is the grader's real build.
    public static void WriteSynthetic(string path, string arm, string model, string workDir, string skillName, BuildResult build)
    {
        var lines = new List<JsonObject>
        {
            new()
            {
                ["type"] = "system", ["subtype"] = "init", ["dry_run"] = true,
                ["model"] = $"{model} (dry run, no model was called)", ["claude_code_version"] = "dry-run",
                ["permissionMode"] = "acceptEdits", ["cwd"] = workDir,
                ["skills"] = arm == "skill" ? new JsonArray(skillName) : new JsonArray(),
                ["plugins"] = new JsonArray(), ["mcp_servers"] = new JsonArray(),
            },
        };
        var n = 0;
        void Tool(string name, JsonObject input, string result, bool isError)
        {
            var id = $"dry_{++n}";
            lines.Add(new JsonObject { ["type"] = "assistant", ["message"] = new JsonObject { ["content"] = new JsonArray(new JsonObject { ["type"] = "tool_use", ["id"] = id, ["name"] = name, ["input"] = input }) } });
            lines.Add(new JsonObject { ["type"] = "user", ["message"] = new JsonObject { ["content"] = new JsonArray(new JsonObject { ["type"] = "tool_result", ["tool_use_id"] = id, ["content"] = result, ["is_error"] = isError }) } });
        }
        if (arm == "skill") Tool("Skill", new JsonObject { ["skill"] = skillName }, $"Launching skill: {skillName}", false);
        if (arm == "forced") Tool("Read", new JsonObject { ["file_path"] = $"/skill-copy/{skillName}/references/csharp-15.md" }, "(dry run)", false);
        if (arm == "snippet") Tool("WebFetch", new JsonObject { ["url"] = $"https://{HostedSkill}.md", ["prompt"] = "C# 15 features" }, "(dry run)", false);
        var buildText = build.Ok ? "Build succeeded." : string.Join("\n", build.Errors.DefaultIfEmpty("Build FAILED."));
        Tool("Bash", new JsonObject { ["command"] = "dotnet build" }, buildText, !build.Ok);
        lines.Add(new JsonObject
        {
            ["type"] = "result", ["subtype"] = "success", ["is_error"] = false, ["num_turns"] = n + 1,
            ["total_cost_usd"] = 0, ["duration_ms"] = 0, ["result"] = "(dry run: the reference or wrong solution was copied in, no model was called)",
            ["usage"] = new JsonObject { ["input_tokens"] = 0, ["output_tokens"] = 0 }, ["permission_denials"] = new JsonArray(),
        });
        File.WriteAllLines(path, lines.Select(l => l.ToJsonString()));
    }

    static string? Str(JsonNode? node) => node is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

    static double? Num(JsonNode? node) => node is JsonValue v && v.TryGetValue<double>(out var d) ? d : null;

    static IEnumerable<string> Strings(JsonNode? node) => node switch
    {
        JsonObject o => o.SelectMany(kv => Strings(kv.Value)),
        JsonArray a => a.SelectMany(Strings),
        JsonValue v when v.TryGetValue<string>(out var s) => [s],
        _ => [],
    };
}
