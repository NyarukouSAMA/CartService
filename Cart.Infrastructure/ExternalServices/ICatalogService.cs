using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Cart.Infrastructure.ExternalServices;

public record ProductInfo(Guid ProductId, string Name, decimal Price, bool InStock);

public interface ICatalogService
{
    Task<List<ProductInfo>> GetProductsAsync(IEnumerable<Guid> productIds, CancellationToken ct);
}