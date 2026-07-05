using ECommerceTrainingApi.Contracts.Common;
using ECommerceTrainingApi.Contracts.Products;
using ECommerceTrainingApi.Data;
using ECommerceTrainingApi.Domain.Entities;
using ECommerceTrainingApi.Infrastructure;
using ECommerceTrainingApi.Mappings;
using Microsoft.EntityFrameworkCore;

namespace ECommerceTrainingApi.Services;

public sealed class ProductService(AppDbContext dbContext) : IProductService
{
    public async Task<PagedResponse<ProductResponse>> GetAsync(
        ProductQueryParameters query,
        CancellationToken cancellationToken)
    {
        if (query.MinPrice.HasValue && query.MaxPrice.HasValue && query.MinPrice > query.MaxPrice)
        {
            throw ApiException.BadRequest("minPrice cannot be greater than maxPrice.");
        }

        IQueryable<Product> products = dbContext.Products
            .AsNoTracking()
            .Include(x => x.ProductCategories)
            .ThenInclude(x => x.Category);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLowerInvariant();
            products = products.Where(x =>
                x.Name.ToLower().Contains(search) ||
                x.Sku.ToLower().Contains(search) ||
                (x.Description != null && x.Description.ToLower().Contains(search)));
        }

        if (query.CategoryId.HasValue)
        {
            products = products.Where(x =>
                x.ProductCategories.Any(pc => pc.CategoryId == query.CategoryId.Value));
        }

        if (query.MinPrice.HasValue)
        {
            products = products.Where(x => x.Price >= query.MinPrice.Value);
        }

        if (query.MaxPrice.HasValue)
        {
            products = products.Where(x => x.Price <= query.MaxPrice.Value);
        }

        if (query.IsActive.HasValue)
        {
            products = products.Where(x => x.IsActive == query.IsActive.Value);
        }

        products = query.Sort.Trim().ToLowerInvariant() switch
        {
            "name-desc" => products.OrderByDescending(x => x.Name),
            "price" => products.OrderBy(x => x.Price).ThenBy(x => x.Name),
            "price-desc" => products.OrderByDescending(x => x.Price).ThenBy(x => x.Name),
            "stock" => products.OrderBy(x => x.StockQuantity).ThenBy(x => x.Name),
            "stock-desc" => products.OrderByDescending(x => x.StockQuantity).ThenBy(x => x.Name),
            _ => products.OrderBy(x => x.Name)
        };

        var totalCount = await products.CountAsync(cancellationToken);
        var entities = await products
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResponse<ProductResponse>(
            entities.Select(x => x.ToResponse()).ToArray(),
            query.Page,
            query.PageSize,
            totalCount,
            CalculateTotalPages(totalCount, query.PageSize));
    }

    public async Task<ProductResponse> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var product = await LoadProductAsync(id, asTracking: false, cancellationToken);
        return product.ToResponse();
    }

    public async Task<ProductResponse> CreateAsync(
        CreateProductRequest request,
        CancellationToken cancellationToken)
    {
        var normalizedSku = request.Sku.Trim().ToUpperInvariant();
        await EnsureUniqueSkuAsync(normalizedSku, null, cancellationToken);
        var categories = await LoadCategoriesAsync(request.CategoryIds, cancellationToken);

        var product = new Product
        {
            Sku = normalizedSku,
            Name = request.Name.Trim(),
            Description = NormalizeOptional(request.Description),
            Price = request.Price,
            StockQuantity = request.StockQuantity,
            IsActive = request.IsActive
        };

        foreach (var category in categories)
        {
            product.ProductCategories.Add(new ProductCategory { Category = category });
        }

        dbContext.Products.Add(product);
        await dbContext.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(product.Id, cancellationToken);
    }

    public async Task<ProductResponse> UpdateAsync(
        int id,
        UpdateProductRequest request,
        CancellationToken cancellationToken)
    {
        var product = await LoadProductAsync(id, asTracking: true, cancellationToken);
        var normalizedSku = request.Sku.Trim().ToUpperInvariant();
        await EnsureUniqueSkuAsync(normalizedSku, id, cancellationToken);
        var categories = await LoadCategoriesAsync(request.CategoryIds, cancellationToken);

        product.Sku = normalizedSku;
        product.Name = request.Name.Trim();
        product.Description = NormalizeOptional(request.Description);
        product.Price = request.Price;
        product.StockQuantity = request.StockQuantity;
        product.IsActive = request.IsActive;
        product.UpdatedAtUtc = DateTimeOffset.UtcNow;

        SynchronizeCategories(product, categories);

        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<ProductResponse> AdjustStockAsync(
        int id,
        AdjustStockRequest request,
        CancellationToken cancellationToken)
    {
        if (request.QuantityDelta == 0)
        {
            throw ApiException.BadRequest("quantityDelta must be greater than or less than zero.");
        }

        var product = await LoadProductAsync(id, asTracking: true, cancellationToken);
        var newQuantity = product.StockQuantity + request.QuantityDelta;

        if (newQuantity < 0)
        {
            throw ApiException.Conflict(
                $"Stock cannot become negative. Current stock is {product.StockQuantity}.");
        }

        product.StockQuantity = newQuantity;
        product.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<ProductResponse> ReplaceCategoriesAsync(
        int id,
        ReplaceProductCategoriesRequest request,
        CancellationToken cancellationToken)
    {
        var product = await LoadProductAsync(id, asTracking: true, cancellationToken);
        var categories = await LoadCategoriesAsync(request.CategoryIds, cancellationToken);

        SynchronizeCategories(product, categories);

        product.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var product = await dbContext.Products.FindAsync(new object[] { id }, cancellationToken)
            ?? throw ApiException.NotFound($"Product {id} was not found.");

        var usedInOrders = await dbContext.OrderItems
            .AnyAsync(x => x.ProductId == id, cancellationToken);

        if (usedInOrders)
        {
            throw ApiException.Conflict(
                "This product is referenced by an order and cannot be deleted. Deactivate it instead.");
        }

        dbContext.Products.Remove(product);
        await dbContext.SaveChangesAsync(cancellationToken);
    }


    private void SynchronizeCategories(Product product, IReadOnlyCollection<Category> categories)
    {
        var requestedIds = categories.Select(x => x.Id).ToHashSet();

        var linksToRemove = product.ProductCategories
            .Where(x => !requestedIds.Contains(x.CategoryId))
            .ToArray();

        dbContext.ProductCategories.RemoveRange(linksToRemove);

        var existingIds = product.ProductCategories
            .Select(x => x.CategoryId)
            .ToHashSet();

        foreach (var category in categories.Where(x => !existingIds.Contains(x.Id)))
        {
            product.ProductCategories.Add(new ProductCategory
            {
                ProductId = product.Id,
                CategoryId = category.Id,
                Category = category
            });
        }
    }

    private async Task<Product> LoadProductAsync(
        int id,
        bool asTracking,
        CancellationToken cancellationToken)
    {
        IQueryable<Product> query = dbContext.Products
            .Include(x => x.ProductCategories)
            .ThenInclude(x => x.Category);

        if (!asTracking)
        {
            query = query.AsNoTracking();
        }

        return await query.SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw ApiException.NotFound($"Product {id} was not found.");
    }

    private async Task EnsureUniqueSkuAsync(
        string sku,
        int? excludedId,
        CancellationToken cancellationToken)
    {
        var exists = await dbContext.Products.AnyAsync(
            x => x.Sku == sku && (!excludedId.HasValue || x.Id != excludedId.Value),
            cancellationToken);

        if (exists)
        {
            throw ApiException.Conflict($"A product with SKU '{sku}' already exists.");
        }
    }

    private async Task<List<Category>> LoadCategoriesAsync(
        IEnumerable<int> requestedIds,
        CancellationToken cancellationToken)
    {
        var ids = requestedIds.Distinct().ToArray();
        if (ids.Length == 0)
        {
            return [];
        }

        var categories = await dbContext.Categories
            .Where(x => ids.Contains(x.Id))
            .ToListAsync(cancellationToken);

        var missingIds = ids.Except(categories.Select(x => x.Id)).ToArray();
        if (missingIds.Length > 0)
        {
            throw ApiException.BadRequest(
                $"Unknown category IDs: {string.Join(", ", missingIds)}.");
        }

        return categories;
    }

    private static int CalculateTotalPages(int totalCount, int pageSize) =>
        totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
