using FluentValidation;

namespace SportHub.Application.Features.Courts.Queries.GetCourts;

public sealed class GetCourtsQueryValidator : AbstractValidator<GetCourtsQuery>
{
    public GetCourtsQueryValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1)
            .WithErrorCode("pagination.page.invalid")
            .WithMessage("Số trang phải lớn hơn hoặc bằng 1.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 50)
            .WithErrorCode("pagination.page_size.invalid")
            .WithMessage("Kích thước trang phải từ 1 đến 50.");

        RuleFor(x => x.SportType)
            .IsInEnum()
            .When(x => x.SportType.HasValue)
            .WithErrorCode("court.sport_type.invalid")
            .WithMessage("Loại môn thể thao không hợp lệ.");

        RuleFor(x => x)
            .Must(x => !x.FromTime.HasValue || !x.ToTime.HasValue || x.FromTime.Value < x.ToTime.Value)
            .WithName("fromTime")
            .WithErrorCode("court.time_filter.invalid")
            .WithMessage("Giờ bắt đầu phải nhỏ hơn giờ kết thúc.");
    }
}
