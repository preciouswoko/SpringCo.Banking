using FluentAssertions;
using SpringCo.Domain.Entities;
using SpringCo.Domain.Enums;
using SpringCo.Domain.Exceptions;
using Xunit;

namespace SpringCo.UnitTests;

public class AccountAggregateTests
{
    private static Account NewAccount(AccountType type = AccountType.Flex) =>
        new() { AccountNumber = "1012345678", AccountType = type, Status = AccountStatus.Active };

    [Fact]
    public void Credit_increases_balance()
    {
        var a = NewAccount();
        a.Credit(5000m);
        a.Balance.Should().Be(5000m);
    }

    [Fact]
    public void Debit_within_balance_succeeds()
    {
        var a = NewAccount();
        a.Credit(5000m);
        a.Debit(2000m);
        a.Balance.Should().Be(3000m);
    }

    [Fact]
    public void Debit_beyond_balance_throws_and_prevents_overdraft()
    {
        var a = NewAccount();
        a.Credit(1000m);
        var act = () => a.Debit(2000m);
        act.Should().Throw<InsufficientFundsException>();
        a.Balance.Should().Be(1000m); 
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-50)]
    public void NonPositive_amount_throws(decimal amount)
    {
        var a = NewAccount();
        var credit = () => a.Credit(amount);
        var debit = () => a.Debit(amount);
        credit.Should().Throw<InvalidAmountException>();
        debit.Should().Throw<InvalidAmountException>();
    }

    [Fact]
    public void Inactive_account_rejects_movement()
    {
        var a = NewAccount();
        a.Status = AccountStatus.Frozen;
        var act = () => a.Credit(100m);
        act.Should().Throw<InactiveAccountException>();
    }

    [Theory]
    [InlineData(AccountType.Flex, 0.025)]
    [InlineData(AccountType.Deluxe, 0.035)]
    [InlineData(AccountType.Viva, 0.060)]
    [InlineData(AccountType.Piggy, 0.092)]
    [InlineData(AccountType.Supa, 0.100)]
    public void Interest_rate_matches_product(AccountType type, decimal expected)
    {
        NewAccount(type).InterestRate.Should().Be(expected);
    }

    [Fact]
    public void QualifiesForInterest_requires_minimum_balance()
    {
        var a = NewAccount();
        a.Credit(19_999m);
        a.QualifiesForInterest().Should().BeFalse();
        a.Credit(1m); 
        a.QualifiesForInterest().Should().BeTrue();
    }
}
