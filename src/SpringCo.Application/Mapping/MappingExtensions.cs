using SpringCo.Application.DTOs;
using SpringCo.Domain.Entities;

namespace SpringCo.Application.Mapping;

public static class MappingExtensions
{
    public static AccountResponse ToResponse(this Account a) => new(
        a.Id, a.AccountNumber, a.AccountType, a.Status, a.Balance, a.CustomerId, a.CreatedDate);

    public static CustomerResponse ToResponse(this Customer c) => new(
        c.Id, c.FirstName, c.LastName, c.Email, c.PhoneNumber, c.IsActive, c.CreatedDate,
        c.Accounts.Select(a => a.ToResponse()).ToList());

    public static TransactionResponse ToResponse(this Transaction t) => new(
        t.Id, t.Reference, t.Type, t.Status, t.Amount, t.BalanceAfter, t.AccountId,
        t.CounterpartyAccountId, t.Narration, t.CreatedDate);
}
