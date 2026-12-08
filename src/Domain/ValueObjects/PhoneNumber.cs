using System.Text.RegularExpressions;
using SportHub.Domain.Common;

namespace SportHub.Domain.ValueObjects;

/// <summary>
/// Validated Vietnamese/international phone number value object.
/// </summary>
public sealed partial record PhoneNumber
{
    private PhoneNumber(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static Result<PhoneNumber> Create(string? rawPhone)
    {
        if (string.IsNullOrWhiteSpace(rawPhone))
        {
            return Result.Failure<PhoneNumber>(
                Error.Validation("phone.required", "Số điện thoại không được để trống."));
        }

        string normalized = rawPhone.Trim().Replace(" ", string.Empty).Replace("-", string.Empty);
        if (!PhoneRegex().IsMatch(normalized))
        {
            return Result.Failure<PhoneNumber>(
                Error.Validation("phone.invalid", "Số điện thoại không đúng định dạng."));
        }

        return Result.Success(new PhoneNumber(normalized));
    }

    public string Masked()
    {
        if (Value.Length <= 6)
        {
            return new string('*', Value.Length);
        }

        return $"{Value[..3]}***{Value[^3..]}";
    }

    [GeneratedRegex(@"^(?:\+84|0)[0-9]{8,10}$", RegexOptions.Compiled)]
    private static partial Regex PhoneRegex();
}
