using SpringCo.Domain.Common;
using SpringCo.Domain.Enums;
using SpringCo.Domain.Exceptions;

namespace SpringCo.Domain.Entities;


public class Account : AuditableEntity
{
    private const decimal MinimumInterestBalance = 20_000m;

    public string AccountNumber { get; set; } = null!;
    public AccountType AccountType { get; set; }
    public AccountStatus Status { get; set; } = AccountStatus.Active;

    /// <summary>Money. Always decimal(18,2). Never float/double.</summary>
    public decimal Balance { get; private set; }

    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();

    private void EnsureActive()
    {
        if (Status != AccountStatus.Active)
            throw new InactiveAccountException();
    }

    private static void EnsurePositive(decimal amount)
    {
        if (amount <= 0m) throw new InvalidAmountException();
    }

    public void Credit(decimal amount)
    {
        EnsurePositive(amount);
        EnsureActive();
        Balance = decimal.Round(Balance + amount, 2, MidpointRounding.ToEven);
    }

    public void Debit(decimal amount)
    {
        EnsurePositive(amount);
        EnsureActive();
        if (Balance - amount < 0m)
            throw new InsufficientFundsException();
        Balance = decimal.Round(Balance - amount, 2, MidpointRounding.ToEven);
    }

    public bool QualifiesForInterest() =>
        Status == AccountStatus.Active && Balance >= MinimumInterestBalance;

    public static decimal RateFor(AccountType type) => type switch
    {
        AccountType.Flex => 0.025m,
        AccountType.Deluxe => 0.035m,
        AccountType.Viva => 0.060m,
        AccountType.Piggy => 0.092m,
        AccountType.Supa => 0.100m,
        _ => 0m
    };

    public decimal InterestRate => RateFor(AccountType);

}
