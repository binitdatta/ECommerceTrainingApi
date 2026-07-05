using ECommerceTrainingApi.Contracts.Common;
using ECommerceTrainingApi.Contracts.Customers;
using ECommerceTrainingApi.Contracts.Orders;
using ECommerceTrainingApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace ECommerceTrainingApi.Controllers;

[ApiController]
[Route("api/v1/customers")]
[Produces("application/json")]
public sealed class CustomersController(
    ICustomerService customerService,
    IOrderService orderService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<CustomerResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<CustomerResponse>>> GetAll(
        [FromQuery] CustomerQueryParameters query,
        CancellationToken cancellationToken)
    {
        return Ok(await customerService.GetAsync(query, cancellationToken));
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(CustomerResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerResponse>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        return Ok(await customerService.GetByIdAsync(id, cancellationToken));
    }

    /// <summary>Returns the one-to-many order collection for a customer.</summary>
    [HttpGet("{id:int}/orders")]
    [ProducesResponseType(typeof(PagedResponse<OrderResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<OrderResponse>>> GetOrders(
        int id,
        [FromQuery] OrderQueryParameters query,
        CancellationToken cancellationToken)
    {
        await customerService.GetByIdAsync(id, cancellationToken);
        query.CustomerId = id;
        return Ok(await orderService.GetAsync(query, cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType(typeof(CustomerResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<CustomerResponse>> Create(
        CreateCustomerRequest request,
        CancellationToken cancellationToken)
    {
        var created = await customerService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(CustomerResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<CustomerResponse>> Update(
        int id,
        UpdateCustomerRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await customerService.UpdateAsync(id, request, cancellationToken));
    }

    /// <summary>Adds an address to the customer's one-to-many address collection.</summary>
    [HttpPost("{id:int}/addresses")]
    [ProducesResponseType(typeof(AddressResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<AddressResponse>> AddAddress(
        int id,
        CreateAddressRequest request,
        CancellationToken cancellationToken)
    {
        var created = await customerService.AddAddressAsync(id, request, cancellationToken);
        return Created($"/api/v1/customers/{id}", created);
    }

    [HttpDelete("{customerId:int}/addresses/{addressId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAddress(
        int customerId,
        int addressId,
        CancellationToken cancellationToken)
    {
        await customerService.DeleteAddressAsync(customerId, addressId, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await customerService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
