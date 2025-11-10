using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Core.Interfaces
{
    public interface IExtractor<T>
    {
        Task<IEnumerable<T>> ExtractAsync(CancellationToken cancellationToken = default);
    }
}
