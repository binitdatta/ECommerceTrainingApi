namespace ECommerceTrainingApi.Domain.Entities;

public sealed class Order : BaseEntity
{
    public string OrderNumber { get; set; } = string.Empty;

    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    public DateTimeOffset OrderedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public decimal TotalAmount { get; set; }

    // One order has many order items.
    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
}
