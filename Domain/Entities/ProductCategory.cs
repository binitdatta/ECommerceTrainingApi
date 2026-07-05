namespace ECommerceTrainingApi.Domain.Entities;

// Explicit join entity used to teach a many-to-many relationship.
public sealed class ProductCategory
{
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
}
