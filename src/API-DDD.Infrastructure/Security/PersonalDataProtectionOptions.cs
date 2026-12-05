namespace API_DDD.Infrastructure.Security;

public sealed class PersonalDataProtectionOptions
{
    public const string SectionName = "PersonalDataProtection";

    public string EncryptionKey { get; init; } = string.Empty;   
    public string HashKey { get; init; } = string.Empty;         
}