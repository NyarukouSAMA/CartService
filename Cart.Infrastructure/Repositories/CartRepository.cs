using Cart.Domain.Entities;
using Cart.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Cart.Infrastructure.Repositories;

public class CartRepository : ICartRepository
{
    private readonly CartDbContext _db;

    public CartRepository(CartDbContext db)
    {
        _db = db;
    }

    public async Task<ShoppingCart?> GetByUserIdAsync(Guid userId, CancellationToken ct)
    {
        return await _db.Carts
            .Include(c => c.Items)
            .FirstOrDefaultAsync(c => c.UserId == userId, ct);
    }

    public async Task<ShoppingCart> GetOrCreateAsync(Guid userId, CancellationToken ct)
    {
        var cart = await GetByUserIdAsync(userId, ct);
        if (cart != null)
            return cart;

        cart = new ShoppingCart
        {
            UserId = userId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _db.Carts.Add(cart);
        await _db.SaveChangesAsync(ct);
        return cart;
    }

    public async Task SaveAsync(ShoppingCart cart, CancellationToken ct)
    {
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Guid userId, CancellationToken ct)
    {
        var cart = await _db.Carts.FirstOrDefaultAsync(c => c.UserId == userId, ct);
        if (cart != null)
        {
            _db.Carts.Remove(cart);
            await _db.SaveChangesAsync(ct);
        }
    }
}