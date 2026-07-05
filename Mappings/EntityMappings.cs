using ECommerceTrainingApi.Contracts.Categories;
using ECommerceTrainingApi.Contracts.Customers;
using ECommerceTrainingApi.Contracts.Orders;
using ECommerceTrainingApi.Contracts.Products;
using ECommerceTrainingApi.Domain.Entities;

namespace ECommerceTrainingApi.Mappings;

public static class EntityMappings
{
    public static ProductResponse ToResponse(this Product product) =>
        new(
            product.Id,
            product.Sku,
            product.Name,
            product.Description,
            product.Price,
            product.StockQuantity,
            product.IsActive,
            product.ProductCategories
                .OrderBy(x => x.Category.Name)
                .Select(x => new CategorySummaryResponse(x.CategoryId, x.Category.Name))
                .ToArray(),
            product.CreatedAtUtc,
            product.UpdatedAtUtc);

    public static CategoryResponse ToResponse(this Category category) =>
        new(
            category.Id,
            category.Name,
            category.Description,
            category.ProductCategories.Count,
            category.ProductCategories
                .OrderBy(x => x.Product.Name)
                .Select(x => new ProductSummaryResponse(
                    x.ProductId,
                    x.Product.Sku,
                    x.Product.Name,
                    x.Product.Price,
                    x.Product.IsActive))
                .ToArray(),
            category.CreatedAtUtc,
            category.UpdatedAtUtc);

    public static CustomerResponse ToResponse(this Customer customer) =>
        new(
            customer.Id,
            customer.FirstName,
            customer.LastName,
            $"{customer.FirstName} {customer.LastName}",
            customer.Email,
            customer.Phone,
            customer.Addresses
                .OrderByDescending(x => x.IsDefault)
                .ThenBy(x => x.Label)
                .Select(x => x.ToResponse())
                .ToArray(),
            customer.CreatedAtUtc,
            customer.UpdatedAtUtc);

    public static AddressResponse ToResponse(this Address address) =>
        new(
            address.Id,
            address.Label,
            address.Line1,
            address.Line2,
            address.City,
            address.StateOrProvince,
            address.PostalCode,
            address.CountryCode,
            address.IsDefault);

    public static OrderResponse ToResponse(this Order order) =>
        new(
            order.Id,
            order.OrderNumber,
            order.CustomerId,
            $"{order.Customer.FirstName} {order.Customer.LastName}",
            order.OrderedAtUtc,
            order.Status,
            order.TotalAmount,
            order.Items
                .OrderBy(x => x.Id)
                .Select(x => new OrderItemResponse(
                    x.Id,
                    x.ProductId,
                    x.Product.Sku,
                    x.Product.Name,
                    x.Quantity,
                    x.UnitPrice,
                    x.LineTotal))
                .ToArray(),
            order.CreatedAtUtc,
            order.UpdatedAtUtc);
}
