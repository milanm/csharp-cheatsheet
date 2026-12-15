namespace Api;

public class ApiSettings(string baseUrl, int timeoutSeconds)
{
    public string BaseUrl
    {
        get;
        set => field = value.TrimEnd('/');
    } = baseUrl.TrimEnd('/');

    public int TimeoutSeconds { get; } = timeoutSeconds;

    public List<string> Headers() => ["Accept: application/json"];
}
