using SpringCo.Domain.Enums;
using SpringCo.Domain.Interfaces;

namespace SpringCo.Infrastructure.Services;


public sealed class AccountNumberGenerator : IAccountNumberGenerator
{
    private readonly IAccountRepository _accounts;

    public AccountNumberGenerator(IAccountRepository accounts) => _accounts = accounts;

    public async Task<string> GenerateAsync(AccountType type, CancellationToken ct = default)
    {
        var prefix = type switch
        {
            AccountType.Flex => "10",
            AccountType.Deluxe => "20",
            AccountType.Viva => "30",
            AccountType.Piggy => "40",
            AccountType.Supa => "50",
            _ => "90"
        };

        for (var i = 0; i < 5; i++)
        {
            var candidate = prefix + Random.Shared.NextInt64(10_000_000, 99_999_999).ToString();
            if (!await _accounts.AccountNumberExistsAsync(candidate, ct))
                return candidate;
        }
        throw new InvalidOperationException("Unable to allocate a unique account number.");
    }
}
