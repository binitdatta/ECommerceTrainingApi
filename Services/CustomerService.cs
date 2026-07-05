using ECommerceTrainingApi.Contracts.Common;
using ECommerceTrainingApi.Contracts.Customers;
using ECommerceTrainingApi.Data;
using ECommerceTrainingApi.Domain.Entities;
using ECommerceTrainingApi.Infrastructure;
using ECommerceTrainingApi.Mappings;
using Microsoft.EntityFrameworkCore;

namespace ECommerceTrainingApi.Services;

public sealed class CustomerService(AppDbContext dbContext) : ICustomerService
{
    public async Task<PagedResponse<CustomerResponse>> GetAsync(
        CustomerQueryParameters query,
        CancellationToken cancellationToken)
    {
        IQueryable<Customer> customers = dbContext.Customers
            .AsNoTracking()
            .Include(x => x.Addresses);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLowerInvariant();
            customers = customers.Where(x =>
                x.FirstName.ToLower().Contains(search) ||
                x.LastName.ToLower().Contains(search) ||
                x.Email.ToLower().Contains(search));
        }

        customers = customers.OrderBy(x => x.LastName).ThenBy(x => x.FirstName);

        var totalCount = await customers.CountAsync(cancellationToken);
        var entities = await customers
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResponse<CustomerResponse>(
            entities.Select(x => x.ToResponse()).ToArray(),
            query.Page,
            query.PageSize,
            totalCount,
            totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)query.PageSize));
    }

    public async Task<CustomerResponse> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var customer = await LoadCustomerAsync(id, asTracking: false, cancellationToken);
        return customer.ToResponse();
    }

    public async Task<CustomerResponse> CreateAsync(
        CreateCustomerRequest request,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        await EnsureUniqueEmailAsync(normalizedEmail, null, cancellationToken);

        var customer = new Customer
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = normalizedEmail,
            Phone = NormalizeOptional(request.Phone)
        };

        dbContext.Customers.Add(customer);
        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(customer.Id, cancellationToken);
    }

    public async Task<CustomerResponse> UpdateAsync(
        int id,
        UpdateCustomerRequest request,
        CancellationToken cancellationToken)
    {
        var customer = await LoadCustomerAsync(id, asTracking: true, cancellationToken);
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        await EnsureUniqueEmailAsync(normalizedEmail, id, cancellationToken);

        customer.FirstName = request.FirstName.Trim();
        customer.LastName = request.LastName.Trim();
        customer.Email = normalizedEmail;
        customer.Phone = NormalizeOptional(request.Phone);
        customer.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<AddressResponse> AddAddressAsync(
        int customerId,
        CreateAddressRequest request,
        CancellationToken cancellationToken)
    {
        var customer = await LoadCustomerAsync(customerId, asTracking: true, cancellationToken);

        if (request.IsDefault)
        {
            foreach (var existingAddress in customer.Addresses)
            {
                existingAddress.IsDefault = false;
                existingAddress.UpdatedAtUtc = DateTimeOffset.UtcNow;
            }
        }

        var address = new Address
        {
            CustomerId = customerId,
            Label = request.Label.Trim(),
            Line1 = request.Line1.Trim(),
            Line2 = NormalizeOptional(request.Line2),
            City = request.City.Trim(),
            StateOrProvince = request.StateOrProvince.Trim(),
            PostalCode = request.PostalCode.Trim(),
            CountryCode = request.CountryCode.Trim().ToUpperInvariant(),
            IsDefault = request.IsDefault || customer.Addresses.Count == 0
        };

        customer.Addresses.Add(address);
        await dbContext.SaveChangesAsync(cancellationToken);
        return address.ToResponse();
    }

    public async Task DeleteAddressAsync(
        int customerId,
        int addressId,
        CancellationToken cancellationToken)
    {
        var customer = await LoadCustomerAsync(customerId, asTracking: true, cancellationToken);
        var address = customer.Addresses.SingleOrDefault(x => x.Id == addressId)
            ?? throw ApiException.NotFound(
                $"Address {addressId} was not found for customer {customerId}.");

        var wasDefault = address.IsDefault;
        dbContext.Addresses.Remove(address);

        if (wasDefault)
        {
            var replacement = customer.Addresses
                .Where(x => x.Id != addressId)
                .OrderBy(x => x.Id)
                .FirstOrDefault();

            if (replacement is not null)
            {
                replacement.IsDefault = true;
                replacement.UpdatedAtUtc = DateTimeOffset.UtcNow;
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var customer = await LoadCustomerAsync(id, asTracking: true, cancellationToken);
        var hasOrders = await dbContext.Orders.AnyAsync(x => x.CustomerId == id, cancellationToken);

        if (hasOrders)
        {
            throw ApiException.Conflict(
                "This customer has orders and cannot be deleted in this training application.");
        }

        dbContext.Customers.Remove(customer);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<Customer> LoadCustomerAsync(
        int id,
        bool asTracking,
        CancellationToken cancellationToken)
    {
        IQueryable<Customer> query = dbContext.Customers.Include(x => x.Addresses);
        if (!asTracking)
        {
            query = query.AsNoTracking();
        }

        return await query.SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw ApiException.NotFound($"Customer {id} was not found.");
    }

    private async Task EnsureUniqueEmailAsync(
        string email,
        int? excludedId,
        CancellationToken cancellationToken)
    {
        var exists = await dbContext.Customers.AnyAsync(
            x => x.Email == email && (!excludedId.HasValue || x.Id != excludedId.Value),
            cancellationToken);

        if (exists)
        {
            throw ApiException.Conflict($"A customer with email '{email}' already exists.");
        }
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
