//using FluentAssertions;
//using Microsoft.Extensions.DependencyInjection;
//using SpringCo.Application.DTOs;
//using SpringCo.Application.Interfaces;
//using Xunit;

//namespace SpringCo.IntegrationTests;

//[Collection("integration")]
//public class MoneyMovementTests : IClassFixture<BankingApiFactory>
//{
//    private readonly BankingApiFactory _factory;
//    public MoneyMovementTests(BankingApiFactory factory) => _factory = factory;

//    [Fact]
//    public async Task Concurrent_withdrawals_never_overdraw()
//    {
//        using var scope = _factory.Services.CreateScope();
//        var customers = scope.ServiceProvider.GetRequiredService<ICustomerService>();
//        var accounts = scope.ServiceProvider.GetRequiredService<IAccountService>();
//        var txns = scope.ServiceProvider.GetRequiredService<ITransactionService>();

//        var customer = (await customers.CreateAsync(new CreateCustomerRequest(
//            "Race", "Condition", $"race{Guid.NewGuid():N}@x.com",
//            $"080{Random.Shared.Next(10000000, 99999999)}", null))).Data!;
//        var accountId = customer.Accounts[0].Id;

//        await txns.FundAsync(new FundRequest(accountId, 10_000m, "seed"), Guid.NewGuid().ToString());

//        var tasks = Enumerable.Range(0, 20).Select(_ =>
//            Task.Run(async () =>
//            {
//                try
//                {
//                    await txns.WithdrawAsync(new WithdrawRequest(accountId, 1_000m, null),
//                        Guid.NewGuid().ToString());
//                    return true;
//                }
//                catch { return false; }
//            }));

//        var results = await Task.WhenAll(tasks);
//        results.Count(ok => ok).Should().Be(10); 

//        var final = (await accounts.GetAsync(accountId)).Data!;
//        final.Balance.Should().Be(0m);
//        final.Balance.Should().BeGreaterThanOrEqualTo(0m); 
//    }
//}
