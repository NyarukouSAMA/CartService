using System;

namespace Cart.Api.Models;

public class CheckoutResponse
{
    public Guid OrderId { get; set; }
    public decimal TotalAmount { get; set; }
}