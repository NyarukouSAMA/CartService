using System;

namespace Cart.Api.Models;

public class AddItemRequest
{
    public Guid ProductId { get; set; }
    public int Quantity { get; set; }
}