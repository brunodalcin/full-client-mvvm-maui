using ClientHub.Api.Infrastructure;
using ClientHub.Domain;
using Dto = ClientHub.Contracts;

namespace ClientHub.Api.Features.Clients;

/// <summary>Translates between the domain and the public contract, which are free to change separately.</summary>
internal static class ClientMapping
{
    public static ClientDetails ToDetails(this Dto.SaveClientRequest request, BusinessClock clock) =>
        ClientDetails.TryCreate(
            request.FirstName, request.LastName, request.Email, request.Phone, request.BirthDate, request.Address,
            clock.Today, out var errors)
        ?? throw new DomainValidationException(errors);

    public static Dto.ClientStatus ToDto(this ClientStatus status) => status switch
    {
        ClientStatus.Lead => Dto.ClientStatus.Lead,
        ClientStatus.Active => Dto.ClientStatus.Active,
        ClientStatus.Inactive => Dto.ClientStatus.Inactive,
        _ => throw new ArgumentOutOfRangeException(nameof(status)),
    };

    public static ClientStatus ToDomain(this Dto.ClientStatus status) => status switch
    {
        Dto.ClientStatus.Lead => ClientStatus.Lead,
        Dto.ClientStatus.Active => ClientStatus.Active,
        Dto.ClientStatus.Inactive => ClientStatus.Inactive,
        _ => throw new DomainValidationException([new("Status", "Status is not valid.")]),
    };

    public static Dto.InteractionType ToDto(this InteractionType type) => type switch
    {
        InteractionType.Call => Dto.InteractionType.Call,
        InteractionType.Email => Dto.InteractionType.Email,
        InteractionType.Meeting => Dto.InteractionType.Meeting,
        InteractionType.Note => Dto.InteractionType.Note,
        _ => throw new ArgumentOutOfRangeException(nameof(type)),
    };

    public static InteractionType ToDomain(this Dto.InteractionType type) => type switch
    {
        Dto.InteractionType.Call => InteractionType.Call,
        Dto.InteractionType.Email => InteractionType.Email,
        Dto.InteractionType.Meeting => InteractionType.Meeting,
        Dto.InteractionType.Note => InteractionType.Note,
        _ => throw new DomainValidationException([new("Type", "Type is not valid.")]),
    };

    public static Dto.FollowUpState ToState(this FollowUp followUp, DateOnly today) => followUp.Status switch
    {
        FollowUpStatus.Pending when followUp.IsOverdue(today) => Dto.FollowUpState.Overdue,
        FollowUpStatus.Pending => Dto.FollowUpState.Pending,
        FollowUpStatus.Completed => Dto.FollowUpState.Completed,
        FollowUpStatus.Cancelled => Dto.FollowUpState.Cancelled,
        _ => throw new ArgumentOutOfRangeException(nameof(followUp)),
    };

    public static int AgeOn(this DateOnly birthDate, DateOnly today)
    {
        var age = today.Year - birthDate.Year;
        return birthDate.AddYears(age) > today ? age - 1 : age;
    }
}
