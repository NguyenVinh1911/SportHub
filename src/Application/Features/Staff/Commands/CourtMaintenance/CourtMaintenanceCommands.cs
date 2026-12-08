using FluentValidation;
using MediatR;
using SportHub.Application.Common.Interfaces;
using SportHub.Application.Common.Messaging;
using SportHub.Application.Common.Security;
using SportHub.Application.Features.Bookings;
using SportHub.Domain.Common;
using SportHub.Domain.Entities;
using SportHub.Domain.Enums;

namespace SportHub.Application.Features.Staff.Commands.CourtMaintenance;

public sealed record MaintenanceActionResponse(
    Guid CourtId,
    Guid? MaintenanceBlockId,
    IReadOnlyList<AffectedBookingDto> AffectedBookings);

[Authorize(Roles = "Staff,Admin")]
public sealed record CreateMaintenanceBlockCommand(
    Guid CourtId,
    DateTimeOffset StartAtUtc,
    DateTimeOffset EndAtUtc,
    string Reason,
    bool AutoCancelAffectedBookings = false) : ICommand<Result<MaintenanceActionResponse>>;

[Authorize(Roles = "Staff,Admin")]
public sealed record UpdateCourtStatusCommand(
    Guid CourtId,
    CourtStatus Status) : ICommand<Result<MaintenanceActionResponse>>;

public sealed class CreateMaintenanceBlockCommandValidator : AbstractValidator<CreateMaintenanceBlockCommand>
{
    public CreateMaintenanceBlockCommandValidator()
    {
        RuleFor(x => x.CourtId).NotEmpty();
        RuleFor(x => x.StartAtUtc).LessThan(x => x.EndAtUtc);
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(300);
    }
}

public sealed class CourtMaintenanceCommandHandler(
    IBookingRepository bookingRepository,
    IApplicationDbContext dbContext,
    IIdentityService identityService,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
    : IRequestHandler<CreateMaintenanceBlockCommand, Result<MaintenanceActionResponse>>,
      IRequestHandler<UpdateCourtStatusCommand, Result<MaintenanceActionResponse>>
{
    public async Task<Result<MaintenanceActionResponse>> Handle(
        CreateMaintenanceBlockCommand request,
        CancellationToken cancellationToken)
    {
        Court? court = await bookingRepository.GetCourtForBookingAsync(request.CourtId, cancellationToken);
        if (court is null)
        {
            return Result.Failure<MaintenanceActionResponse>(
                Error.NotFound("court.not_found", "Không tìm thấy sân thể thao."));
        }

        Result<CourtMaintenanceBlock> blockResult = court.AddMaintenanceBlock(
            request.StartAtUtc,
            request.EndAtUtc,
            request.Reason);

        if (blockResult.IsFailure)
        {
            return Result.Failure<MaintenanceActionResponse>(blockResult.Error);
        }

        IReadOnlyList<Booking> affected = await bookingRepository.GetAffectedActiveBookingsAsync(
            court.Id,
            onOrAfterDate: null,
            request.StartAtUtc,
            request.EndAtUtc,
            cancellationToken);

        List<AffectedBookingDto> affectedDtos = await BuildAffectedDtosAsync(affected, cancellationToken);

        if (request.AutoCancelAffectedBookings)
        {
            string actorId = currentUser.UserId?.ToString() ?? "staff";
            DateTimeOffset utcNow = timeProvider.GetUtcNow();
            foreach (Booking booking in affected)
            {
                booking.ForceCancelForMaintenance(actorId, utcNow, request.Reason);
                PaymentTransaction? tx = await bookingRepository.GetLatestPaymentByBookingIdAsync(booking.Id, cancellationToken);
                if (tx is not null && tx.Status == PaymentStatus.Succeeded)
                {
                    tx.MarkRefunded("Hoàn 100% do bảo trì sân");
                }
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(new MaintenanceActionResponse(
            court.Id,
            blockResult.Value.Id,
            affectedDtos));
    }

    public async Task<Result<MaintenanceActionResponse>> Handle(
        UpdateCourtStatusCommand request,
        CancellationToken cancellationToken)
    {
        Court? court = await bookingRepository.GetCourtForBookingAsync(request.CourtId, cancellationToken);
        if (court is null)
        {
            return Result.Failure<MaintenanceActionResponse>(
                Error.NotFound("court.not_found", "Không tìm thấy sân thể thao."));
        }

        court.SetStatus(request.Status);

        List<AffectedBookingDto> affectedDtos = [];
        if (request.Status == CourtStatus.Maintenance)
        {
            DateOnly today = DateOnly.FromDateTime(timeProvider.GetUtcNow().AddHours(7).DateTime);
            IReadOnlyList<Booking> affected = await bookingRepository.GetAffectedActiveBookingsAsync(
                court.Id,
                onOrAfterDate: today,
                windowStartUtc: null,
                windowEndUtc: null,
                cancellationToken);

            affectedDtos = await BuildAffectedDtosAsync(affected, cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(new MaintenanceActionResponse(court.Id, null, affectedDtos));
    }

    private async Task<List<AffectedBookingDto>> BuildAffectedDtosAsync(
        IReadOnlyList<Booking> bookings,
        CancellationToken cancellationToken)
    {
        var list = new List<AffectedBookingDto>(bookings.Count);
        foreach (Booking b in bookings)
        {
            var userResult = await identityService.GetUserByIdAsync(b.CustomerId, cancellationToken);
            string name = userResult.IsSuccess ? userResult.Value.FullName : "Khách hàng";
            string phone = userResult.IsSuccess ? MaskPhone(userResult.Value.PhoneNumber) : "***";

            list.Add(new AffectedBookingDto(
                b.Id,
                b.BookingCode,
                name,
                phone,
                b.SlotDate,
                b.StartTime,
                b.EndTime,
                b.Status));
        }

        return list;
    }

    private static string MaskPhone(string phone) =>
        phone.Length <= 6 ? "***" : $"{phone[..3]}***{phone[^3..]}";
}
