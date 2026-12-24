namespace OrderManagement.Domain;

/// <summary>Raised when a business rule is violated. Pure domain: no HTTP, no persistence concerns.</summary>
public class DomainException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

public abstract class Entity
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
}
