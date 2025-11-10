using System.Net.Http;
using System.Text.Json;
using Core.Interfaces;

namespace SalesAnalysisETL.Infrastructure.Extractors;

public class ApiExtractor<T> : IExtractor<T>
{
    private readonly HttpClient _http;
    private readonly string _endpoint;

    public ApiExtractor(HttpClient http, string endpoint)
    {
        _http = http;
        _endpoint = endpoint;
    }

    public async Task<IEnumerable<T>> ExtractAsync(CancellationToken cancellationToken = default)
    {
        var response = await _http.GetAsync(_endpoint, cancellationToken);
        response.EnsureSuccessStatusCode();
        var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var items = await JsonSerializer.DeserializeAsync<IEnumerable<T>>(stream, cancellationToken: cancellationToken);
        return items ?? Enumerable.Empty<T>();
    }
}
