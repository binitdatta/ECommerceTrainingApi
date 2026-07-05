using ECommerceTrainingApi.Contracts.Common;
using ECommerceTrainingApi.Contracts.Orders;

namespace ECommerceTrainingApi.Services;

public interface IOrderService
{
    Task<PagedResponse<OrderResponse>> GetAsync(OrderQueryParameters query, CancellationToken cancellationToken);
    Task<OrderResponse> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<OrderResponse> CreateAsync(CreateOrderRequest request, CancellationToken cancellationToken);
    Task<OrderResponse> UpdateStatusAsync(int id, UpdateOrderStatusRequest request, CancellationToken cancellationToken);
}
