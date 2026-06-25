using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SpringCo.Api.Auth;
using SpringCo.Api.Filters;
using SpringCo.Application.DTOs;
using SpringCo.Application.Interfaces;

namespace SpringCo.Api.Controllers;

[ApiVersion("1.0")]
[ApiKey]
public sealed class TransactionsController : BaseApiController
{
    private readonly ITransactionService _service;
    public TransactionsController(ITransactionService service) => _service = service;

    private string Key => HttpContext.Items["IdempotencyKey"]!.ToString()!;

    [HttpPost("fund")]
    [RequireIdempotencyKey]
    public async Task<IActionResult> Fund(FundRequest request, CancellationToken ct)
        => FromResult(await _service.FundAsync(request, Key, ct));

    [HttpPost("withdraw")]
    [RequireIdempotencyKey]
    public async Task<IActionResult> Withdraw(WithdrawRequest request, CancellationToken ct)
        => FromResult(await _service.WithdrawAsync(request, Key, ct));

    [HttpPost("transfer")]
    [RequireIdempotencyKey]
    public async Task<IActionResult> Transfer(TransferRequest request, CancellationToken ct)
        => FromResult(await _service.TransferAsync(request, Key, ct));

    [HttpGet("history")]
    public async Task<IActionResult> History([FromQuery] TransactionFilter filter, CancellationToken ct)
        => Ok(new { success = true, data = await _service.GetHistoryAsync(filter, ct) });
}
