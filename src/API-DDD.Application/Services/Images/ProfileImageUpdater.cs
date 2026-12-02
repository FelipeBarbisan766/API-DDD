using API_DDD.Domain.Aggregates.Users;
using API_DDD.Domain.SeedWork;
using API_DDD.Domain.ValueObjects;

namespace API_DDD.Application.Services.Images;

public sealed class ProfileImageUpdater(
    IProfileImageProcessor imageProcessor,
    IProfileImageStorage imageStorage,
    IUnitOfWork unitOfWork)
{
    public async Task<string> ReplaceAsync(User user, Stream content, CancellationToken cancellationToken)
    {
        var previousFileName = user.ProfileImage?.FileName;
        var newFileName = $"{user.Id:N}-{Guid.NewGuid():N}{imageProcessor.OutputExtension}";

        await using var processedImage = await imageProcessor.ProcessAsync(content, cancellationToken);
        await imageStorage.SaveAsync(newFileName, processedImage, cancellationToken);

        try
        {
            user.ChangeProfileImage(ProfileImage.Create(newFileName));
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await imageStorage.DeleteAsync(newFileName, CancellationToken.None); 
            throw;
        }

        if (previousFileName is not null)
            await imageStorage.DeleteAsync(previousFileName, cancellationToken);

        return imageStorage.GetPublicUrl(newFileName);
    }
}