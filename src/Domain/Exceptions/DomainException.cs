namespace SportHub.Domain.Exceptions;

/// <summary>
/// Base exception for domain invariant violations.
/// </summary>
public sealed class DomainException : Exception
{
    public DomainException(string code, string message) : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}
