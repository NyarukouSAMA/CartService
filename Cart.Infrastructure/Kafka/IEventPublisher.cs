using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Cart.Infrastructure.Kafka;

public record OrderItemEvent(Guid ProductId, int Quantity, decimal Price);

public interface IEventPublisher
{
    Task PublishOrderCreatedAsync(
        Guid orderId,
        Guid userId,
        List<OrderItemEvent> items,
        CancellationToken ct);
}