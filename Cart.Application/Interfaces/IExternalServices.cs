using Cart.Application.DTOs;

namespace Cart.Application.Interfaces;

/// <summary>
/// Получение информации о товарах (цена, название, наличие).
/// Реализация — gRPC-вызов в CatalogService.
/// </summary>
public interface ICatalogService
{
    Task<List<ProductInfo>> GetProductsAsync(IEnumerable<Guid> productIds, CancellationToken ct);
}

/// <summary>
/// Резервирование товаров на складе при чекауте.
/// Реализация — gRPC-вызов в WarehouseService.
/// </summary>
public interface IWarehouseService
{
    Task<ReservationResult> ReserveItemsAsync(
        Guid orderId,
        Dictionary<Guid, int> items, // productId → quantity
        CancellationToken ct);
}

/// <summary>
/// Публикация событий.
/// Реализация — Kafka producer.
/// </summary>
public interface IEventPublisher
{
    Task PublishOrderCreatedAsync(Guid orderId, Guid userId, List<OrderItemEvent> items, CancellationToken ct);
}

public record OrderItemEvent(Guid ProductId, int Quantity, decimal Price);
