namespace API_DDD.Infrastructure.Images;

public sealed class LocalImageStorageOptions
{
    public string RootPath { get; set; } = string.Empty;          // absolute path on disk
    public string PublicBasePath { get; set; } = "/uploads";      // URL prefix
}