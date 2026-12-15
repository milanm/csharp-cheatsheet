namespace Api;

public class ApiSettings
{
    private string _baseUrl = "";

    public ApiSettings(string baseUrl, int timeoutSeconds)
    {
        BaseUrl = baseUrl;
        TimeoutSeconds = timeoutSeconds;
    }

    public string BaseUrl
    {
        get => _baseUrl;
        set => _baseUrl = value.TrimEnd('/');
    }

    public int TimeoutSeconds { get; }

    public List<string> Headers()
    {
        var headers = new List<string>();
        headers.Add("Accept: application/json");
        return headers;
    }
}
