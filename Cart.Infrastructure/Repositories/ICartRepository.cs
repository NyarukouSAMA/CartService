using Cart.Domain.Entities;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Cart.Infrastructure.Repositories;

public interface ICartRepository
{
    Task<ShoppingCart?> GetByUserIdAsync(Guid userId, CancellationToken ct);
    Task<ShoppingCart> GetOrCreateAsync(Guid userId, CancellationToken ct);
    Task SaveAsync(ShoppingCart cart, CancellationToken ct);
    Task DeleteAsync(Guid userId, CancellationToken ct);
}