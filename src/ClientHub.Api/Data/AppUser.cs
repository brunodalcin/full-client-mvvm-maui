using Microsoft.AspNetCore.Identity;

namespace ClientHub.Api.Data;

public sealed class AppUser : IdentityUser<Guid>
{
    public required string DisplayName { get; set; }
}
