using System.ComponentModel.DataAnnotations;
using ECommerceTrainingApi.Contracts.Common;
using ECommerceTrainingApi.Domain.Entities;

namespace ECommerceTrainingApi.Contracts.Orders;

public sealed class OrderQueryParameters : PaginationQuery
{
    public int? CustomerId { get; set; }
    public OrderStatus? Status { get; set; }
}

public sealed class CreateOrderRequest
{
    [Range(1, int.MaxValue)]
    public int CustomerId { get; init; }

    [Required, MinLength(1)]
    public List<CreateOrderItemRequest> Items { get; init; } = [];
}

public sealed class CreateOrderItemRequest
{
    [Range(1, int.MaxValue)]
    public int ProductId { get; init; }

    [Range(1, 1000)]
    public int Quantity { get; init; }
}

public sealed class UpdateOrderStatusRequest
{
    public OrderStatus Status { get; init; }
}

public sealed record OrderItemResponse(
    int Id,
    int ProductId,
    string ProductSku,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal);

public sealed record OrderResponse(
    int Id,
    string OrderNumber,
    int CustomerId,
    string CustomerName,
    DateTimeOffset OrderedAtUtc,
    OrderStatus Status,
    decimal TotalAmount,
    IReadOnlyCollection<OrderItemResponse> Items,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc);
