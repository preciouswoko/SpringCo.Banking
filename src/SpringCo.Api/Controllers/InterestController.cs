using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SpringCo.Api.Auth;
using SpringCo.Application.Interfaces;

namespace SpringCo.Api.Controllers;

[ApiVersion("1.0")]
[ApiKey]
public sealed class InterestController : BaseApiController
{
    private readonly IInterestService _service;
    public InterestController(IInterestService service) => _service = service;

    [HttpPost("calculate")]
    public async Task<IActionResult> CalculateAll(CancellationToken ct)
        => FromResult(await _service.CalculateAllAsync(ct));

    [HttpPost("calculate/customer/{customerId:guid}")]
    public async Task<IActionResult> CalculateByCustomer(Guid customerId, CancellationToken ct)
        => FromResult(await _service.CalculateForCustomerAsync(customerId, ct));

    [HttpPost("calculate/account/{accountId:guid}")]
    public async Task<IActionResult> CalculateByAccount(Guid accountId, CancellationToken ct)
        => FromResult(await _service.CalculateForAccountAsync(accountId, ct));
}
