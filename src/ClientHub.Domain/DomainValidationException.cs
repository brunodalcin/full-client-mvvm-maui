namespace ClientHub.Domain;

/// <summary>Input that can be fixed by editing a field, as opposed to a rule that refuses the operation.</summary>
public sealed class DomainValidationException(IReadOnlyList<FieldError> errors) : Exception("Some fields are invalid.")
{
    public IReadOnlyList<FieldError> Errors { get; } = errors;

    internal static string RequireText(string? value, string field, int maxLength)
    {
        var text = value?.Trim() ?? string.Empty;
        if (text.Length == 0)
            throw new DomainValidationException([new(field, $"{field} is required.")]);
        if (text.Length > maxLength)
            throw new DomainValidationException([new(field, $"{field} cannot be longer than {maxLength} characters.")]);
        return text;
    }
}
