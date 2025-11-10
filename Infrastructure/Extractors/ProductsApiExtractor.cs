using System.Net.Http;
using System.Text.Json;
using Core.Entities;
using Core.Interfaces;

namespace Infrastructure.Extractors;

public class ProductsApiExtractor : IExtractor<Product>
{
    private readonly HttpClient _http;

    public ProductsApiExtractor(HttpClient http)
    {
        _http = http;
    }

    public async Task<IEnumerable<Product>> ExtractAsync(CancellationToken cancellationToken = default)
    {
        var response = await _http.GetAsync("https://fakestoreapi.com/products", cancellationToken);
        response.EnsureSuccessStatusCode();

        using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var jsonProducts = await JsonSerializer.DeserializeAsync<List<JsonProduct>>(stream, cancellationToken: cancellationToken);

        return jsonProducts?.Select(p => new Product
        {
            ProductID = p.id,
            ProductName = p.title,
            Category = p.category,
            Price = (decimal)p.price,
            Stock = new Random().Next(1, 200) // Simular stock
        }) ?? Enumerable.Empty<Product>();
    }

    private class JsonProduct
    {
        public int id { get; set; }
        public string title { get; set; } = "";
        public double price { get; set; }
        public string category { get; set; } = "";
    }
}