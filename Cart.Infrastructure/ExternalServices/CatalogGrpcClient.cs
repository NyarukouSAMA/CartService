using Grpc.Net.Client;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Cart.Infrastructure.ExternalServices;

public class CatalogGrpcClient : ICatalogService
{
    private readonly GrpcChannel _channel;

    public CatalogGrpcClient(string address)
    {
        _channel = GrpcChannel.ForAddress(address);
    }

    public async Task<List<ProductInfo>> GetProductsAsync(
        IEnumerable<Guid> productIds, CancellationToken ct)
    {
        // В реальности — вызов сгенерированного gRPC-клиента:
        // var client = new Catalog.CatalogClient(_channel);
        // var response = await client.GetProductsAsync(request, cancellationToken: ct);
        //
        // Заглушка, имитирующая сетевой вызов:

        await Task.Delay(15, ct);

        return productIds.Select(id => new ProductInfo(
            id,
            $"Product-{id.ToString()[..8]}",
            Random.Shared.Next(100, 10000),
            true
        )).ToList();
    }
}