using FluentValidation;

namespace SportHub.Application.Features.Courts.Queries.GetCourtAvailability;

public sealed class GetCourtAvailabilityQueryValidator : AbstractValidator<GetCourtAvailabilityQuery>
{
    public GetCourtAvailabilityQueryValidator()
    {
        RuleFor(x => x.CourtId)
            .NotEmpty()
            .WithErrorCode("court.id.required")
            .WithMessage("Mã sân không được để trống.");

        RuleFor(x => x.Date)
            .NotEqual(default(DateOnly))
            .WithErrorCode("availability.date.required")
            .WithMessage("Ngày xem lịch trống không hợp lệ.");
    }
}
