using API_DDD.Domain.Aggregates.Users;
using API_DDD.Domain.Exceptions;

namespace API_DDD.Application.Services.Images;

public sealed class UploadProfileImageHandler(
    IUserRepository userRepository,
    ProfileImageUpdater profileImageUpdater)
{
    public async Task<UploadProfileImageResult> HandleAsync(
        UploadProfileImageCommand command, CancellationToken cancellationToken)
    {
        if (command.Length is <= 0 or > ProfileImageRules.MaxUploadSizeInBytes)
            throw new ValidationException("The image must have between 1 byte and 5 MB.");

        var user = await userRepository.GetByIdAsync(command.UserId, cancellationToken)
                   ?? throw new ValidationException("User not found.");

        var url = await profileImageUpdater.ReplaceAsync(user, command.Content, cancellationToken);
        return new UploadProfileImageResult(url);
    }
}