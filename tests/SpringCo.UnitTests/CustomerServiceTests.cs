using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using SpringCo.Application.DTOs;
using SpringCo.Application.Services;
using SpringCo.Domain.Enums;
using Xunit;

namespace SpringCo.UnitTests;

public class CustomerServiceTests
{
    private static (CustomerService svc, TestUnitOfWork uow) Build()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var uow = new TestUnitOfWork(new TestDbContext(options));
        var svc = new CustomerService(uow, new FakeAccountNumberGenerator(),
            new FakeCurrentUser(), new NoOpCacheService(), NullLogger<CustomerService>.Instance);
        return (svc, uow);
    }

    [Fact]
    public async Task Create_customer_auto_creates_FLEX_account()
    {
        var (svc, _) = Build();
        var result = await svc.CreateAsync(new CreateCustomerRequest(
            "Grace", "Hopper", "grace@x.com", "08011112222", null));
        result.Success.Should().BeTrue();
        result.Data!.Accounts.Should().ContainSingle()
            .Which.AccountType.Should().Be(AccountType.Flex);
    }

    [Fact]
    public async Task Duplicate_email_is_rejected()
    {
        var (svc, _) = Build();
        await svc.CreateAsync(new CreateCustomerRequest("A", "B", "dup@x.com", "08000000001", null));
        var second = await svc.CreateAsync(new CreateCustomerRequest("C", "D", "dup@x.com", "08000000002", null));
        second.Success.Should().BeFalse();
        second.Code.Should().Be("EMAIL_TAKEN");
    }
}

public class AccountServiceTests
{
    [Fact]
    public async Task Cannot_exceed_five_accounts()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var uow = new TestUnitOfWork(new TestDbContext(options));
        var customerSvc = new CustomerService(uow, new FakeAccountNumberGenerator(),
            new FakeCurrentUser(), new NoOpCacheService(), NullLogger<CustomerService>.Instance);
        var created = await customerSvc.CreateAsync(new CreateCustomerRequest(
            "Max", "Out", "max@x.com", "08099998888", null));
        var customerId = created.Data!.Id;

        var accountSvc = new AccountService(uow, new FakeAccountNumberGenerator(),
            new FakeCurrentUser(), new NoOpCacheService());

        for (var i = 0; i < 4; i++)
            await accountSvc.CreateAsync(new CreateAccountRequest(customerId, AccountType.Deluxe));

        var act = async () => await accountSvc.CreateAsync(
            new CreateAccountRequest(customerId, AccountType.Viva));
        await act.Should().ThrowAsync<SpringCo.Domain.Exceptions.AccountLimitExceededException>();
    }
}