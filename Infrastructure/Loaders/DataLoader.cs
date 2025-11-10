using Dapper;
using Microsoft.Data.SqlClient;
using System.Data;

namespace Infrastructure.Loaders;

public class DataLoader
{
    private readonly string _connectionString;

    public DataLoader(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task LoadAsync<T>(IEnumerable<T> items, string tableName, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        foreach (var item in items)
        {
            try
            {
                // Construir columnas y parámetros dinámicamente
                var props = typeof(T).GetProperties();
                var columns = string.Join(",", props.Select(p => p.Name));
                var parameters = string.Join(",", props.Select(p => "@" + p.Name));

                string insertSql = $@"
                    IF NOT EXISTS (SELECT 1 FROM {tableName} WHERE {GetPrimaryKeyCondition(tableName, item)})
                    INSERT INTO {tableName} ({columns}) VALUES ({parameters});
                ";

                await connection.ExecuteAsync(insertSql, item);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[WARN] Error insertando en {tableName}: {ex.Message}");
            }
        }
    }

    private string GetPrimaryKeyCondition(string tableName, object item)
    {
        return tableName switch
        {
            "customers" => $"CustomerID = @{nameof(Core.Entities.Customer.CustomerID)}",
            "products" => $"ProductID = @{nameof(Core.Entities.Product.ProductID)}",
            "orders" => $"OrderID = @{nameof(Core.Entities.Order.OrderID)}",
            "order_details" => $"OrderID = @{nameof(Core.Entities.OrderDetail.OrderID)} AND ProductID = @{nameof(Core.Entities.OrderDetail.ProductID)}",
            _ => throw new ArgumentException($"Tabla no soportada: {tableName}")
        };
    }
}
