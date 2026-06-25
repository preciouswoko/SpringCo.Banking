using System.Text.Json;
using Microsoft.Extensions.Logging;
using SpringCo.Application.Common;
using SpringCo.Application.DTOs;
using SpringCo.Application.Interfaces;
using SpringCo.Application.Mapping;
using SpringCo.Domain.Entities;
using SpringCo.Domain.Enums;
using SpringCo.Domain.Exceptions;
using SpringCo.Domain.Interfaces;

namespace SpringCo.Application.Services;


public sealed class TransactionService : ITransactionService
{
    private readonly IUnitOfWork _uow;
    private readonly IIdempotencyStore _idempotency;
    private readonly ICurrentUser _user;
    private readonly ILogger<TransactionService> _logger;

    public TransactionService(
        IUnitOfWork uow,
        IIdempotencyStore idempotency,
        ICurrentUser user,
        ILogger<TransactionService> logger)
    {
        _uow = uow;
        _idempotency = idempotency;
        _user = user;
        _logger = logger;
    }

    public Task<Result<TransactionResponse>> FundAsync(FundRequest r, string key, CancellationToken ct = default)
        => RunIdempotent(key, r, async token =>
        {
            var account = await LockAsync(r.AccountId, token);
            account.Credit(r.Amount);
            var txn = Record(account, TransactionType.Fund, r.Amount, r.Narration, key);
            await Persist(account, txn, token);
            _logger.LogInformation("FUNDS_IN {Amount} -> {AccountId} ref {Ref}", r.Amount, account.Id, txn.Reference);
            return txn.ToResponse();
        }, ct);

    public Task<Result<TransactionResponse>> WithdrawAsync(WithdrawRequest r, string key, CancellationToken ct = default)
        => RunIdempotent(key, r, async token =>
        {
            var account = await LockAsync(r.AccountId, token);
            account.Debit(r.Amount); 
            var txn = Record(account, TransactionType.Withdrawal, r.Amount, r.Narration, key);
            await Persist(account, txn, token);
            _logger.LogInformation("FUNDS_OUT {Amount} <- {AccountId} ref {Ref}", r.Amount, account.Id, txn.Reference);
            return txn.ToResponse();
        }, ct);

    public Task<Result<TransactionResponse>> TransferAsync(TransferRequest r, string key, CancellationToken ct = default)
        => RunIdempotent(key, r, async token =>
        {
            if (r.FromAccountId == r.ToAccountId) throw new SameAccountTransferException();

            var first = r.FromAccountId.CompareTo(r.ToAccountId) < 0 ? r.FromAccountId : r.ToAccountId;
            var second = first == r.FromAccountId ? r.ToAccountId : r.FromAccountId;
            var a = await LockAsync(first, token);
            var b = await LockAsync(second, token);

            var from = a.Id == r.FromAccountId ? a : b;
            var to = a.Id == r.ToAccountId ? a : b;

            if (from.CustomerId != to.CustomerId) throw new CrossOwnerTransferException();

            from.Debit(r.Amount);
            to.Credit(r.Amount);

            var debit = Record(from, TransactionType.TransferOut, r.Amount, r.Narration, key, to.Id);
            var credit = Record(to, TransactionType.TransferIn, r.Amount, r.Narration, key, from.Id);

            _uow.Accounts.Update(from);
            _uow.Accounts.Update(to);
            await _uow.Transactions.AddAsync(debit, token);
            await _uow.Transactions.AddAsync(credit, token);
            await _uow.SaveChangesAsync(token);

            _logger.LogInformation("TRANSFER {Amount} {From}->{To} ref {Ref}",
                r.Amount, from.Id, to.Id, debit.Reference);
            return debit.ToResponse();
        }, ct);

    public async Task<PagedResult<TransactionResponse>> GetHistoryAsync(TransactionFilter filter, CancellationToken ct = default)
    {
        var items = await _uow.Transactions.GetHistoryAsync(filter.AccountId, filter.Page, filter.PageSize, ct);
        var total = await _uow.Transactions.CountAsync(t => t.AccountId == filter.AccountId, ct);
        return new PagedResult<TransactionResponse>
        {
            Items = items.Select(t => t.ToResponse()).ToList(),
            Page = filter.Page,
            PageSize = filter.PageSize,
            TotalCount = total
        };
    }

    //  helpers 

    private async Task<Account> LockAsync(Guid id, CancellationToken ct)
    {
        var account = await _uow.Accounts.GetForUpdateAsync(id, ct)
            ?? throw new EntityNotFoundException(nameof(Account), id);
        if (account.Status != AccountStatus.Active) throw new InactiveAccountException();
        return account;
    }

    private Transaction Record(Account account, TransactionType type, decimal amount,
        string? narration, string key, Guid? counterparty = null) => new()
    {
        Reference = $"SC{DateTime.UtcNow:yyyyMMddHHmmssfff}{Random.Shared.Next(1000, 9999)}",
        Type = type,
        Status = TransactionStatus.Completed,
        Amount = amount,
        BalanceAfter = account.Balance,
        AccountId = account.Id,
        CounterpartyAccountId = counterparty,
        Narration = narration,
        IdempotencyKey = key,
        CreatedBy = _user.UserId
    };

    private async Task Persist(Account account, Transaction txn, CancellationToken ct)
    {
        _uow.Accounts.Update(account);
        await _uow.Transactions.AddAsync(txn, ct);
        await _uow.SaveChangesAsync(ct);
    }


    private async Task<Result<TransactionResponse>> RunIdempotent<TReq>(
        string key, TReq request, Func<CancellationToken, Task<TransactionResponse>> action, CancellationToken ct)
    {
        var existing = await _idempotency.GetAsync(key, ct);
        if (existing is not null)
        {
            _logger.LogInformation("Idempotent replay for key {Key}", key);
            var cached = JsonSerializer.Deserialize<TransactionResponse>(existing.ResponseBody)!;
            return Result<TransactionResponse>.Ok(cached, "Replayed from idempotency store.");
        }

        var response = await _uow.ExecuteInTransactionAsync(action, ct);

        await _idempotency.SaveAsync(new IdempotencyRecord
        {
            Key = key,
            RequestHash = Convert.ToHexString(
                System.Security.Cryptography.SHA256.HashData(
                    JsonSerializer.SerializeToUtf8Bytes(request))),
            StatusCode = 200,
            ResponseBody = JsonSerializer.Serialize(response),
            CreatedBy = _user.UserId
        }, ct);

        return Result<TransactionResponse>.Ok(response);
    }
}
