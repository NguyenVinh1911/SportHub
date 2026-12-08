using FluentAssertions;
using SportHub.Application.Features.Courts.Queries.GetCourts;

namespace SportHub.Application.UnitTests.Features.Courts;

public sealed class GetCourtsQueryValidatorTests
{
    private readonly GetCourtsQueryValidator _validator = new();

    [Fact]
    public void Validate_FromTimeAfterToTime_HasError()
    {
        var query = new GetCourtsQuery(
            FromTime: new TimeOnly(20, 0),
            ToTime: new TimeOnly(18, 0));

        var result = _validator.Validate(query);

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void Validate_PageSizeExceedsMax_HasError()
    {
        var query = new GetCourtsQuery(Page: 1, PageSize: 51);

        var result = _validator.Validate(query);

        result.IsValid.Should().BeFalse();
    }
}
