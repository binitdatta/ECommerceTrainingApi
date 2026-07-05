using System.ComponentModel.DataAnnotations.Schema;

namespace ECommerceTrainingApi.Domain.Entities;

public sealed class OrderItem : BaseEntity
{
    // Many order items belong to one order.
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;

    // Many order items can reference one product.
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }

    [NotMapped]
    public decimal LineTotal => Quantity * UnitPrice;
}
