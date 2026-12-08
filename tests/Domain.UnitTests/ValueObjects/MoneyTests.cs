using FluentAssertions;
using SportHub.Domain.Common;
using SportHub.Domain.ValueObjects;

namespace SportHub.Domain.UnitTests.ValueObjects;

public sealed class MoneyTests
{
    [Fact]
    public void Create_NegativeAmount_ReturnsValidationFailure()
    {
        Result<Money> result = Money.Create(-1000m);

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public void Create_ValidAmount_RoundsToTwoDecimals()
    {
        Result<Money> result = Money.Create(150000.126m);

        result.IsSuccess.Should().BeTrue();
        result.Value.Amount.Should().Be(150000.13m);
    }

    [Fact]
    public void Subtract_GreaterThanCurrent_ReturnsFailure()
    {
        Money baseAmount = Money.Create(50000m).Value;
        Money subtract = Money.Create(60000m).Value;

        Result<Money> result = baseAmount.Subtract(subtract);

        result.IsFailure.Should().BeTrue();
    }
}
