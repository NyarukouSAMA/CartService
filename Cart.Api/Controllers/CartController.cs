using Cart.Api.Models;
using Cart.Api.Services;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Cart.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CartController : ControllerBase
{
    private readonly ICartService _cartService;

    public CartController(ICartService cartService)
    {
        _cartService = cartService;
    }

    [HttpGet("{userId:guid}")]
    public async Task<ActionResult<CartResponse>> GetCart(Guid userId, CancellationToken ct)
    {
        var cart = await _cartService.GetCartAsync(userId, ct);
        return Ok(cart);
    }

    [HttpPost("{userId:guid}/items")]
    public async Task<IActionResult> AddItem(Guid userId, [FromBody] AddItemRequest request, CancellationToken ct)
    {
        await _cartService.AddItemAsync(userId, request.ProductId, request.Quantity, ct);
        return Ok();
    }

    [HttpPut("{userId:guid}/items/{productId:guid}")]
    public async Task<IActionResult> UpdateQuantity(
        Guid userId, Guid productId, [FromBody] UpdateQuantityRequest request, CancellationToken ct)
    {
        await _cartService.UpdateQuantityAsync(userId, productId, request.Quantity, ct);
        return Ok();
    }

    [HttpDelete("{userId:guid}/items/{productId:guid}")]
    public async Task<IActionResult> RemoveItem(Guid userId, Guid productId, CancellationToken ct)
    {
        await _cartService.RemoveItemAsync(userId, productId, ct);
        return Ok();
    }

    [HttpPost("{userId:guid}/checkout")]
    public async Task<ActionResult<CheckoutResponse>> Checkout(Guid userId, CancellationToken ct)
    {
        try
        {
            var result = await _cartService.CheckoutAsync(userId, ct);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { Error = ex.Message });
        }
    }
}