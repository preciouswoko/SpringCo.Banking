namespace SpringCo.Application.DTOs;

public record InterestResultDto(
    Guid AccountId, string AccountNumber, decimal PrincipalBalance,
    decimal AnnualRate, decimal InterestAmount, DateTime PeriodStart, DateTime PeriodEnd);
