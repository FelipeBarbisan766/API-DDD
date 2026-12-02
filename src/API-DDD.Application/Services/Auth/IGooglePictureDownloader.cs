namespace API_DDD.Application.Services.Auth;

public interface IGooglePictureDownloader
{
    Task<Stream> DownloadAsync(string pictureUrl, CancellationToken cancellationToken);
}