using Core.Entities;

namespace Infrastructure.Transformers
{
    public static class DWDataCleaner
    {
        public static IEnumerable<Customer> CleanCustomers(IEnumerable<Customer> customers)
        {
            return customers
                .GroupBy(c => c.CustomerID)
                .Select(g => g.First());
        }

        public static IEnumerable<Product> CleanProducts(IEnumerable<Product> products)
        {
            return products
                .GroupBy(p => p.ProductID)
                .Select(g => g.First());
        }

        public static IEnumerable<Order> CleanOrders(IEnumerable<Order> orders)
        {
            return orders
                .GroupBy(o => o.OrderID)
                .Select(g => g.First());
        }

        public static IEnumerable<OrderDetail> CleanOrderDetails(IEnumerable<OrderDetail> details)
        {
            return details
                .GroupBy(d => new { d.OrderID, d.ProductID })
                .Select(g => new OrderDetail
                {
                    OrderID = g.Key.OrderID,
                    ProductID = g.Key.ProductID,
                    Quantity = g.Sum(x => x.Quantity),
                    TotalPrice = g.Sum(x => x.TotalPrice)
                });
        }
    }
}