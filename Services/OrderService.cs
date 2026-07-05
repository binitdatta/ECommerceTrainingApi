using ECommerceTrainingApi.Contracts.Common;
using ECommerceTrainingApi.Contracts.Orders;
using ECommerceTrainingApi.Data;
using ECommerceTrainingApi.Domain.Entities;
using ECommerceTrainingApi.Infrastructure;
using ECommerceTrainingApi.Mappings;
using Microsoft.EntityFrameworkCore;

namespace ECommerceTrainingApi.Services;

public sealed class OrderService(AppDbContext dbContext) : IOrderService
{
    private static readonly IReadOnlyDictionary<OrderStatus, OrderStatus[]> AllowedTransitions =
        new Dictionary<OrderStatus, OrderStatus[]>
        {
            [OrderStatus.Pending] = [OrderStatus.Paid, OrderStatus.Cancelled],
            [OrderStatus.Paid] = [OrderStatus.Processing, OrderStatus.Cancelled],
            [OrderStatus.Processing] = [OrderStatus.Shipped, OrderStatus.Cancelled],
            [OrderStatus.Shipped] = [OrderStatus.Delivered],
            [OrderStatus.Delivered] = [],
            [OrderStatus.Cancelled] = []
        };

    public async Task<PagedResponse<OrderResponse>> GetAsync(
        OrderQueryParameters query,
        CancellationToken cancellationToken)
    {
        IQueryable<Order> orders = BuildOrderQuery(asTracking: false);

        if (query.CustomerId.HasValue)
        {
            orders = orders.Where(x => x.CustomerId == query.CustomerId.Value);
        }

        if (query.Status.HasValue)
        {
            orders = orders.Where(x => x.Status == query.Status.Value);
        }

        orders = orders.OrderByDescending(x => x.OrderedAtUtc);

        var totalCount = await orders.CountAsync(cancellationToken);
        var entities = await orders
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResponse<OrderResponse>(
            entities.Select(x => x.ToResponse()).ToArray(),
            query.Page,
            query.PageSize,
            totalCount,
            totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)query.PageSize));
    }

    public async Task<OrderResponse> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var order = await LoadOrderAsync(id, asTracking: false, cancellationToken);
        return order.ToResponse();
    }

    public async Task<OrderResponse> CreateAsync(
        CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        var customerExists = await dbContext.Customers
            .AnyAsync(x => x.Id == request.CustomerId, cancellationToken);

        if (!customerExists)
        {
            throw ApiException.BadRequest($"Customer {request.CustomerId} does not exist.");
        }

        var duplicateProductIds = request.Items
            .GroupBy(x => x.ProductId)
            .Where(x => x.Count() > 1)
            .Select(x => x.Key)
            .ToArray();

        if (duplicateProductIds.Length > 0)
        {
            throw ApiException.BadRequest(
                $"Each product may appear only once. Duplicate product IDs: {string.Join(", ", duplicateProductIds)}.");
        }

        var requestedProductIds = request.Items.Select(x => x.ProductId).ToArray();
        var products = await dbContext.Products
            .Where(x => requestedProductIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, cancellationToken);

        var missingIds = requestedProductIds.Except(products.Keys).ToArray();
        if (missingIds.Length > 0)
        {
            throw ApiException.BadRequest($"Unknown product IDs: {string.Join(", ", missingIds)}.");
        }

        var order = new Order
        {
            CustomerId = request.CustomerId,
            OrderNumber = GenerateOrderNumber(),
            Status = OrderStatus.Pending,
            OrderedAtUtc = DateTimeOffset.UtcNow
        };

        foreach (var requestedItem in request.Items)
        {
            var product = products[requestedItem.ProductId];

            if (!product.IsActive)
            {
                throw ApiException.Conflict($"Product {product.Id} ('{product.Name}') is inactive.");
            }

            if (product.StockQuantity < requestedItem.Quantity)
            {
                throw ApiException.Conflict(
                    $"Product {product.Id} ('{product.Name}') has only {product.StockQuantity} units in stock.");
            }

            product.StockQuantity -= requestedItem.Quantity;
            product.UpdatedAtUtc = DateTimeOffset.UtcNow;

            order.Items.Add(new OrderItem
            {
                ProductId = product.Id,
                Product = product,
                Quantity = requestedItem.Quantity,
                UnitPrice = product.Price
            });
        }

        order.TotalAmount = order.Items.Sum(x => x.LineTotal);
        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(order.Id, cancellationToken);
    }

    public async Task<OrderResponse> UpdateStatusAsync(
        int id,
        UpdateOrderStatusRequest request,
        CancellationToken cancellationToken)
    {
        var order = await LoadOrderAsync(id, asTracking: true, cancellationToken);

        if (order.Status == request.Status)
        {
            return order.ToResponse();
        }

        if (!AllowedTransitions[order.Status].Contains(request.Status))
        {
            throw ApiException.Conflict(
                $"Invalid order transition: {order.Status} -> {request.Status}.");
        }

        if (request.Status == OrderStatus.Cancelled)
        {
            foreach (var item in order.Items)
            {
                item.Product.StockQuantity += item.Quantity;
                item.Product.UpdatedAtUtc = DateTimeOffset.UtcNow;
            }
        }

        order.Status = request.Status;
        order.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(id, cancellationToken);
    }

    private IQueryable<Order> BuildOrderQuery(bool asTracking)
    {
        IQueryable<Order> query = dbContext.Orders
            .Include(x => x.Customer)
            .Include(x => x.Items)
            .ThenInclude(x => x.Product);

        return asTracking ? query : query.AsNoTracking();
    }

    private async Task<Order> LoadOrderAsync(
        int id,
        bool asTracking,
        CancellationToken cancellationToken)
    {
        return await BuildOrderQuery(asTracking)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw ApiException.NotFound($"Order {id} was not found.");
    }

    private static string GenerateOrderNumber() =>
        $"ORD-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
}
