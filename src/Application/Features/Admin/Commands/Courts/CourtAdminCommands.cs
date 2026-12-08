using FluentValidation;
using MediatR;
using SportHub.Application.Common.Interfaces;
using SportHub.Application.Common.Messaging;
using SportHub.Application.Common.Security;
using SportHub.Domain.Common;
using SportHub.Domain.Entities;
using SportHub.Domain.Enums;

namespace SportHub.Application.Features.Admin.Commands.Courts;

[Authorize(Roles = "Admin")]
public sealed record CreateCourtCommand(
    Guid VenueId,
    string Name,
    SportType SportType,
    int SlotMinutes = 30,
    string? Description = null,
    decimal DefaultPricePerHour = 300000m) : ICommand<Result<Guid>>;

[Authorize(Roles = "Admin")]
public sealed record UpdateCourtCommand(
    Guid CourtId,
    string Name,
    SportType SportType,
    int SlotMinutes,
    string? Description,
    bool IsActive) : ICommand<Result>;

[Authorize(Roles = "Admin")]
public sealed record DeleteCourtCommand(Guid CourtId) : ICommand<Result>;

[Authorize(Roles = "Admin")]
public sealed record UpsertCourtScheduleCommand(
    Guid CourtId,
    DayOfWeek DayOfWeek,
    TimeOnly OpenTime,
    TimeOnly CloseTime,
    bool IsClosed) : ICommand<Result>;

[Authorize(Roles = "Admin")]
public sealed record AddPricingRuleCommand(
    Guid CourtId,
    DayType DayType,
    TimeOnly StartTime,
    TimeOnly EndTime,
    decimal PricePerHour) : ICommand<Result<Guid>>;

public sealed class CreateCourtCommandValidator : AbstractValidator<CreateCourtCommand>
{
    public CreateCourtCommandValidator()
    {
        RuleFor(x => x.VenueId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.SportType).IsInEnum();
        RuleFor(x => x.SlotMinutes).Must(m => m is 30 or 60);
        RuleFor(x => x.DefaultPricePerHour).GreaterThanOrEqualTo(0m);
    }
}

public sealed class AddPricingRuleCommandValidator : AbstractValidator<AddPricingRuleCommand>
{
    public AddPricingRuleCommandValidator()
    {
        RuleFor(x => x.CourtId).NotEmpty();
        RuleFor(x => x.DayType).IsInEnum();
        RuleFor(x => x.StartTime).LessThan(x => x.EndTime);
        RuleFor(x => x.PricePerHour).GreaterThanOrEqualTo(0m);
    }
}

public sealed class CourtAdminCommandHandler(
    IAdminCatalogRepository repository,
    IApplicationDbContext dbContext)
    : IRequestHandler<CreateCourtCommand, Result<Guid>>,
      IRequestHandler<UpdateCourtCommand, Result>,
      IRequestHandler<DeleteCourtCommand, Result>,
      IRequestHandler<UpsertCourtScheduleCommand, Result>,
      IRequestHandler<AddPricingRuleCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateCourtCommand request, CancellationToken cancellationToken)
    {
        Venue? venue = await repository.GetVenueByIdAsync(request.VenueId, cancellationToken);
        if (venue is null)
        {
            return Result.Failure<Guid>(Error.NotFound("venue.not_found", "Không tìm thấy cụm sân."));
        }

        Result<Court> courtResult = venue.AddCourt(
            request.Name,
            request.SportType,
            request.SlotMinutes,
            request.Description);

        if (courtResult.IsFailure)
        {
            return Result.Failure<Guid>(courtResult.Error);
        }

        Court court = courtResult.Value;
        foreach (DayOfWeek day in Enum.GetValues<DayOfWeek>())
        {
            court.SetOperatingSchedule(day, new TimeOnly(6, 0), new TimeOnly(22, 0));
        }

        court.AddPricingRule(DayType.Weekday, new TimeOnly(6, 0), new TimeOnly(22, 0), request.DefaultPricePerHour);
        court.AddPricingRule(DayType.Weekend, new TimeOnly(6, 0), new TimeOnly(22, 0), request.DefaultPricePerHour);

        await repository.AddCourtAsync(court, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success(court.Id);
    }

    public async Task<Result> Handle(UpdateCourtCommand request, CancellationToken cancellationToken)
    {
        Court? court = await repository.GetCourtByIdWithDetailsAsync(request.CourtId, cancellationToken);
        if (court is null)
        {
            return Result.Failure(Error.NotFound("court.not_found", "Không tìm thấy sân thể thao."));
        }

        Result result = court.Update(
            request.Name,
            request.SportType,
            request.SlotMinutes,
            request.Description,
            request.IsActive);

        if (result.IsFailure)
        {
            return result;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> Handle(DeleteCourtCommand request, CancellationToken cancellationToken)
    {
        Court? court = await repository.GetCourtByIdWithDetailsAsync(request.CourtId, cancellationToken);
        if (court is null)
        {
            return Result.Failure(Error.NotFound("court.not_found", "Không tìm thấy sân thể thao."));
        }

        repository.RemoveCourt(court);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> Handle(UpsertCourtScheduleCommand request, CancellationToken cancellationToken)
    {
        Court? court = await repository.GetCourtByIdWithDetailsAsync(request.CourtId, cancellationToken);
        if (court is null)
        {
            return Result.Failure(Error.NotFound("court.not_found", "Không tìm thấy sân thể thao."));
        }

        Result<OperatingSchedule> scheduleResult = court.SetOperatingSchedule(
            request.DayOfWeek,
            request.OpenTime,
            request.CloseTime,
            request.IsClosed);

        if (scheduleResult.IsFailure)
        {
            return scheduleResult;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result<Guid>> Handle(AddPricingRuleCommand request, CancellationToken cancellationToken)
    {
        Court? court = await repository.GetCourtByIdWithDetailsAsync(request.CourtId, cancellationToken);
        if (court is null)
        {
            return Result.Failure<Guid>(Error.NotFound("court.not_found", "Không tìm thấy sân thể thao."));
        }

        Result<PricingRule> ruleResult = court.AddPricingRule(
            request.DayType,
            request.StartTime,
            request.EndTime,
            request.PricePerHour);

        if (ruleResult.IsFailure)
        {
            return Result.Failure<Guid>(ruleResult.Error);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success(ruleResult.Value.Id);
    }
}
