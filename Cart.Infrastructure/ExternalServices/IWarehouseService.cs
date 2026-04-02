using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Cart.Infrastructure.ExternalServices;

public record ReservationResult(bool Success, string? ErrorMessage);

public interface IWarehouseService
{
    Task<ReservationResult> ReserveItemsAsync(
        Guid orderId,
        Dictionary<Guid, int> items,
        CancellationToken ct);
}