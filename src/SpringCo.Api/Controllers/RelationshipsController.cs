using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using SpringCo.Api.Auth;
using SpringCo.Application.Interfaces;
using SpringCo.Domain.Enums;

namespace SpringCo.Api.Controllers;


[ApiVersion("1.0")]
[ApiKey]

public sealed class RelationshipsController : BaseApiController
{
    private readonly IRelationshipService _service;
    public RelationshipsController(IRelationshipService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> All(CancellationToken ct)
        => Ok(new { success = true, data = await _service.GetAllRelationshipsAsync(ct) });

    [HttpGet("customers/by-account-type")]
    public async Task<IActionResult> CustomersByAccountType([FromQuery] AccountType accountType, CancellationToken ct)
        => Ok(new { success = true, data = await _service.GetCustomersByAccountTypeAsync(accountType, ct) });

    [HttpGet("customers/{customerId:guid}/accounts")]
    public async Task<IActionResult> AccountsForCustomer(Guid customerId, CancellationToken ct)
        => Ok(new { success = true, data = await _service.GetAccountsForCustomerAsync(customerId, ct) });

    [HttpGet("accounts/without-customer")]
    public async Task<IActionResult> AccountsWithoutCustomer(CancellationToken ct)
        => Ok(new { success = true, data = await _service.GetAccountsWithoutCustomerAsync(ct) });

    [HttpGet("customers/zero-balance")]
    public async Task<IActionResult> ZeroBalanceCustomers(CancellationToken ct)
        => Ok(new { success = true, data = await _service.GetZeroBalanceCustomersAsync(ct) });
}