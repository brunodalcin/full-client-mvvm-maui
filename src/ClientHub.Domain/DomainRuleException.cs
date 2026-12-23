namespace ClientHub.Domain;

/// <summary>A business rule refused the operation. <see cref="Code"/> is stable; the message is for people.</summary>
public sealed class DomainRuleException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
