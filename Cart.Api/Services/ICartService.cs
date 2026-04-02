using Cart.Api.Models;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Cart.Api.Services;

public interface ICartService
{
    Task<CartResponse> GetCartAsync(Guid userId, CancellationToken ct);
    Task AddItemAsync(Guid userId, Guid productId, int quantity, CancellationToken ct);
    Task UpdateQuantityAsync(Guid userId, Guid productId, int quantity, CancellationToken ct);
    Task RemoveItemAsync(Guid userId, Guid productId, CancellationToken ct);
    Task<CheckoutResponse> CheckoutAsync(Guid userId, CancellationToken ct);
}