using ClientHub.Domain;

namespace ClientHub.Domain.Tests;

public class ClientDetailsTests
{
    private static readonly DateOnly Today = new(2026, 6, 15);

    private static (ClientDetails? Details, IReadOnlyList<FieldError> Errors) Create(
        string? firstName = "Maria",
        string? lastName = "Silva",
        string? email = "maria@example.com",
        string? phone = null,
        string? birthDate = "1990-01-31",
        string? address = "Rua A, 10")
    {
        var details = ClientDetails.TryCreate(
            firstName, lastName, email, phone,
            birthDate is null ? null : DateOnly.Parse(birthDate), address, Today, out var errors);
        return (details, errors);
    }

    [Theory]
    [InlineData("José")]
    [InlineData("O'Brien")]
    [InlineData("O’Brien")]
    [InlineData("Ana-Maria")]
    [InlineData("Łukasz")]
    [InlineData("John Jr.")]
    [InlineData("李")]
    public void Accepts_real_names(string name) => Assert.NotNull(Create(firstName: name).Details);

    [Theory]
    [InlineData("Maria1")]
    [InlineData("×÷")]
    [InlineData("-Maria")]
    [InlineData("<b>")]
    [InlineData("Maria\nSilva")]
    public void Rejects_names_that_are_not_names(string name)
    {
        var (details, errors) = Create(firstName: name);

        Assert.Null(details);
        Assert.Equal("FirstName", Assert.Single(errors).Field);
    }

    [Fact]
    public void Reports_every_invalid_field_at_once()
    {
        var (_, errors) = Create("", " ", "nope", "123", null, null);

        Assert.Equal(
            ["Address", "BirthDate", "Email", "FirstName", "LastName", "Phone"],
            errors.Select(e => e.Field).Order());
    }

    [Theory]
    [InlineData("maria")]
    [InlineData("maria@localhost")]
    [InlineData("Maria <maria@example.com>")]
    [InlineData("a@b@example.com")]
    public void Rejects_invalid_emails(string email) => Assert.Equal("Email", Assert.Single(Create(email: email).Errors).Field);

    [Fact]
    public void Trims_text_and_lowercases_email()
    {
        var (details, _) = Create(firstName: "  Maria ", email: " Maria@Example.COM ", phone: " ");

        Assert.Equal("Maria", details!.FirstName);
        Assert.Equal("maria@example.com", details.Email);
        Assert.Null(details.Phone);
    }

    [Theory]
    [InlineData("2026-06-15", true)]
    [InlineData("2026-06-16", false)]
    [InlineData("1906-06-15", true)]
    [InlineData("1906-06-14", false)]
    public void Birth_date_must_be_plausible(string birthDate, bool valid) =>
        Assert.Equal(valid, Create(birthDate: birthDate).Details is not null);
}
