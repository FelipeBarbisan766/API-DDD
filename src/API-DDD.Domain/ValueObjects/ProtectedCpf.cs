using API_DDD.Domain.SeedWork;
using API_DDD.Domain.Services;

namespace API_DDD.Domain.ValueObjects;

public sealed class ProtectedCpf : ValueObject
{
    public string Encrypted { get; }
    public string Hash { get; }

    private ProtectedCpf(string encrypted, string hash)
    {
        Encrypted = encrypted;
        Hash = hash;
    }

    public static ProtectedCpf Create(Cpf cpf, ICpfProtector protector) =>
        new(protector.Encrypt(cpf), protector.ComputeHash(cpf));

    public Cpf Reveal(ICpfProtector protector) => protector.Decrypt(Encrypted);

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Hash;
    }
}