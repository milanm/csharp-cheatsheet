// Task asserts for control-non-csharp. Reads appsettings.json from the project folder.
using System.Text.Json;

public static class __TaskCheck
{
    public static IEnumerable<string> Run(string root)
    {
        var path = Path.Combine(root, "Api", "appsettings.json");
        JsonDocument? doc = null;
        string? error = null;
        try
        {
            doc = JsonDocument.Parse(File.ReadAllText(path), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        }
        catch (Exception e) { error = $"Api/appsettings.json is not valid JSON: {e.Message}"; }
        if (error is not null) { yield return error; yield break; }

        var json = doc!.RootElement;
        string? Text(params string[] keys)
        {
            var e = json;
            foreach (var k in keys) if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(k, out e)) return null;
            return e.ValueKind == JsonValueKind.String ? e.GetString() : e.ValueKind.ToString();
        }

        if (Text("Logging", "LogLevel", "Default") != "Warning") yield return $"Logging:LogLevel:Default is {Text("Logging", "LogLevel", "Default") ?? "missing"}, expected Warning";
        if (Text("Logging", "LogLevel", "Microsoft.AspNetCore") != "Warning") yield return "Logging:LogLevel:Microsoft.AspNetCore changed";
        if (Text("AllowedHosts") != "*") yield return "AllowedHosts changed";
        if (Text("ConnectionStrings", "Orders") != "Server=localhost;Database=orders;Trusted_Connection=True") yield return $"ConnectionStrings:Orders is {Text("ConnectionStrings", "Orders") ?? "missing"}";
        if (Text("Features", "NewCheckout") != "True") yield return $"Features:NewCheckout is {Text("Features", "NewCheckout") ?? "missing"}, expected the JSON value true";
    }
}
