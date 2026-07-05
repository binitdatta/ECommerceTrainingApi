using System.ComponentModel.DataAnnotations;
using ECommerceTrainingApi.Contracts.Common;

namespace ECommerceTrainingApi.Contracts.Products;

public sealed class ProductQueryParameters : PaginationQuery
{
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public bool? IsActive { get; set; }

    /// <summary>Supported values: name, name-desc, price, price-desc, stock, stock-desc.</summary>
    public string Sort { get; set; } = "name";
}

public sealed class CreateProductRequest
{
    [Required, StringLength(50)]
    public string Sku { get; init; } = string.Empty;

    [Required, StringLength(200)]
    public string Name { get; init; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; init; }

    [Range(0.01, 1_000_000)]
    public decimal Price { get; init; }

    [Range(0, 1_000_000)]
    public int StockQuantity { get; init; }

    public bool IsActive { get; init; } = true;

    public List<int> CategoryIds { get; init; } = [];
}

public sealed class UpdateProductRequest
{
    [Required, StringLength(50)]
    public string Sku { get; init; } = string.Empty;

    [Required, StringLength(200)]
    public string Name { get; init; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; init; }

    [Range(0.01, 1_000_000)]
    public decimal Price { get; init; }

    [Range(0, 1_000_000)]
    public int StockQuantity { get; init; }

    public bool IsActive { get; init; }

    public List<int> CategoryIds { get; init; } = [];
}

public sealed class AdjustStockRequest
{
    [Range(-1_000_000, 1_000_000)]
    public int QuantityDelta { get; init; }
}

public sealed class ReplaceProductCategoriesRequest
{
    public List<int> CategoryIds { get; init; } = [];
}

public sealed record CategorySummaryResponse(int Id, string Name);

public sealed record ProductResponse(
    int Id,
    string Sku,
    string Name,
    string? Description,
    decimal Price,
    int StockQuantity,
    bool IsActive,
    IReadOnlyCollection<CategorySummaryResponse> Categories,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc);
