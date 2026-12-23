using ClientHub.Api.Data;
using ClientHub.Api.Infrastructure;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace ClientHub.Api.Features.FollowUps;

public static class FollowUpEndpoints
{
    public static void MapFollowUps(this IEndpointRouteBuilder app) =>
        app.MapPost("/follow-ups/{id:guid}/complete", Complete).WithTags("Follow-ups");

    private static async Task<Results<NoContent, NotFound>> Complete(
        Guid id, ClientHubDbContext db, BusinessClock clock, CancellationToken cancellationToken)
    {
        var followUp = await db.FollowUps.FirstOrDefaultAsync(f => f.Id == id, cancellationToken);
        if (followUp is null)
            return TypedResults.NotFound();

        followUp.Complete(clock.Now);
        await db.SaveChangesAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}
