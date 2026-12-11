namespace FinancialPlatform.Domain.Exceptions;

public class ConcurrencyConflictException : DomainException
{
    public ConcurrencyConflictException(string message = "The record was modified by another request. Please retry.")
        : base(message) { }
}
