using Microsoft.EntityFrameworkCore;
using OpenDirectory.Application.Abstractions;
using OpenDirectory.Domain.Common;
using OpenDirectory.Domain.Entities;

namespace OpenDirectory.Infrastructure.Persistence;

public sealed partial class AppDbContext(DbContextOptions<AppDbContext> options, IClock? clock = null)
    : DbContext(options), IUnitOfWork
{
    public DbSet<User> Users => Set<User>();
    public DbSet<UserExternalLogin> UserExternalLogins => Set<UserExternalLogin>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Country> Countries => Set<Country>();
    public DbSet<Business> Businesses => Set<Business>();
    public DbSet<BusinessLike> BusinessLikes => Set<BusinessLike>();
    public DbSet<BusinessFavorite> BusinessFavorites => Set<BusinessFavorite>();
    public DbSet<BusinessRating> BusinessRatings => Set<BusinessRating>();
    public DbSet<BusinessClaim> BusinessClaims => Set<BusinessClaim>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<SupportMessage> SupportMessages => Set<SupportMessage>();
    public DbSet<SupportReply> SupportReplies => Set<SupportReply>();
    public DbSet<PageActivityLog> PageActivityLogs => Set<PageActivityLog>();
    public DbSet<BusinessReport> BusinessReports => Set<BusinessReport>();
    public DbSet<RatingReport> RatingReports => Set<RatingReport>();
    public DbSet<BannerEntry> BannerEntries => Set<BannerEntry>();

    private DateTime Now => clock?.UtcNow ?? DateTime.UtcNow;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Keep enum values stored as strings for consistency across providers.
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
            foreach (var property in entity.GetProperties())
                if (property.ClrType.IsEnum || Nullable.GetUnderlyingType(property.ClrType)?.IsEnum == true)
                    property.SetProviderClrType(typeof(string));
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        ApplyAuditFields();
        return SaveChangesWithConcurrencyHandlingAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ApplyAuditFields();
        try
        {
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new Domain.Exceptions.ConcurrencyConflictException();
        }
    }

    private async Task<int> SaveChangesWithConcurrencyHandlingAsync(bool accept, CancellationToken ct)
    {
        try
        {
            return await base.SaveChangesAsync(accept, ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new Domain.Exceptions.ConcurrencyConflictException();
        }
    }

    /// <summary>Stamps timestamps and increments the optimistic concurrency token of every modified row.</summary>
    private void ApplyAuditFields()
    {
        var now = Now;
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedAt = now;
                    entry.Entity.UpdatedAt = now;
                    entry.Entity.RowVersion = 1;
                    break;
                case EntityState.Modified:
                    if (entry.Entity is Business && IsEngagementCounterOnlyUpdate(entry))
                        break;

                    entry.Entity.UpdatedAt = now;
                    entry.Property(e => e.CreatedAt).IsModified = false;
                    entry.Property(e => e.RowVersion).CurrentValue = entry.Property(e => e.RowVersion).OriginalValue + 1;
                    break;
            }
        }
    }

    // IUnitOfWork
    Task IUnitOfWork.SaveChangesAsync(CancellationToken ct) => SaveChangesAsync(ct);

    public async Task ExecuteInTransactionAsync(Func<Task> work, CancellationToken ct = default)
    {
        // MongoDB operations are atomic at document level; this app currently writes one aggregate at a time.
        await work();
    }

    public void SetExpectedRowVersion<TEntity>(TEntity entity, int rowVersion) where TEntity : BaseEntity
    {
        var property = Entry(entity).Property(e => e.RowVersion);

        // Fast path: the row we just loaded is already newer than what the client saw.
        if (property.CurrentValue != rowVersion)
            throw new Domain.Exceptions.ConcurrencyConflictException();

        // Database-level guard: UPDATE ... WHERE row_version = <client version>. Forcing the token to be
        // "modified" guarantees the check (and a version bump) even if no other column changed.
        property.OriginalValue = rowVersion;
        property.IsModified = true;
    }

    private static bool IsEngagementCounterOnlyUpdate(Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry<BaseEntity> entry)
    {
        var allowed = new HashSet<string>(StringComparer.Ordinal)
        {
            nameof(Business.LikeCount),
            nameof(Business.FavoriteCount),
            nameof(Business.RatingCount),
            nameof(Business.RatingAvg)
        };

        return entry.Properties
            .Where(p => p.IsModified)
            .All(p => allowed.Contains(p.Metadata.Name));
    }

}
