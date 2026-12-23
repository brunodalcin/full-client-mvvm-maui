using System.Net.Mail;
using System.Text.RegularExpressions;

namespace ClientHub.Domain;

/// <summary>
/// Who a client is. An instance can only be obtained through <see cref="TryCreate"/>, so holding one means
/// the data is already normalised and valid, whether it came from the form or from an import file.
/// </summary>
public sealed partial record ClientDetails
{
    public const int MaxNameLength = 100;
    public const int MaxEmailLength = 254;
    public const int MaxPhoneLength = 30;
    public const int MaxAddressLength = 300;
    public const int MaxAgeInYears = 120;

    private ClientDetails(string firstName, string lastName, string email, string? phone, DateOnly birthDate, string address)
    {
        FirstName = firstName;
        LastName = lastName;
        Email = email;
        Phone = phone;
        BirthDate = birthDate;
        Address = address;
    }

    public string FirstName { get; }
    public string LastName { get; }
    public string Email { get; }
    public string? Phone { get; }
    public DateOnly BirthDate { get; }
    public string Address { get; }

    /// <summary>Returns the details, or null with every problem found (never just the first one).</summary>
    public static ClientDetails? TryCreate(
        string? firstName,
        string? lastName,
        string? email,
        string? phone,
        DateOnly? birthDate,
        string? address,
        DateOnly today,
        out IReadOnlyList<FieldError> errors)
    {
        var found = new List<FieldError>();

        var validFirstName = Name(firstName, nameof(FirstName), "First name", found);
        var validLastName = Name(lastName, nameof(LastName), "Last name", found);
        var validEmail = NormaliseEmail(email, found);
        var validPhone = NormalisePhone(phone, found);
        var validAddress = Text(address, nameof(Address), "Address", MaxAddressLength, found);

        if (birthDate is null)
            found.Add(new(nameof(BirthDate), "Birth date is required."));
        else if (birthDate > today)
            found.Add(new(nameof(BirthDate), "Birth date cannot be in the future."));
        else if (birthDate < today.AddYears(-MaxAgeInYears))
            found.Add(new(nameof(BirthDate), $"Birth date cannot be more than {MaxAgeInYears} years ago."));

        errors = found;
        return found.Count > 0
            ? null
            : new ClientDetails(validFirstName, validLastName, validEmail, validPhone, birthDate!.Value, validAddress);
    }

    private static string Text(string? value, string field, string label, int maxLength, List<FieldError> errors)
    {
        var text = value?.Trim() ?? string.Empty;
        if (text.Length == 0)
            errors.Add(new(field, $"{label} is required."));
        else if (text.Length > maxLength)
            errors.Add(new(field, $"{label} cannot be longer than {maxLength} characters."));
        return text;
    }

    private static string Name(string? value, string field, string label, List<FieldError> errors)
    {
        var errorsBefore = errors.Count;
        var text = Text(value, field, label, MaxNameLength, errors);
        if (errors.Count == errorsBefore && !NamePattern().IsMatch(text))
            errors.Add(new(field, $"{label} can only contain letters, spaces, hyphens, apostrophes and periods."));
        return text;
    }

    private static string NormaliseEmail(string? value, List<FieldError> errors)
    {
        var errorsBefore = errors.Count;
        var email = Text(value, nameof(Email), "Email", MaxEmailLength, errors).ToLowerInvariant();
        // MailAddress also accepts "Ana <ana@example.com>"; comparing the address back rules that out.
        var isAddress = MailAddress.TryCreate(email, out var parsed)
            && parsed.Address == email
            && parsed.Host.Contains('.');
        if (errors.Count == errorsBefore && !isAddress)
            errors.Add(new(nameof(Email), "Email is not a valid address."));
        return email;
    }

    private static string? NormalisePhone(string? value, List<FieldError> errors)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var phone = value.Trim();
        var digits = phone.Count(char.IsAsciiDigit);
        if (phone.Length > MaxPhoneLength || digits is < 8 or > 15 || !PhonePattern().IsMatch(phone))
            errors.Add(new(nameof(Phone), "Phone must have 8 to 15 digits, for example +55 11 91234-5678."));
        return phone;
    }

    // \p{L} and \p{M} cover any alphabet, so José, O'Brien, Ana-Maria and Łukasz are all accepted.
    [GeneratedRegex(@"^\p{L}[\p{L}\p{M} '’.\-]*\z")]
    private static partial Regex NamePattern();

    [GeneratedRegex(@"^\+?[0-9 ().\-]+\z")]
    private static partial Regex PhonePattern();
}
