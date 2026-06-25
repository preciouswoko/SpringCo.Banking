namespace SpringCo.Domain.Exceptions;


public abstract class DomainException : Exception
{
    public abstract string Code { get; }
    protected DomainException(string message) : base(message) { }
}

public sealed class InsufficientFundsException : DomainException
{
    public override string Code => "INSUFFICIENT_FUNDS";
    public InsufficientFundsException(string message = "Insufficient balance.") : base(message) { }
}

public sealed class AccountLimitExceededException : DomainException
{
    public override string Code => "ACCOUNT_LIMIT_EXCEEDED";
    public AccountLimitExceededException(string message = "A customer cannot own more than 5 accounts.")
        : base(message) { }
}

public sealed class InactiveAccountException : DomainException
{
    public override string Code => "ACCOUNT_INACTIVE";
    public InactiveAccountException(string message = "Account is not active.") : base(message) { }
}

public sealed class InvalidAmountException : DomainException
{
    public override string Code => "INVALID_AMOUNT";
    public InvalidAmountException(string message = "Amount must be greater than zero.") : base(message) { }
}

public sealed class SameAccountTransferException : DomainException
{
    public override string Code => "SAME_ACCOUNT_TRANSFER";
    public SameAccountTransferException(string message = "Cannot transfer to the same account.") : base(message) { }
}

public sealed class CrossOwnerTransferException : DomainException
{
    public override string Code => "CROSS_OWNER_TRANSFER";
    public CrossOwnerTransferException(string message = "Transfers are only allowed between a customer's own accounts.")
        : base(message) { }
}

public sealed class EntityNotFoundException : DomainException
{
    public override string Code => "NOT_FOUND";
    public EntityNotFoundException(string entity, object key)
        : base($"{entity} '{key}' was not found.") { }
}
