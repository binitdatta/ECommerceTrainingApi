using ECommerceTrainingApi.Contracts.Common;
using ECommerceTrainingApi.Contracts.Customers;

namespace ECommerceTrainingApi.Services;

public interface ICustomerService
{
    Task<PagedResponse<CustomerResponse>> GetAsync(CustomerQueryParameters query, CancellationToken cancellationToken);
    Task<CustomerResponse> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<CustomerResponse> CreateAsync(CreateCustomerRequest request, CancellationToken cancellationToken);
    Task<CustomerResponse> UpdateAsync(int id, UpdateCustomerRequest request, CancellationToken cancellationToken);
    Task<AddressResponse> AddAddressAsync(int customerId, CreateAddressRequest request, CancellationToken cancellationToken);
    Task DeleteAddressAsync(int customerId, int addressId, CancellationToken cancellationToken);
    Task DeleteAsync(int id, CancellationToken cancellationToken);
}
