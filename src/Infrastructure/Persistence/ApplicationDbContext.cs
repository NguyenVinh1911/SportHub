using MediatR;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SportHub.Application.Common.Events;
using SportHub.Application.Common.Interfaces;
using SportHub.Domain.Common;
using SportHub.Domain.Entities;
using SportHub.Infrastructure.Identity;

namespace SportHub.Infrastructure.Persistence;

/// <summary>
/// Primary EF Core DbContext for SportHub combining Identity and domain persistence.
/// </summary>
public sealed class ApplicationDbContext(
    DbContextOptions<ApplicationDbContext> options,
    IPublisher? publisher = null)
    : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>(options), IApplicationDbContext
{
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<Venue> Venues => Set<Venue>();

    public DbSet<Court> Courts => Set<Court>();

    public DbSet<OperatingSchedule> OperatingSchedules => Set<OperatingSchedule>();

    public DbSet<PricingRule> PricingRules => Set<PricingRule>();

    public DbSet<CourtMaintenanceBlock> CourtMaintenanceBlocks => Set<CourtMaintenanceBlock>();

    public DbSet<AddOnService> AddOnServices => Set<AddOnService>();

    public DbSet<Booking> Bookings => Set<Booking>();

    public DbSet<BookingSlot> BookingSlots => Set<BookingSlot>();

    public DbSet<BookingServiceItem> BookingServiceItems => Set<BookingServiceItem>();

    public DbSet<BookingChangeRequest> BookingChangeRequests => Set<BookingChangeRequest>();

    public DbSet<BookingStatusHistory> BookingStatusHistories => Set<BookingStatusHistory>();

    public DbSet<Promotion> Promotions => Set<Promotion>();

    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        int result = await base.SaveChangesAsync(cancellationToken);

        if (publisher is not null)
        {
            await DispatchDomainEventsAsync(cancellationToken);
        }

        return result;
    }

    private async Task DispatchDomainEventsAsync(CancellationToken cancellationToken)
    {
        List<BaseEntity> entitiesWithEvents = ChangeTracker.Entries<BaseEntity>()
            .Select(e => e.Entity)
            .Where(e => e.DomainEvents.Count > 0)
            .ToList();

        if (entitiesWithEvents.Count == 0)
        {
            return;
        }

        List<IDomainEvent> events = entitiesWithEvents
            .SelectMany(e => e.DomainEvents)
            .ToList();

        foreach (BaseEntity entity in entitiesWithEvents)
        {
            entity.ClearDomainEvents();
        }

        foreach (IDomainEvent domainEvent in events)
        {
            Type notificationType = typeof(DomainEventNotification<>).MakeGenericType(domainEvent.GetType());
            object notification = Activator.CreateInstance(notificationType, domainEvent)!;
            await publisher!.Publish(notification, cancellationToken);
        }
    }

    public async Task<IAppTransaction> BeginTransactionAsync(CancellationToken cancellationToken)
    {
        if (!Database.IsRelational() || Database.CurrentTransaction is not null)
        {
            return new NoOpAppTransaction();
        }

        IDbContextTransaction transaction = await Database.BeginTransactionAsync(cancellationToken);
        return new EfAppTransaction(transaction);
    }

    private sealed class EfAppTransaction(IDbContextTransaction inner) : IAppTransaction
    {
        public Task CommitAsync(CancellationToken cancellationToken) =>
            inner.CommitAsync(cancellationToken);

        public Task RollbackAsync(CancellationToken cancellationToken) =>
            inner.RollbackAsync(cancellationToken);

        public ValueTask DisposeAsync() => inner.DisposeAsync();
    }

    private sealed class NoOpAppTransaction : IAppTransaction
    {
        public Task CommitAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public Task RollbackAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
