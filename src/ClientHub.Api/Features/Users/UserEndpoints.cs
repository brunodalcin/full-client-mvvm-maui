using ClientHub.Api.Data;
using ClientHub.Contracts;
using Microsoft.EntityFrameworkCore;

namespace ClientHub.Api.Features.Users;

public static class UserEndpoints
{
    /// <summary>The people a follow-up can be assigned to.</summary>
    public static void MapUsers(this IEndpointRouteBuilder app) =>
        app.MapGet("/users", (ClientHubDbContext db, CancellationToken cancellationToken) =>
                db.Users
                    .OrderBy(user => user.DisplayName)
                    .Select(user => new UserSummary(user.Id, user.DisplayName))
                    .ToListAsync(cancellationToken))
            .WithTags("Users");
}
