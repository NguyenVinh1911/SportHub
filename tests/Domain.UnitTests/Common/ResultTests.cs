using FluentAssertions;
using SportHub.Domain.Common;

namespace SportHub.Domain.UnitTests.Common;

public sealed class ResultTests
{
    [Fact]
    public void Success_WithValue_SetsIsSuccessAndReturnsValue()
    {
        Result<int> result = Result.Success(42);

        result.IsSuccess.Should().BeTrue();
        result.IsFailure.Should().BeFalse();
        result.Value.Should().Be(42);
        result.Error.Should().Be(Error.None);
    }

    [Fact]
    public void Failure_AccessingValue_ThrowsInvalidOperationException()
    {
        Result<int> result = Result.Failure<int>(Error.NotFound("item.not_found", "Không tìm thấy"));

        Action act = () => _ = result.Value;

        act.Should().Throw<InvalidOperationException>();
        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.NotFound);
    }
}
