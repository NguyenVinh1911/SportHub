using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SportHub.Application.Common.Interfaces;
using SportHub.Domain.Entities;

namespace SportHub.Infrastructure.Payments;

/// <summary>
/// Periodically expires PendingPayment online bookings past their 15-minute hold and releases their slots.
/// </summary>
public sealed class ExpiredBookingCleanupService(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<ExpiredBookingCleanupService> logger) : BackgroundService
{
    private static readonly TimeSpan SweepInterval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(SweepInterval);
        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await ReleaseExpiredBookingsAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error while cleaning up expired online bookings.");
            }
        }
    }

    public async Task<int> ReleaseExpiredBookingsAsync(CancellationToken cancellationToken)
    {
        using IServiceScope scope = scopeFactory.CreateScope();
        IBookingRepository bookingRepository = scope.ServiceProvider.GetRequiredService<IBookingRepository>();
        IApplicationDbContext dbContext = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();

        DateTimeOffset utcNow = timeProvider.GetUtcNow();
        IReadOnlyList<Booking> expiredBookings =
            await bookingRepository.GetExpiredPendingBookingsAsync(utcNow, batchSize: 50, cancellationToken);

        if (expiredBookings.Count == 0)
        {
            return 0;
        }

        foreach (Booking booking in expiredBookings)
        {
            booking.MarkExpired(utcNow);

            PaymentTransaction? tx = await bookingRepository.GetLatestPaymentByBookingIdAsync(booking.Id, cancellationToken);
            tx?.MarkFailed("Quá thời gian giữ chỗ 15 phút");

            if (booking.PromotionId.HasValue)
            {
                Promotion? promo = await bookingRepository.GetPromotionByIdAsync(booking.PromotionId.Value, cancellationToken);
                promo?.ReleaseUsage();
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Released {Count} expired pending bookings.", expiredBookings.Count);
        return expiredBookings.Count;
    }
}
