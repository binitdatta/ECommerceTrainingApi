using ECommerceTrainingApi.Contracts.Categories;
using ECommerceTrainingApi.Contracts.Common;
using ECommerceTrainingApi.Data;
using ECommerceTrainingApi.Domain.Entities;
using ECommerceTrainingApi.Infrastructure;
using ECommerceTrainingApi.Mappings;
using Microsoft.EntityFrameworkCore;

namespace ECommerceTrainingApi.Services;

public sealed class CategoryService(AppDbContext dbContext) : ICategoryService
{
    public async Task<PagedResponse<CategoryResponse>> GetAsync(
        CategoryQueryParameters query,
        CancellationToken cancellationToken)
    {
        IQueryable<Category> categories = dbContext.Categories
            .AsNoTracking()
            .Include(x => x.ProductCategories)
            .ThenInclude(x => x.Product);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLowerInvariant();
            categories = categories.Where(x =>
                x.Name.ToLower().Contains(search) ||
                (x.Description != null && x.Description.ToLower().Contains(search)));
        }

        categories = categories.OrderBy(x => x.Name);

        var totalCount = await categories.CountAsync(cancellationToken);
        var entities = await categories
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResponse<CategoryResponse>(
            entities.Select(x => x.ToResponse()).ToArray(),
            query.Page,
            query.PageSize,
            totalCount,
            totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)query.PageSize));
    }

    public async Task<CategoryResponse> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var category = await LoadCategoryAsync(id, asTracking: false, cancellationToken);
        return category.ToResponse();
    }

    public async Task<CategoryResponse> CreateAsync(
        CreateCategoryRequest request,
        CancellationToken cancellationToken)
    {
        var normalizedName = request.Name.Trim();
        await EnsureUniqueNameAsync(normalizedName, null, cancellationToken);

        var category = new Category
        {
            Name = normalizedName,
            Description = NormalizeOptional(request.Description)
        };

        dbContext.Categories.Add(category);
        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(category.Id, cancellationToken);
    }

    public async Task<CategoryResponse> UpdateAsync(
        int id,
        UpdateCategoryRequest request,
        CancellationToken cancellationToken)
    {
        var category = await LoadCategoryAsync(id, asTracking: true, cancellationToken);
        var normalizedName = request.Name.Trim();
        await EnsureUniqueNameAsync(normalizedName, id, cancellationToken);

        category.Name = normalizedName;
        category.Description = NormalizeOptional(request.Description);
        category.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var category = await LoadCategoryAsync(id, asTracking: true, cancellationToken);
        if (category.ProductCategories.Count > 0)
        {
            throw ApiException.Conflict(
                "This category is assigned to products. Remove those assignments before deleting it.");
        }

        dbContext.Categories.Remove(category);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<Category> LoadCategoryAsync(
        int id,
        bool asTracking,
        CancellationToken cancellationToken)
    {
        IQueryable<Category> query = dbContext.Categories
            .Include(x => x.ProductCategories)
            .ThenInclude(x => x.Product);

        if (!asTracking)
        {
            query = query.AsNoTracking();
        }

        return await query.SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw ApiException.NotFound($"Category {id} was not found.");
    }

    private async Task EnsureUniqueNameAsync(
        string name,
        int? excludedId,
        CancellationToken cancellationToken)
    {
        var normalized = name.ToLowerInvariant();
        var exists = await dbContext.Categories.AnyAsync(
            x => x.Name.ToLower() == normalized &&
                 (!excludedId.HasValue || x.Id != excludedId.Value),
            cancellationToken);

        if (exists)
        {
            throw ApiException.Conflict($"A category named '{name}' already exists.");
        }
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
