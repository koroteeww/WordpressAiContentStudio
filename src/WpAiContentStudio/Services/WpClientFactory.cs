using System.Net.Http.Headers;

namespace WpAiContentStudio.Services;

public interface IWpClientFactory
{
    HttpClient Create(string baseUrl, string username, string appPassword);
    HttpClient CreateJwt(string baseUrl, string jwtToken);
}

public class WpClientFactory : IWpClientFactory
{
    private readonly IHttpClientFactory _httpClientFactory;

    public WpClientFactory(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public HttpClient Create(string baseUrl, string username, string appPassword)
    {
        var client = _httpClientFactory.CreateClient();
        client.BaseAddress = new Uri(baseUrl);
        var authToken = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($"{username}:{appPassword}"));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", authToken);
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return client;
    }

    public HttpClient CreateJwt(string baseUrl, string jwtToken)
    {
        var client = _httpClientFactory.CreateClient();
        client.BaseAddress = new Uri(baseUrl);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jwtToken);
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return client;
    }
}
