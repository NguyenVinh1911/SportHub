using FluentAssertions;
using SportHub.Domain.Common;
using SportHub.Domain.ValueObjects;

namespace SportHub.Domain.UnitTests.ValueObjects;

public sealed class PhoneNumberTests
{
    [Theory]
    [InlineData("0909123456", "0909123456")]
    [InlineData("0909 123 456", "0909123456")]
    [InlineData("+84909123456", "+84909123456")]
    public void Create_ValidPhone_NormalizesAndSucceeds(string raw, string expected)
    {
        Result<PhoneNumber> result = PhoneNumber.Create(raw);

        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be(expected);
    }

    [Theory]
    [InlineData("")]
    [InlineData("12345")]
    [InlineData("abc")]
    public void Create_InvalidPhone_ReturnsValidationFailure(string raw)
    {
        Result<PhoneNumber> result = PhoneNumber.Create(raw);

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public void Masked_ValidPhone_HidesMiddleDigits()
    {
        PhoneNumber phone = PhoneNumber.Create("0909123456").Value;

        phone.Masked().Should().Be("090***456");
    }
}
