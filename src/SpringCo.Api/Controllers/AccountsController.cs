using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SpringCo.Api.Auth;
using SpringCo.Application.DTOs;
using SpringCo.Application.Interfaces;
using SpringCo.Application.Services;

namespace SpringCo.Api.Controllers;

[ApiVersion("1.0")]
[ApiKey]
public sealed class AccountsController : BaseApiController
{
    private readonly IAccountService _service;
    public AccountsController(IAccountService service) => _service = service;

    [HttpPost]
    public async Task<IActionResult> Create(CreateAccountRequest request, CancellationToken ct)
        => FromResult(await _service.CreateAsync(request, ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
        => FromResult(await _service.GetAsync(id, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
        => FromResult(await _service.DeleteAsync(id, ct));

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] AccountFilter filter, CancellationToken ct)
        => Ok(new { success = true, data = await _service.ListAsync(filter, ct) });

    [HttpGet("types")]
    [ProducesResponseType(typeof(AccountTypeCatalog), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAccountTypes(CancellationToken ct)
        => FromResult(await _service.GetAccountTypesAsync(ct));
}
