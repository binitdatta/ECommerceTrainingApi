using System.ComponentModel.DataAnnotations;
using ECommerceTrainingApi.Contracts.Common;
using ECommerceTrainingApi.Contracts.Products;

namespace ECommerceTrainingApi.Contracts.Categories;

public sealed class CategoryQueryParameters : PaginationQuery
{
    public string? Search { get; set; }
}

public sealed class CreateCategoryRequest
{
    [Required, StringLength(100)]
    public string Name { get; init; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; init; }
}

public sealed class UpdateCategoryRequest
{
    [Required, StringLength(100)]
    public string Name { get; init; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; init; }
}

public sealed record CategoryResponse(
    int Id,
    string Name,
    string? Description,
    int ProductCount,
    IReadOnlyCollection<ProductSummaryResponse> Products,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc);

public sealed record ProductSummaryResponse(
    int Id,
    string Sku,
    string Name,
    decimal Price,
    bool IsActive);
