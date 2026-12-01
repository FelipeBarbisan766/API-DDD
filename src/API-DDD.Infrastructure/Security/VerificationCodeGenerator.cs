using System.Security.Cryptography;
using API_DDD.Domain.Services;

namespace API_DDD.Infrastructure.Security;

public sealed class VerificationCodeGenerator : IVerificationCodeGenerator
{
    private const int CodeLength = 6;

    // No 0/O or 1/I, to avoid confusion when the user types the code.
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public string Generate() => RandomNumberGenerator.GetString(Alphabet, CodeLength);
}
