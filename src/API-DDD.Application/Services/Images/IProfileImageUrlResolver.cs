using API_DDD.Domain.ValueObjects;

namespace API_DDD.Application.Services.Images;

public interface IProfileImageUrlResolver
{
    string? Resolve(ProfileImage? profileImage);
}