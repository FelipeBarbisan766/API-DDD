using API_DDD.Domain.ValueObjects;

namespace API_DDD.Domain.Services;

public interface ICpfProtector
{
    string Encrypt(Cpf cpf);
    Cpf Decrypt(string encrypted);
    string ComputeHash(Cpf cpf);
}