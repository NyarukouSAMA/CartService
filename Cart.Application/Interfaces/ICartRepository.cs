using Cart.Domain.Entities;

namespace Cart.Application.Interfaces;

public interface ICartRepository
{
    Task<ShoppingCart?> GetByUserIdAsync(Guid userId, CancellationToken ct);
    Task<ShoppingCart> GetOrCreateAsync(Guid userId, CancellationToken ct);
    Task SaveAsync(ShoppingCart cart, CancellationToken ct);
    Task DeleteAsync(Guid userId, CancellationToken ct);
}
