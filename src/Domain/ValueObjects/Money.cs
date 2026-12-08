using SportHub.Domain.Common;

namespace SportHub.Domain.ValueObjects;

/// <summary>
/// Non-negative VND monetary amount with 2-decimal precision.
/// </summary>
public sealed record Money
{
    public static readonly Money Zero = new(0m);

    private Money(decimal amount)
    {
        Amount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
    }

    public decimal Amount { get; }

    public static Result<Money> Create(decimal amount)
    {
        if (amount < 0m)
        {
            return Result.Failure<Money>(
                Error.Validation("money.negative", "Số tiền không được âm."));
        }

        return Result.Success(new Money(amount));
    }

    public Money Add(Money other) => new(Amount + other.Amount);

    public Result<Money> Subtract(Money other)
    {
        if (other.Amount > Amount)
        {
            return Result.Failure<Money>(
                Error.Validation("money.insufficient", "Số tiền trừ vượt quá giá trị hiện tại."));
        }

        return Result.Success(new Money(Amount - other.Amount));
    }

    public Money Multiply(decimal factor)
    {
        if (factor < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(factor), "Factor cannot be negative.");
        }

        return new Money(Amount * factor);
    }
}
