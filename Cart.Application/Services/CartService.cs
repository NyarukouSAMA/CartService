using Cart.Application.DTOs;
using Cart.Application.Interfaces;

namespace Cart.Application.Services;

public class CartService
{
    private readonly ICartRepository _repository;
    private readonly ICatalogService _catalog;
    private readonly IWarehouseService _warehouse;
    private readonly IEventPublisher _events;

    public CartService(
        ICartRepository repository,
        ICatalogService catalog,
        IWarehouseService warehouse,
        IEventPublisher events)
    {
        _repository = repository;
        _catalog = catalog;
        _warehouse = warehouse;
        _events = events;
    }

    /// <summary>
    /// Получить корзину пользователя с актуальными ценами из каталога.
    /// </summary>
    public async Task<CartDto> GetCartAsync(Guid userId, CancellationToken ct)
    {
        var cart = await _repository.GetByUserIdAsync(userId, ct);
        if (cart == null || cart.Items.Count == 0)
        {
            return new CartDto(Guid.Empty, userId, new List<CartItemDto>(), 0);
        }

        // Каждый раз ходим в CatalogService за ценами
        var productIds = cart.Items.Select(i => i.ProductId).ToList();
        var products = await _catalog.GetProductsAsync(productIds, ct);
        var productMap = products.ToDictionary(p => p.ProductId);

        var items = new List<CartItemDto>();
        foreach (var item in cart.Items)
        {
            if (productMap.TryGetValue(item.ProductId, out var product))
            {
                items.Add(new CartItemDto(
                    item.ProductId,
                    product.Name,
                    product.Price,
                    item.Quantity,
                    product.Price * item.Quantity));
            }
        }

        var total = items.Sum(i => i.Subtotal);
        return new CartDto(cart.Id, userId, items, total);
    }

    /// <summary>
    /// Добавить товар в корзину.
    /// </summary>
    public async Task AddItemAsync(Guid userId, Guid productId, int quantity, CancellationToken ct)
    {
        if (quantity <= 0)
            throw new ArgumentException("Quantity must be positive");

        var cart = await _repository.GetOrCreateAsync(userId, ct);
        cart.AddItem(productId, quantity);
        await _repository.SaveAsync(cart, ct);
    }

    /// <summary>
    /// Изменить количество товара в корзине.
    /// </summary>
    public async Task UpdateQuantityAsync(Guid userId, Guid productId, int quantity, CancellationToken ct)
    {
        var cart = await _repository.GetOrCreateAsync(userId, ct);
        cart.UpdateItemQuantity(productId, quantity);
        await _repository.SaveAsync(cart, ct);
    }

    /// <summary>
    /// Удалить товар из корзины.
    /// </summary>
    public async Task RemoveItemAsync(Guid userId, Guid productId, CancellationToken ct)
    {
        var cart = await _repository.GetOrCreateAsync(userId, ct);
        cart.RemoveItem(productId);
        await _repository.SaveAsync(cart, ct);
    }

    /// <summary>
    /// Чекаут — оформление заказа.
    /// </summary>
    public async Task<CheckoutResult> CheckoutAsync(Guid userId, CancellationToken ct)
    {
        // 1. Достаём корзину
        var cart = await _repository.GetByUserIdAsync(userId, ct);
        if (cart == null || cart.Items.Count == 0)
            throw new InvalidOperationException("Cart is empty");

        // 2. Получаем актуальные цены
        var productIds = cart.Items.Select(i => i.ProductId).ToList();
        var products = await _catalog.GetProductsAsync(productIds, ct);
        var productMap = products.ToDictionary(p => p.ProductId);

        // 3. Генерируем orderId
        var orderId = Guid.NewGuid();

        // 4. Резервируем на складе
        var itemsToReserve = cart.Items.ToDictionary(i => i.ProductId, i => i.Quantity);
        var reservation = await _warehouse.ReserveItemsAsync(orderId, itemsToReserve, ct);
        if (!reservation.Success)
            throw new InvalidOperationException($"Reservation failed: {reservation.ErrorMessage}");

        // 5. Считаем сумму
        var orderItems = cart.Items
            .Where(i => productMap.ContainsKey(i.ProductId))
            .Select(i => new OrderItemEvent(
                i.ProductId,
                i.Quantity,
                productMap[i.ProductId].Price))
            .ToList();

        var totalAmount = orderItems.Sum(i => i.Price * i.Quantity);

        // 6. Очищаем корзину
        cart.Clear();
        await _repository.SaveAsync(cart, ct);

        // 7. Публикуем событие в Kafka
        await _events.PublishOrderCreatedAsync(orderId, userId, orderItems, ct);

        return new CheckoutResult(orderId, totalAmount);
    }
}
