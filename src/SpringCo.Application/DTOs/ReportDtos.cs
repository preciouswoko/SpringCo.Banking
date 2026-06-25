using SpringCo.Domain.Enums;

namespace SpringCo.Application.DTOs;

public record CustomersByAccountTypeRow(AccountType AccountType, int CustomerCount);
public record AccountsByCustomerRow(Guid CustomerId, string CustomerName, int AccountCount, decimal TotalBalance);
public record ZeroBalanceCustomerRow(Guid CustomerId, string CustomerName, string Email);
public record CustomerRelationshipSummary(
    Guid CustomerId, string CustomerName, int AccountCount, decimal TotalBalance, decimal TotalInterestEarned);
public record AccountRelationshipSummary(
    Guid AccountId, string AccountNumber, AccountType Type, decimal Balance, int TransactionCount);
