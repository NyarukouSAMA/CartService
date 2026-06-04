using Cart.Api.Models;
using Cart.Domain.Entities;
using Cart.Infrastructure.Cache;
using Cart.Infrastructure.ExternalServices;
using Cart.Infrastructure.Kafka;
using Cart.Infrastructure.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Cart.Api.Services;

public class CartService : ICartService
{
    private readonly ICartRepository _repository;
    private readonly ICatalogService _catalog;
    private readonly IWarehouseService _warehouse;
    private readonly IEventPublisher _events;
    private readonly ICacheService<ShoppingCart> _cache;

    public CartService(
        ICartRepository repository,
        ICatalogService catalog,
        IWarehouseService warehouse,
        IEventPublisher events,
        ICacheService<ShoppingCart> cache)
    {
        _repository = repository;
        _catalog = catalog;
        _warehouse = warehouse;
        _events = events;
        _cache = cache;
    }

    public async Task<CartResponse> GetCartAsync(Guid userId, CancellationToken ct)
    {
        var (found, cart) = await _cache.GetOrAddAsync(userId.ToString(), (userId, ct) => _repository.GetByUserIdAsync(new Guid(userId), ct)!, ct);

        if (!found || cart == null || cart.Items.Count == 0)
        {
            return new CartResponse { UserId = userId, Items = new(), TotalPrice = 0 };
        }

        var productIds = cart.Items.Select(i => i.ProductId).ToList();
        var products = await _catalog.GetProductsAsync(productIds, ct);
        var productMap = products.ToDictionary(p => p.ProductId);

        var items = new List<CartItemResponse>();
        foreach (var item in cart.Items)
        {
            if (productMap.TryGetValue(item.ProductId, out var product))
            {
                items.Add(new CartItemResponse
                {
                    ProductId = item.ProductId,
                    Name = product.Name,
                    Price = product.Price,
                    Quantity = item.Quantity,
                    Subtotal = product.Price * item.Quantity
                });
            }
        }

        return new CartResponse
        {
            Id = cart.Id,
            UserId = userId,
            Items = items,
            TotalPrice = items.Sum(i => i.Subtotal)
        };
    }

    public async Task AddItemAsync(Guid userId, Guid productId, int quantity, CancellationToken ct)
    {
        if (quantity <= 0)
            throw new ArgumentException("Quantity must be positive");

        var (found, cart) = await _cache.GetOrAddAsync(
            userId.ToString(),
            (userId, ct) => _repository.GetOrCreateAsync(new Guid(userId), ct)!,
            ct
        );

        var existing = cart!.Items.FirstOrDefault(i => i.ProductId == productId);
        if (existing != null)
        {
            existing.Quantity += quantity;
        }
        else
        {
            cart!.Items.Add(new CartItem
            {
                CartId = cart.Id,
                ProductId = productId,
                Quantity = quantity
            });
        }

        cart.UpdatedAt = DateTime.UtcNow;
        await _repository.SaveAsync(cart, ct);

        await _cache.InvalidateKeyAsync(userId.ToString(), ct);
    }

    public async Task UpdateQuantityAsync(Guid userId, Guid productId, int quantity, CancellationToken ct)
    {
        var (found, cart) = await _cache.GetOrAddAsync(
            userId.ToString(),
            (userId, ct) => _repository.GetOrCreateAsync(new Guid(userId), ct)!,
            ct
        );
        var item = cart!.Items.FirstOrDefault(i => i.ProductId == productId);

        if (item == null)
            throw new InvalidOperationException($"Product {productId} not found in cart");

        if (quantity <= 0)
        {
            cart.Items.Remove(item);
        }
        else
        {
            item.Quantity = quantity;
        }

        cart.UpdatedAt = DateTime.UtcNow;
        await _repository.SaveAsync(cart, ct);

        await _cache.InvalidateKeyAsync(userId.ToString(), ct);
    }

    public async Task RemoveItemAsync(Guid userId, Guid productId, CancellationToken ct)
    {
        var (found, cart) = await _cache.GetOrAddAsync(
            userId.ToString(),
            (userId, ct) => _repository.GetOrCreateAsync(new Guid(userId), ct)!,
            ct
        );

        var item = cart!.Items.FirstOrDefault(i => i.ProductId == productId);

        if (item != null)
        {
            cart.Items.Remove(item);
            cart.UpdatedAt = DateTime.UtcNow;
            await _repository.SaveAsync(cart, ct);

            await _cache.InvalidateKeyAsync(userId.ToString(), ct);
        }
    }

    public async Task<CheckoutResponse> CheckoutAsync(Guid userId, CancellationToken ct)
    {
        var (found, cart) = await _cache.GetOrAddAsync(
            userId.ToString(),
            (userId, ct) => _repository.GetByUserIdAsync(new Guid(userId), ct)!,
            ct
        );
        if (!found || cart == null || cart.Items.Count == 0)
            throw new InvalidOperationException("Cart is empty");

        // Актуальные цены
        var productIds = cart.Items.Select(i => i.ProductId).ToList();
        var products = await _catalog.GetProductsAsync(productIds, ct);
        var productMap = products.ToDictionary(p => p.ProductId);

        var orderId = Guid.NewGuid();

        // Резервируем на складе
        var itemsToReserve = cart.Items.ToDictionary(i => i.ProductId, i => i.Quantity);
        var reservation = await _warehouse.ReserveItemsAsync(orderId, itemsToReserve, ct);
        if (!reservation.Success)
            throw new InvalidOperationException($"Reservation failed: {reservation.ErrorMessage}");

        // Формируем событие
        var orderItems = cart.Items
            .Where(i => productMap.ContainsKey(i.ProductId))
            .Select(i => new OrderItemEvent(i.ProductId, i.Quantity, productMap[i.ProductId].Price))
            .ToList();

        var totalAmount = orderItems.Sum(i => i.Price * i.Quantity);

        // Очищаем корзину
        cart.Items.Clear();
        cart.UpdatedAt = DateTime.UtcNow;
        await _repository.SaveAsync(cart, ct);

        // Инвалидация кеша
        await _cache.InvalidateKeyAsync(userId.ToString(), ct);

        // Публикуем событие
        await _events.PublishOrderCreatedAsync(orderId, userId, orderItems, ct);

        return new CheckoutResponse { OrderId = orderId, TotalAmount = totalAmount };
    }
}