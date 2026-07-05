namespace ECommerceTrainingApi.Domain.Entities;

public sealed class Customer : BaseEntity
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }

    // One customer has many addresses.
    public ICollection<Address> Addresses { get; set; } = new List<Address>();

    // One customer has many orders.
    public ICollection<Order> Orders { get; set; } = new List<Order>();
}
