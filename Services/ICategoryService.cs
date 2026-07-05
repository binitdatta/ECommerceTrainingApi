using ECommerceTrainingApi.Contracts.Categories;
using ECommerceTrainingApi.Contracts.Common;

namespace ECommerceTrainingApi.Services;

public interface ICategoryService
{
    Task<PagedResponse<CategoryResponse>> GetAsync(CategoryQueryParameters query, CancellationToken cancellationToken);
    Task<CategoryResponse> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<CategoryResponse> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken);
    Task<CategoryResponse> UpdateAsync(int id, UpdateCategoryRequest request, CancellationToken cancellationToken);
    Task DeleteAsync(int id, CancellationToken cancellationToken);
}
