using ECommerceTrainingApi.Contracts.Common;
using ECommerceTrainingApi.Contracts.Products;

namespace ECommerceTrainingApi.Services;

public interface IProductService
{
    Task<PagedResponse<ProductResponse>> GetAsync(ProductQueryParameters query, CancellationToken cancellationToken);
    Task<ProductResponse> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<ProductResponse> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken);
    Task<ProductResponse> UpdateAsync(int id, UpdateProductRequest request, CancellationToken cancellationToken);
    Task<ProductResponse> AdjustStockAsync(int id, AdjustStockRequest request, CancellationToken cancellationToken);
    Task<ProductResponse> ReplaceCategoriesAsync(int id, ReplaceProductCategoriesRequest request, CancellationToken cancellationToken);
    Task DeleteAsync(int id, CancellationToken cancellationToken);
}
