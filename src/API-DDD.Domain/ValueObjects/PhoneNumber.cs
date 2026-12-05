using API_DDD.Domain.Exceptions;
using API_DDD.Domain.SeedWork;

namespace API_DDD.Domain.ValueObjects;

public sealed class PhoneNumber : ValueObject
{
    private const string CountryCode = "55";

    public string Value { get; }

    private PhoneNumber(string value) => Value = value;

    public static PhoneNumber Create(string? input)
    {
        var digits = new string((input ?? string.Empty).Where(char.IsDigit).ToArray());

        if (digits.StartsWith(CountryCode) && digits.Length is 12 or 13)
            digits = digits[CountryCode.Length..];

        if (!IsValid(digits))
            throw new ValidationException("Invalid phone number.");

        return new PhoneNumber(digits);
    }

    private static bool IsValid(string digits)
    {
        if (digits.Length is not (10 or 11)) return false;
        if (digits[0] == '0') return false;                    // invalid area code
        return digits.Length == 10 || digits[2] == '9';         // mobile numbers start with 9
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }
}