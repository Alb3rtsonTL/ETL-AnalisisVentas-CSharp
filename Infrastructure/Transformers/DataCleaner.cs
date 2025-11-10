using Core.Entities;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Infrastructure.Transformers
{
    public static class DataCleaner
    {
        // Customers
        public static IEnumerable<Customer> CleanCustomers(IEnumerable<Customer> customers)
        {
            return customers
                .GroupBy(c => c.CustomerID)
                .Select(g => g.First())
                .Select(c =>
                {
                    // rellenar nulos y normalizar
                    c.Email = c.Email ?? string.Empty;
                    c.Phone = c.Phone ?? string.Empty;
                    c.City = c.City ?? "Unknown";
                    c.Country = c.Country ?? "Unknown";
                    return c;
                });
        }

        // Products
        public static IEnumerable<Product> CleanProducts(IEnumerable<Product> products)
        {
            return products
                .GroupBy(p => p.ProductID)
                .Select(g => g.First())
                .Select(p =>
                {
                    p.Category = string.IsNullOrWhiteSpace(p.Category) ? "Unknown" : p.Category;
                    return p;
                });
        }

        // Orders
        public static IEnumerable<Order> CleanOrders(IEnumerable<Order> orders)
        {
            return orders
                .GroupBy(o => o.OrderID)
                .Select(g => g.First())
                .Select(o =>
                {
                    o.Status = string.IsNullOrWhiteSpace(o.Status) ? "Pending" : o.Status;
                    if (o.OrderDate == default)
                        o.OrderDate = DateTime.Now;
                    return o;
                });
        }

        // Order details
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
