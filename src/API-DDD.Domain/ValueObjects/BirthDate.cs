using API_DDD.Domain.Exceptions;
using API_DDD.Domain.SeedWork;

namespace API_DDD.Domain.ValueObjects;

public sealed class BirthDate : ValueObject
{
    private const int AdultAge = 18;
    private const int MaxAge = 120;

    public DateOnly Value { get; }

    private BirthDate(DateOnly value) => Value = value;

    public static BirthDate Create(DateOnly value, DateOnly today)
    {
        if (value > today)
            throw new ValidationException("Birth date cannot be in the future.");

        if (value < today.AddYears(-MaxAge))
            throw new ValidationException("Invalid birth date.");

        return new BirthDate(value);
    }

    public static BirthDate FromStorage(DateOnly value) => new(value);

    public int AgeOn(DateOnly today)
    {
        var age = today.Year - Value.Year;
        return Value > today.AddYears(-age) ? age - 1 : age;  
    }

    public bool IsMinorOn(DateOnly today) => AgeOn(today) < AdultAge;

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }
}