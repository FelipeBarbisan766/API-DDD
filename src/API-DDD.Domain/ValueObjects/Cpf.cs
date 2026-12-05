using API_DDD.Domain.Exceptions;
using API_DDD.Domain.SeedWork;

namespace API_DDD.Domain.ValueObjects;

public sealed class Cpf : ValueObject
{
    private const int Length = 11;

    public string Value { get; }

    private Cpf(string value) => Value = value;

    public static Cpf Create(string? input)
    {
        var digits = new string((input ?? string.Empty).Where(char.IsDigit).ToArray());

        if (digits.Length != Length || HasAllSameDigits(digits) || !HasValidCheckDigits(digits))
            throw new ValidationException("Invalid CPF.");

        return new Cpf(digits);
    }

    public string Masked => $"***.{Value[3..6]}.{Value[6..9]}-**";

    private static bool HasAllSameDigits(string digits) => digits.Distinct().Count() == 1;

    private static bool HasValidCheckDigits(string digits) =>
        CalculateCheckDigit(digits, 9) == digits[9] - '0' &&
        CalculateCheckDigit(digits, 10) == digits[10] - '0';

    private static int CalculateCheckDigit(string digits, int length)
    {
        var sum = 0;
        for (var i = 0; i < length; i++)
            sum += (digits[i] - '0') * (length + 1 - i);

        var remainder = sum * 10 % 11;
        return remainder == 10 ? 0 : remainder;
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }
}