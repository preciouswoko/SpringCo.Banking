using SpringCo.Domain.Enums;

namespace SpringCo.Domain.Interfaces;

public interface IAccountNumberGenerator
{
    Task<string> GenerateAsync(AccountType type, CancellationToken ct = default);
}
