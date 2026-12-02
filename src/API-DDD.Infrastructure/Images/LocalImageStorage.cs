using API_DDD.Application.Services.Images;
using Microsoft.Extensions.Options;

namespace API_DDD.Infrastructure.Images;

public sealed class LocalImageStorage : IProfileImageStorage
{
    private const string ProfileImagesFolder = "profile-images";

    private readonly string _directory;
    private readonly string _publicBasePath;

    public LocalImageStorage(IOptions<LocalImageStorageOptions> options)
    {
        _directory = Path.Combine(options.Value.RootPath, ProfileImagesFolder);
        _publicBasePath = options.Value.PublicBasePath.TrimEnd('/');
        Directory.CreateDirectory(_directory);
    }

    public async Task SaveAsync(string fileName, Stream content, CancellationToken cancellationToken)
    {
        await using var file = File.Create(ResolvePath(fileName));
        await content.CopyToAsync(file, cancellationToken);
    }

    public Task DeleteAsync(string fileName, CancellationToken cancellationToken)
    {
        var path = ResolvePath(fileName);
        if (File.Exists(path)) File.Delete(path);
        return Task.CompletedTask;
    }

    public string GetPublicUrl(string fileName) =>
        $"{_publicBasePath}/{ProfileImagesFolder}/{Path.GetFileName(fileName)}";

    // GetFileName blocks path traversal ("../../x")
    private string ResolvePath(string fileName) => Path.Combine(_directory, Path.GetFileName(fileName));
}