using API_DDD.Application.Services.Auth;
using API_DDD.Application.Services.Images;
using API_DDD.Domain.Exceptions;

namespace API_DDD.Infrastructure.Security;

public sealed class GooglePictureDownloader(HttpClient httpClient) : IGooglePictureDownloader
{
    private const string AllowedHostSuffix = ".googleusercontent.com";
    private const string DefaultSizeToken = "=s96-c"; 
    private const string LargeSizeToken = "=s512-c";   

    public async Task<Stream> DownloadAsync(string pictureUrl, CancellationToken cancellationToken)
    {
        var uri = ParseAllowedUri(pictureUrl.Replace(DefaultSizeToken, LargeSizeToken));

        using var response = await httpClient.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        if (response.Content.Headers.ContentLength > ProfileImageRules.MaxUploadSizeInBytes)
            throw new ValidationException("The Google picture is too large.");

        await using var remote = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await CopyWithLimitAsync(remote, cancellationToken);
    }

    private static Uri ParseAllowedUri(string url)
    {
        var isAllowed = Uri.TryCreate(url, UriKind.Absolute, out var uri)
                        && uri.Scheme == Uri.UriSchemeHttps
                        && uri.Host.EndsWith(AllowedHostSuffix, StringComparison.OrdinalIgnoreCase);

        return isAllowed ? uri! : throw new ValidationException("The Google picture URL is not allowed.");
    }

    private static async Task<Stream> CopyWithLimitAsync(Stream source, CancellationToken cancellationToken)
    {
        var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;

        while ((read = await source.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > ProfileImageRules.MaxUploadSizeInBytes)
                throw new ValidationException("The Google picture is too large.");

            buffer.Write(chunk, 0, read);
        }

        buffer.Position = 0;
        return buffer;
    }
}