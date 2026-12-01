using API_DDD.Domain.Exceptions;
using API_DDD.Domain.SeedWork;
using API_DDD.Domain.Services;

namespace API_DDD.Domain.ValueObjects;

public sealed class VerificationCode : ValueObject
{
    public const int ValidityInMinutes = 10;
    public const int MaxAttempts = 3;
    public const int ReissueCooldownInSeconds = 60;

    public string CodeHash { get; }
    public DateTime ExpiresAt { get; }
    public int RemainingAttempts { get; }
    public DateTime IssuedAt { get; }

    public bool IsExpired => DateTime.UtcNow >= ExpiresAt;
    public bool HasAttemptsLeft => RemainingAttempts > 0;
    public bool IsUsable => !IsExpired && HasAttemptsLeft;
    public bool CanBeReissued => DateTime.UtcNow >= IssuedAt.AddSeconds(ReissueCooldownInSeconds);

    private VerificationCode(string codeHash, DateTime expiresAt, int remainingAttempts, DateTime issuedAt)
    {
        CodeHash = codeHash;
        ExpiresAt = expiresAt;
        RemainingAttempts = remainingAttempts;
        IssuedAt = issuedAt;
    }

    public static VerificationCode Issue(string plainCode, IPasswordHasher hasher)
    {
        if (string.IsNullOrWhiteSpace(plainCode))
            throw new ValidationException("Verification code is required.");

        var issuedAt = DateTime.UtcNow;

        return new VerificationCode(
            hasher.Hash(Normalize(plainCode)),
            issuedAt.AddMinutes(ValidityInMinutes),
            MaxAttempts,
            issuedAt);
    }

    public bool Matches(string plainCode, IPasswordHasher hasher)
        => hasher.Verify(Normalize(plainCode), CodeHash);

    public VerificationCode ConsumeAttempt()
        => new(CodeHash, ExpiresAt, RemainingAttempts - 1, IssuedAt);

    private static string Normalize(string plainCode)
        => plainCode.Trim().ToUpperInvariant();

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return CodeHash;
        yield return ExpiresAt;
        yield return RemainingAttempts;
        yield return IssuedAt;
    }
}
