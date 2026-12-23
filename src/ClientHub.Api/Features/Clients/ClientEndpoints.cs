using System.Security.Claims;
using ClientHub.Api.Auth;
using ClientHub.Api.Data;
using ClientHub.Api.Infrastructure;
using ClientHub.Contracts;
using ClientHub.Domain;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using ClientStatus = ClientHub.Contracts.ClientStatus;

namespace ClientHub.Api.Features.Clients;

public static class ClientEndpoints
{
    private const int MaxPageSize = 100;
    private const int MaxInteractionsShown = 100;

    public static void MapClients(this IEndpointRouteBuilder app)
    {
        var clients = app.MapGroup("/clients").WithTags("Clients");

        clients.MapGet("/", List);
        clients.MapGet("/{id:guid}", Get);
        clients.MapPost("/", Create);
        clients.MapPut("/{id:guid}", Update);
        clients.MapPut("/{id:guid}/status", ChangeStatus);
        clients.MapDelete("/{id:guid}", Archive)
            .RequireAuthorization(Roles.Admin)
            .WithSummary("Archives the client. Nothing is erased.");
        clients.MapPost("/{id:guid}/interactions", LogInteraction);
        clients.MapPost("/{id:guid}/follow-ups", ScheduleFollowUp);
    }

    private static async Task<Page<ClientSummary>> List(
        ClientHubDbContext db,
        string? search,
        ClientStatus? status,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        page = Math.Clamp(page, 1, 100_000);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var query = db.Clients.AsNoTracking();

        if (status is not null)
        {
            var wanted = status.Value.ToDomain();
            query = query.Where(client => client.Status == wanted);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{EscapeLike(search.Trim())}%";
            query = query.Where(client =>
                EF.Functions.ILike(client.FirstName + " " + client.LastName, pattern, "\\") ||
                EF.Functions.ILike(client.Email, pattern, "\\"));
        }

        var total = await query.CountAsync(cancellationToken);
        var clients = await query
            .OrderBy(client => client.FirstName).ThenBy(client => client.LastName).ThenBy(client => client.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(client => new { client.Id, client.FirstName, client.LastName, client.Email, client.Phone, client.Status })
            .ToListAsync(cancellationToken);

        var items = clients
            .Select(c => new ClientSummary(c.Id, $"{c.FirstName} {c.LastName}", c.Email, c.Phone, c.Status.ToDto()))
            .ToList();
        return new(items, page, pageSize, total);
    }

    private static async Task<Results<Ok<ClientResponse>, NotFound>> Get(
        Guid id, ClientHubDbContext db, BusinessClock clock, CancellationToken cancellationToken)
    {
        var found = await db.Clients.AsNoTracking()
            .Where(client => client.Id == id)
            .Select(client => new { Client = client, Version = EF.Property<uint>(client, ClientHubDbContext.VersionProperty) })
            .FirstOrDefaultAsync(cancellationToken);
        if (found is null)
            return TypedResults.NotFound();

        var interactions = await (
            from interaction in db.Interactions.AsNoTracking()
            join author in db.Users on interaction.AuthorId equals author.Id
            where interaction.ClientId == id
            orderby interaction.OccurredAt descending
            select new { Interaction = interaction, author.DisplayName })
            .Take(MaxInteractionsShown)
            .ToListAsync(cancellationToken);

        var followUps = await (
            from followUp in db.FollowUps.AsNoTracking()
            join assignee in db.Users on followUp.AssigneeId equals assignee.Id
            where followUp.ClientId == id
            orderby followUp.DueOn descending
            select new { FollowUp = followUp, assignee.DisplayName })
            .ToListAsync(cancellationToken);

        var client = found.Client;
        return TypedResults.Ok(new ClientResponse(
            client.Id, client.FirstName, client.LastName, client.Email, client.Phone,
            client.BirthDate, client.BirthDate.AgeOn(clock.Today), client.Address,
            client.Status.ToDto(), client.CreatedAt, found.Version,
            [.. interactions.Select(i => new InteractionResponse(
                i.Interaction.Id, i.Interaction.Type.ToDto(), i.Interaction.Summary, i.DisplayName, i.Interaction.OccurredAt))],
            [.. followUps.Select(f => new FollowUpResponse(
                f.FollowUp.Id, f.FollowUp.Title, f.FollowUp.DueOn, f.DisplayName,
                f.FollowUp.ToState(clock.Today), f.FollowUp.CompletedAt))]));
    }

    private static async Task<Created<CreatedResponse>> Create(
        SaveClientRequest request, ClientHubDbContext db, BusinessClock clock, CancellationToken cancellationToken)
    {
        var client = new Client(request.ToDetails(clock), clock.Now);
        db.Clients.Add(client);
        await db.SaveChangesAsync(cancellationToken);
        return TypedResults.Created($"/clients/{client.Id}", new CreatedResponse(client.Id));
    }

    private static async Task<Results<NoContent, NotFound>> Update(
        Guid id, SaveClientRequest request, ClientHubDbContext db, BusinessClock clock, CancellationToken cancellationToken)
    {
        if (request.Version is not { } version)
            throw new DomainValidationException([new(nameof(request.Version), "Version is required when updating.")]);

        var details = request.ToDetails(clock);
        var client = await db.Clients.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (client is null)
            return TypedResults.NotFound();

        db.Entry(client).Property(ClientHubDbContext.VersionProperty).OriginalValue = version;
        client.UpdateDetails(details);
        await db.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, NotFound>> ChangeStatus(
        Guid id, ChangeStatusRequest request, ClientHubDbContext db, CancellationToken cancellationToken)
    {
        var client = await FindWithFollowUps(db, id, cancellationToken);
        if (client is null)
            return TypedResults.NotFound();

        client.ChangeStatus(request.Status.ToDomain());
        await db.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, NotFound>> Archive(
        Guid id, ClientHubDbContext db, BusinessClock clock, CancellationToken cancellationToken)
    {
        var client = await FindWithFollowUps(db, id, cancellationToken);
        if (client is null)
            return TypedResults.NotFound();

        client.Archive(clock.Now);
        await db.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }

    private static async Task<Results<Created<CreatedResponse>, NotFound>> LogInteraction(
        Guid id, LogInteractionRequest request, ClaimsPrincipal user,
        ClientHubDbContext db, BusinessClock clock, CancellationToken cancellationToken)
    {
        var client = await db.Clients.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (client is null)
            return TypedResults.NotFound();

        var interaction = client.LogInteraction(request.Type.ToDomain(), request.Summary, user.UserId(), clock.Now);
        await db.SaveChangesAsync(cancellationToken);
        return TypedResults.Created($"/clients/{id}", new CreatedResponse(interaction.Id));
    }

    private static async Task<Results<Created<CreatedResponse>, NotFound>> ScheduleFollowUp(
        Guid id, ScheduleFollowUpRequest request,
        ClientHubDbContext db, BusinessClock clock, CancellationToken cancellationToken)
    {
        var client = await db.Clients.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (client is null)
            return TypedResults.NotFound();

        if (!await db.Users.AnyAsync(user => user.Id == request.AssigneeId, cancellationToken))
            throw new DomainValidationException([new(nameof(request.AssigneeId), "Choose who is responsible.")]);

        var followUp = client.ScheduleFollowUp(request.Title, request.DueOn, request.AssigneeId, clock.Today);
        await db.SaveChangesAsync(cancellationToken);
        return TypedResults.Created($"/clients/{id}", new CreatedResponse(followUp.Id));
    }

    private static Task<Client?> FindWithFollowUps(ClientHubDbContext db, Guid id, CancellationToken cancellationToken) =>
        db.Clients.Include(client => client.FollowUps).FirstOrDefaultAsync(client => client.Id == id, cancellationToken);

    private static string EscapeLike(string text) =>
        text.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
