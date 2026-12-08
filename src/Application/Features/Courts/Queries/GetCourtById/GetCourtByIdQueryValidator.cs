using FluentValidation;

namespace SportHub.Application.Features.Courts.Queries.GetCourtById;

public sealed class GetCourtByIdQueryValidator : AbstractValidator<GetCourtByIdQuery>
{
    public GetCourtByIdQueryValidator()
    {
        RuleFor(x => x.CourtId)
            .NotEmpty()
            .WithErrorCode("court.id.required")
            .WithMessage("Mã sân không được để trống.");
    }
}
