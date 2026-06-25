using SpringCo.Application.Common;

namespace SpringCo.Application.DTOs;

public record CreateCustomerRequest(
    string FirstName, string LastName, string Email, string PhoneNumber, string? Bvn);

public record UpdateCustomerRequest(
    string FirstName, string LastName, string PhoneNumber);

public record CustomerResponse(
    Guid Id, string FirstName, string LastName, string Email,
    string PhoneNumber, bool IsActive, DateTime CreatedDate,
    IReadOnlyList<AccountResponse> Accounts);

public class CustomerFilter : PageQuery
{
    public string? Email { get; set; }
    public bool? IsActive { get; set; }
}
