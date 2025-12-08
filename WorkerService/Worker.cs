using System.Diagnostics;
using Core.Entities;
using Infrastructure.Extractors;
using Infrastructure.Loaders;
using Infrastructure.Transformers;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace WorkerService;

public class ETLWorkerService : BackgroundService
{
    private readonly ILogger<ETLWorkerService> _logger;
    private readonly IConfiguration _config;

    public ETLWorkerService(ILogger<ETLWorkerService> logger, IConfiguration config)
    {
        _logger = logger;
        _config = config;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            var stopwatch = Stopwatch.StartNew();
            _logger.LogInformation("[ETL] Iniciando proceso ETL...");

            //  Conexiones
            string connSales = _config.GetConnectionString("SalesDB")!;
            string connDW = _config.GetConnectionString("SalesDW")!;

            string csvCustomers = _config["CsvPaths:Customers"]!;
            string csvProducts = _config["CsvPaths:Products"]!;
            string csvOrders = _config["CsvPaths:Orders"]!;
            string csvOrderDetails = _config["CsvPaths:OrderDetails"]!;

            var loader = new DataLoader(connSales);
            var dwLoader = new DWLoader(connDW);

            var httpClient = new HttpClient();

            //  Extración CSV
            _logger.LogInformation("[ETL] Extrayendo datos desde archivos CSV...");

            var csvTimer = Stopwatch.StartNew();

            var customerExtractor = new CsvExtractor<Customer>(csvCustomers);
            var productExtractor = new CsvExtractor<Product>(csvProducts);
            var orderExtractor = new CsvExtractor<Order>(csvOrders);
            var orderDetailExtractor = new CsvExtractor<OrderDetail>(csvOrderDetails);

            var customers = (await customerExtractor.ExtractAsync(stoppingToken)).ToList();
            _logger.LogInformation("[ETL] Carga de customers completada. {count} registros.", customers.Count);

            var products = (await productExtractor.ExtractAsync(stoppingToken)).ToList();
            _logger.LogInformation("[ETL] Carga de products completada. {count} registros.", products.Count);

            var orders = (await orderExtractor.ExtractAsync(stoppingToken)).ToList();
            _logger.LogInformation("[ETL] Carga de orders completada. {count} registros.", orders.Count);

            var details = (await orderDetailExtractor.ExtractAsync(stoppingToken)).ToList();
            _logger.LogInformation("[ETL] Carga de order_details completada. {count} registros.", details.Count);

            csvTimer.Stop();
            _logger.LogInformation("[ETL] CSV extraído: {cust} clientes, {prod} productos, {ord} órdenes, {det} detalles en {time} ms.",
                customers.Count, products.Count, orders.Count, details.Count, csvTimer.ElapsedMilliseconds);

            //  API
            _logger.LogInformation("[ETL] Extrayendo datos desde APIs externas...");

            var apiTimer = Stopwatch.StartNew();
            var productsApiExtractor = new Infrastructure.Extractors.ProductsApiExtractor(httpClient);

            var apiProducts = (await productsApiExtractor.ExtractAsync(stoppingToken)).ToList();
            apiTimer.Stop();

            products.AddRange(apiProducts);

            _logger.LogInformation("[ETL] API extraída: {prod} productos API en {time} ms.",
                apiProducts.Count, apiTimer.ElapsedMilliseconds);

            //  Limpieza
            _logger.LogInformation("[ETL] Limpieza y normalización de datos...");

            var cleanTimer = Stopwatch.StartNew();

            customers = DataCleaner.CleanCustomers(customers).ToList();
            products = DataCleaner.CleanProducts(products).ToList();
            orders = DataCleaner.CleanOrders(orders).ToList();
            details = DataCleaner.CleanOrderDetails(details).ToList();

            cleanTimer.Stop();
            _logger.LogInformation("[ETL] Datos limpios en {time} ms.", cleanTimer.ElapsedMilliseconds);

            //  Carga a SalesDB
            _logger.LogInformation("[ETL] Cargando datos en la base de datos transaccional (SalesDB)...");

            var loadTimer = Stopwatch.StartNew();

            await loader.LoadAsync(customers, "customers", stoppingToken);
            await loader.LoadAsync(products, "products", stoppingToken);
            await loader.LoadAsync(orders, "orders", stoppingToken);
            await loader.LoadAsync(details, "order_details", stoppingToken);

            loadTimer.Stop();
            _logger.LogInformation("[ETL] Carga SalesDB completada en {time} ms.", loadTimer.ElapsedMilliseconds);

            //  NUEVA SECCIÓN: Carga al Data Warehouse
            _logger.LogInformation("[DW] Iniciando carga al Data Warehouse (DW)...");

            var dwCleanTimer = Stopwatch.StartNew();

            var dwCustomers = DWDataCleaner.CleanCustomers(customers).ToList();
            var dwProducts = DWDataCleaner.CleanProducts(products).ToList();
            var dwOrders = DWDataCleaner.CleanOrders(orders).ToList();
            var dwDetails = DWDataCleaner.CleanOrderDetails(details).ToList();

            dwCleanTimer.Stop();
            _logger.LogInformation("[DW] Datos limpios para DW en {time} ms.", dwCleanTimer.ElapsedMilliseconds);

            var dwLoadTimer = Stopwatch.StartNew();

            await dwLoader.LoadDW(dwCustomers, dwProducts, dwOrders, dwDetails);

            dwLoadTimer.Stop();
            _logger.LogInformation("[DW] Carga en Data Warehouse completada en {time} ms.", dwLoadTimer.ElapsedMilliseconds);

            stopwatch.Stop();
            _logger.LogInformation("[ETL] Proceso ETL completado correctamente en {time} segundos.",
                stopwatch.Elapsed.TotalSeconds);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[ETL] Error en el proceso ETL.");
        }
    }
}
