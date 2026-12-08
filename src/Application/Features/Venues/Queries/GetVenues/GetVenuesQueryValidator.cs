using FluentValidation;

namespace SportHub.Application.Features.Venues.Queries.GetVenues;

public sealed class GetVenuesQueryValidator : AbstractValidator<GetVenuesQuery>
{
    public GetVenuesQueryValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1)
            .WithErrorCode("pagination.page.invalid")
            .WithMessage("Số trang phải lớn hơn hoặc bằng 1.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 50)
            .WithErrorCode("pagination.page_size.invalid")
            .WithMessage("Kích thước trang phải từ 1 đến 50.");
    }
}
