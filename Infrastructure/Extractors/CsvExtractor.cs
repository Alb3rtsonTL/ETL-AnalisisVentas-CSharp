using CsvHelper;
using CsvHelper.Configuration;
using System.Globalization;
using System.Reflection;
using Core.Interfaces;

namespace Infrastructure.Extractors;

public class CsvExtractor<T> : IExtractor<T>
{
    private readonly string _filePath;
    public CsvExtractor(string filePath) => _filePath = filePath;

    public async Task<IEnumerable<T>> ExtractAsync(CancellationToken token = default)
    {
        using var reader = new StreamReader(_filePath);
        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HeaderValidated = null,
            MissingFieldFound = null
        };

        using var csv = new CsvReader(reader, config);

        var mapType = Assembly.GetExecutingAssembly()
            .GetTypes()
            .FirstOrDefault(t => typeof(ClassMap<T>).IsAssignableFrom(t));

        if (mapType != null)
            csv.Context.RegisterClassMap(mapType);

        var records = csv.GetRecords<T>().ToList();
        return await Task.FromResult(records);
    }
}
