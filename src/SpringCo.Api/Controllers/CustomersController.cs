using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SpringCo.Api.Auth;
using SpringCo.Application.DTOs;
using SpringCo.Application.Interfaces;

namespace SpringCo.Api.Controllers;

[ApiVersion("1.0")]
[ApiKey]
public sealed class CustomersController : BaseApiController
{
    private readonly ICustomerService _service;
    public CustomersController(ICustomerService service) => _service = service;

    [HttpPost]
    public async Task<IActionResult> Create(CreateCustomerRequest request, CancellationToken ct)
        => FromResult(await _service.CreateAsync(request, ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
        => FromResult(await _service.GetAsync(id, ct));

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateCustomerRequest request, CancellationToken ct)
        => FromResult(await _service.UpdateAsync(id, request, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
        => FromResult(await _service.DeleteAsync(id, ct));

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] CustomerFilter filter, CancellationToken ct)
        => Ok(new { success = true, data = await _service.ListAsync(filter, ct) });
}
