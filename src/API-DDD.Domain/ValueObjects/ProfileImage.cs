using API_DDD.Domain.Exceptions;
using API_DDD.Domain.SeedWork;

namespace API_DDD.Domain.ValueObjects;

public sealed class ProfileImage : ValueObject
{
    public const int MaxFileNameLength = 100;

    public string FileName { get; }

    private ProfileImage(string fileName) => FileName = fileName;

    public static ProfileImage Create(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            throw new ValidationException("Profile image file name is required.");

        if (fileName.Length > MaxFileNameLength)
            throw new ValidationException("Profile image file name is too long.");

        return new ProfileImage(fileName);
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return FileName;
    }
}