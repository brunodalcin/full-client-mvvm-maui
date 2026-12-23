using ClientHub.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ClientHub.Api.Data;

public sealed class ClientHubDbContext(DbContextOptions<ClientHubDbContext> options)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options)
{
    public const string UniqueEmailIndex = "ux_clients_email";

    /// <summary>Shadow property backed by PostgreSQL's xmin, used for optimistic concurrency.</summary>
    public const string VersionProperty = "Version";

    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Interaction> Interactions => Set<Interaction>();
    public DbSet<FollowUp> FollowUps => Set<FollowUp>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>(user =>
        {
            user.ToTable("users");
            user.Property(u => u.DisplayName).HasMaxLength(100);
        });
        builder.Entity<IdentityRole<Guid>>().ToTable("roles");
        builder.Entity<IdentityUserRole<Guid>>().ToTable("user_roles");
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("user_claims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("user_logins");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("user_tokens");
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("role_claims");

        builder.Entity<RefreshToken>(token =>
        {
            token.ToTable("refresh_tokens");
            token.HasKey(t => t.TokenHash);
            token.Property(t => t.TokenHash).HasMaxLength(64);
            token.HasIndex(t => t.FamilyId);
            token.HasOne<AppUser>().WithMany().HasForeignKey(t => t.UserId);
        });

        builder.Entity<Client>(client =>
        {
            client.ToTable("clients");
            // Ids are created by the domain. Without this, EF would take a new child for an existing row.
            client.Property(c => c.Id).ValueGeneratedNever();
            client.Property(c => c.FirstName).HasMaxLength(ClientDetails.MaxNameLength);
            client.Property(c => c.LastName).HasMaxLength(ClientDetails.MaxNameLength);
            client.Property(c => c.Email).HasMaxLength(ClientDetails.MaxEmailLength);
            client.Property(c => c.Phone).HasMaxLength(ClientDetails.MaxPhoneLength);
            client.Property(c => c.Address).HasMaxLength(ClientDetails.MaxAddressLength);
            client.Property(c => c.Status).HasConversion<string>().HasMaxLength(20);
            client.Property<uint>(VersionProperty).IsRowVersion();

            // Archiving frees the email for a new client.
            client.HasIndex(c => c.Email).IsUnique().HasFilter("archived_at IS NULL").HasDatabaseName(UniqueEmailIndex);
            client.HasQueryFilter(c => c.ArchivedAt == null);

            client.HasMany(c => c.Interactions).WithOne().HasForeignKey(i => i.ClientId);
            client.HasMany(c => c.FollowUps).WithOne().HasForeignKey(f => f.ClientId);
        });

        builder.Entity<Interaction>(interaction =>
        {
            interaction.ToTable("interactions");
            interaction.Property(i => i.Id).ValueGeneratedNever();
            interaction.Property(i => i.Type).HasConversion<string>().HasMaxLength(20);
            interaction.Property(i => i.Summary).HasMaxLength(Interaction.MaxSummaryLength);
            interaction.HasIndex(i => new { i.ClientId, i.OccurredAt });
            interaction.HasIndex(i => i.OccurredAt);
            interaction.HasOne<AppUser>().WithMany().HasForeignKey(i => i.AuthorId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<FollowUp>(followUp =>
        {
            followUp.ToTable("follow_ups");
            followUp.Property(f => f.Id).ValueGeneratedNever();
            followUp.Property(f => f.Title).HasMaxLength(FollowUp.MaxTitleLength);
            followUp.Property(f => f.Status).HasConversion<string>().HasMaxLength(20);
            // Completing and cancelling the same follow-up at once must not both succeed.
            followUp.Property<uint>(VersionProperty).IsRowVersion();
            followUp.HasIndex(f => new { f.Status, f.DueOn });
            followUp.HasOne<AppUser>().WithMany().HasForeignKey(f => f.AssigneeId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
