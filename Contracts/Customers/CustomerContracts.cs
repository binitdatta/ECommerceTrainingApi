using System.ComponentModel.DataAnnotations;
using ECommerceTrainingApi.Contracts.Common;

namespace ECommerceTrainingApi.Contracts.Customers;

public sealed class CustomerQueryParameters : PaginationQuery
{
    public string? Search { get; set; }
}

public sealed class CreateCustomerRequest
{
    [Required, StringLength(100)]
    public string FirstName { get; init; } = string.Empty;

    [Required, StringLength(100)]
    public string LastName { get; init; } = string.Empty;

    [Required, EmailAddress, StringLength(320)]
    public string Email { get; init; } = string.Empty;

    [Phone, StringLength(40)]
    public string? Phone { get; init; }
}

public sealed class UpdateCustomerRequest
{
    [Required, StringLength(100)]
    public string FirstName { get; init; } = string.Empty;

    [Required, StringLength(100)]
    public string LastName { get; init; } = string.Empty;

    [Required, EmailAddress, StringLength(320)]
    public string Email { get; init; } = string.Empty;

    [Phone, StringLength(40)]
    public string? Phone { get; init; }
}

public sealed class CreateAddressRequest
{
    [Required, StringLength(50)]
    public string Label { get; init; } = "Home";

    [Required, StringLength(200)]
    public string Line1 { get; init; } = string.Empty;

    [StringLength(200)]
    public string? Line2 { get; init; }

    [Required, StringLength(100)]
    public string City { get; init; } = string.Empty;

    [Required, StringLength(100)]
    public string StateOrProvince { get; init; } = string.Empty;

    [Required, StringLength(20)]
    public string PostalCode { get; init; } = string.Empty;

    [Required, StringLength(2, MinimumLength = 2)]
    public string CountryCode { get; init; } = "US";

    public bool IsDefault { get; init; }
}

public sealed record AddressResponse(
    int Id,
    string Label,
    string Line1,
    string? Line2,
    string City,
    string StateOrProvince,
    string PostalCode,
    string CountryCode,
    bool IsDefault);

public sealed record CustomerResponse(
    int Id,
    string FirstName,
    string LastName,
    string FullName,
    string Email,
    string? Phone,
    IReadOnlyCollection<AddressResponse> Addresses,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc);
