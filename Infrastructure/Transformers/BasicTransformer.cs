using Core.Entities;
using Core.Interfaces;
using System.Collections.Generic;
using System.Linq;

namespace Infrastructure.Transformers
{
    public class BasicTransformer<T> : ITransformer<T>
    {
        public IEnumerable<T> Transform(IEnumerable<T> items)
        {
            if (typeof(T) == typeof(OrderDetail))
            {
                var orderDetails = items.Cast<OrderDetail>()
                    .GroupBy(x => new { x.OrderID, x.ProductID })
                    .Select(g => g.First())
                    .Cast<T>();
                return orderDetails;
            }

            return items.Distinct();
        }
    }
}