using Grpc.Net.Client;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Cart.Infrastructure.ExternalServices;

public class WarehouseGrpcClient : IWarehouseService
{
    private readonly GrpcChannel _channel;

    public WarehouseGrpcClient(string address)
    {
        _channel = GrpcChannel.ForAddress(address);
    }

    public async Task<ReservationResult> ReserveItemsAsync(
        Guid orderId,
        Dictionary<Guid, int> items,
        CancellationToken ct)
    {
        // В реальности — gRPC-вызов к WarehouseService

        await Task.Delay(25, ct);

        if (Random.Shared.Next(100) < 5)
            return new ReservationResult(false, "Insufficient stock for some items");

        return new ReservationResult(true, null);
    }
}