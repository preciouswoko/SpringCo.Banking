using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using SpringCo.Application.DTOs;
using SpringCo.Application.Services;
using SpringCo.Domain.Entities;
using SpringCo.Domain.Enums;
using SpringCo.Domain.Exceptions;
using Xunit;

namespace SpringCo.UnitTests;


public class TransactionServiceTests
{
    private static (TestUnitOfWork uow, Customer cust, Account a, Account b) Seed()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var db = new TestDbContext(options);

        var cust = new Customer { FirstName = "Ada", LastName = "Lovelace",
            Email = "ada@x.com", PhoneNumber = "08000000000" };
        var a = new Account { AccountNumber = "1011111111", AccountType = AccountType.Flex,
            CustomerId = cust.Id, Status = AccountStatus.Active };
        var b = new Account { AccountNumber = "1022222222", AccountType = AccountType.Supa,
            CustomerId = cust.Id, Status = AccountStatus.Active };
        a.Credit(50_000m);

        db.AddRange(cust, a, b);
        db.SaveChanges();
        return (new TestUnitOfWork(db), cust, a, b);
    }

    private static TransactionService Service(TestUnitOfWork uow) =>
        new(uow, new InMemoryIdempotencyStore(), new FakeCurrentUser(),
            NullLogger<TransactionService>.Instance);

    [Fact]
    public async Task Fund_credits_account()
    {
        var (uow, _, a, _) = Seed();
        var svc = Service(uow);
        var result = await svc.FundAsync(new FundRequest(a.Id, 10_000m, "deposit"), "k1");
        result.Success.Should().BeTrue();
        result.Data!.BalanceAfter.Should().Be(60_000m);
    }

    [Fact]
    public async Task Withdraw_beyond_balance_fails()
    {
        var (uow, _, a, _) = Seed();
        var svc = Service(uow);
        var act = async () => await svc.WithdrawAsync(new WithdrawRequest(a.Id, 999_999m, null), "k2");
        await act.Should().ThrowAsync<InsufficientFundsException>();
    }

    [Fact]
    public async Task Transfer_between_own_accounts_moves_money()
    {
        var (uow, _, a, b) = Seed();
        var svc = Service(uow);
        var result = await svc.TransferAsync(new TransferRequest(a.Id, b.Id, 20_000m, "move"), "k3");
        result.Success.Should().BeTrue();

        var fresh = Service(uow);
        var hist = await fresh.GetHistoryAsync(new TransactionFilter { AccountId = b.Id, Page = 1, PageSize = 10 });
        hist.Items.Should().Contain(t => t.Type == TransactionType.TransferIn && t.Amount == 20_000m);
    }

    [Fact]
    public async Task Duplicate_idempotency_key_processes_once()
    {
        var (uow, _, a, _) = Seed();
        var store = new InMemoryIdempotencyStore();
        var svc = new TransactionService(uow, store, new FakeCurrentUser(),
            NullLogger<TransactionService>.Instance);

        var first = await svc.FundAsync(new FundRequest(a.Id, 5_000m, null), "same-key");
        var second = await svc.FundAsync(new FundRequest(a.Id, 5_000m, null), "same-key");

        first.Data!.Reference.Should().Be(second.Data!.Reference);
        var account = await uow.Accounts.GetByIdAsync(a.Id);
        account!.Balance.Should().Be(55_000m); 
    }
}
