using Core.Entities;
using Dapper;
using Microsoft.Data.SqlClient;

namespace Infrastructure.Loaders
{
    public class DWLoader
    {
        private readonly string _conn;

        public DWLoader(string connectionString)
        {
            _conn = connectionString;
        }

        private async Task<int> InsertDimFecha(DateTime date)
        {
            int fechaKey = date.Year * 10000 + date.Month * 100 + date.Day;

            using var conn = new SqlConnection(_conn);

            await conn.ExecuteAsync(
                @"IF NOT EXISTS (SELECT 1 FROM Dimensiones.DimFecha WHERE FechaKey = @key)
              INSERT INTO Dimensiones.DimFecha (FechaKey, Fecha, Anio, Mes, Dia, Trimestre)
              VALUES (@key, @date, YEAR(@date), MONTH(@date), DAY(@date), DATEPART(QUARTER,@date));",
                new { key = fechaKey, date });

            return fechaKey;
        }

        public async Task LoadDW(
            IEnumerable<Customer> customers,
            IEnumerable<Product> products,
            IEnumerable<Order> orders,
            IEnumerable<OrderDetail> details)
        {
            using var conn = new SqlConnection(_conn);

            // Cargar dimensiones
            foreach (var c in customers)
            {
                await conn.ExecuteAsync(@"
                INSERT INTO Dimensiones.DimCliente 
                (CustomerID, FirstName, LastName, Email, Phone, City, Country)
                VALUES (@CustomerID, @FirstName, @LastName, @Email, @Phone, @City, @Country)",
                    c);
            }

            foreach (var p in products)
            {
                await conn.ExecuteAsync(@"
                INSERT INTO Dimensiones.DimProducto 
                (ProductID, ProductName, Category, Price, Stock)
                VALUES (@ProductID, @ProductName, @Category, @Price, @Stock)",
                    p);
            }

            // Cargar hechos
            foreach (var detail in details)
            {
                var order = orders.First(o => o.OrderID == detail.OrderID);
                var fechaKey = await InsertDimFecha(order.OrderDate);

                int clienteKey = await conn.QuerySingleAsync<int>(
                    "SELECT ClienteKey FROM Dimensiones.DimCliente WHERE CustomerID = @id",
                    new { id = order.CustomerID });

                int productoKey = await conn.QuerySingleAsync<int>(
                    "SELECT ProductoKey FROM Dimensiones.DimProducto WHERE ProductID = @id",
                    new { id = detail.ProductID });

                await conn.ExecuteAsync(@"
                INSERT INTO Facts.FactVentas
                (ClienteKey, ProductoKey, FechaKey, OrderID, Quantity, TotalPrice)
                VALUES (@clienteKey, @productoKey, @fechaKey, @OrderID, @Quantity, @TotalPrice)",
                    new
                    {
                        clienteKey,
                        productoKey,
                        fechaKey,
                        detail.OrderID,
                        detail.Quantity,
                        detail.TotalPrice
                    });
            }
        }
    }
}