using SpringCo.Application.Common;
using SpringCo.Domain.Enums;

namespace SpringCo.Application.DTOs;

public record CreateAccountRequest(Guid CustomerId, AccountType AccountType);

public record AccountResponse(
    Guid Id, string AccountNumber, AccountType AccountType,
    AccountStatus Status, decimal Balance, Guid CustomerId, DateTime CreatedDate);

public class AccountFilter : PageQuery
{
    public AccountType? AccountType { get; set; }
    public Guid? CustomerId { get; set; }
}
