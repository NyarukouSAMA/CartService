namespace Cart.Application.DTOs;

public record CartDto(
    Guid Id,
    Guid UserId,
    List<CartItemDto> Items,
    decimal TotalPrice);

public record CartItemDto(
    Guid ProductId,
    string ProductName,
    decimal Price,
    int Quantity,
    decimal Subtotal);

public record AddItemRequest(Guid ProductId, int Quantity);

public record UpdateQuantityRequest(int Quantity);

public record CheckoutResult(Guid OrderId, decimal TotalAmount);

public record ProductInfo(Guid ProductId, string Name, decimal Price, bool InStock);

public record ReservationResult(bool Success, string? ErrorMessage);
