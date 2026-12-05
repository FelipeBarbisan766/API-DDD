using System.Security.Cryptography;
using System.Text;
using API_DDD.Domain.Services;
using API_DDD.Domain.ValueObjects;
using Microsoft.Extensions.Options;

namespace API_DDD.Infrastructure.Security;

public sealed class AesGcmCpfProtector : ICpfProtector
{
    private const int KeySize = 32;
    private const int NonceSize = 12;
    private const int TagSize = 16;

    private readonly byte[] _encryptionKey;
    private readonly byte[] _hashKey;

    public AesGcmCpfProtector(IOptions<PersonalDataProtectionOptions> options)
    {
        _encryptionKey = ReadKey(options.Value.EncryptionKey, nameof(options.Value.EncryptionKey));
        _hashKey = ReadKey(options.Value.HashKey, nameof(options.Value.HashKey));
    }

    public string Encrypt(Cpf cpf)
    {
        var plainText = Encoding.UTF8.GetBytes(cpf.Value);
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var cipherText = new byte[plainText.Length];
        var tag = new byte[TagSize];

        using var aes = new AesGcm(_encryptionKey, TagSize);
        aes.Encrypt(nonce, plainText, cipherText, tag);

        return Convert.ToBase64String(nonce.Concat(tag).Concat(cipherText).ToArray());
    }

    public Cpf Decrypt(string encrypted)
    {
        var payload = Convert.FromBase64String(encrypted);
        var nonce = payload[..NonceSize];
        var tag = payload[NonceSize..(NonceSize + TagSize)];
        var cipherText = payload[(NonceSize + TagSize)..];
        var plainText = new byte[cipherText.Length];

        using var aes = new AesGcm(_encryptionKey, TagSize);
        aes.Decrypt(nonce, cipherText, tag, plainText);

        return Cpf.Create(Encoding.UTF8.GetString(plainText));
    }

    public string ComputeHash(Cpf cpf) =>
        Convert.ToHexString(HMACSHA256.HashData(_hashKey, Encoding.UTF8.GetBytes(cpf.Value)));

    private static byte[] ReadKey(string base64, string name)
    {
        var key = string.IsNullOrWhiteSpace(base64) ? [] : Convert.FromBase64String(base64);

        if (key.Length != KeySize)
            throw new InvalidOperationException($"{name} must be a base64 string of {KeySize} bytes.");

        return key;
    }
}