using API_DDD.Application.Services.Images;
using API_DDD.Domain.Aggregates.Users;
using Microsoft.Extensions.Logging;

namespace API_DDD.Application.Services.Auth;

public sealed class GoogleProfilePictureImporter(
    IGooglePictureDownloader pictureDownloader,
    ProfileImageUpdater profileImageUpdater,
    ILogger<GoogleProfilePictureImporter> logger)
{
    public async Task ImportIfMissingAsync(User user, string? pictureUrl, CancellationToken cancellationToken)
    {
        if (user.HasProfileImage || string.IsNullOrWhiteSpace(pictureUrl))
            return;

        try
        {
            await using var picture = await pictureDownloader.DownloadAsync(pictureUrl, cancellationToken);
            await profileImageUpdater.ReplaceAsync(user, picture, cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "Could not import the Google picture for user {UserId}.", user.Id);
        }
    }
}