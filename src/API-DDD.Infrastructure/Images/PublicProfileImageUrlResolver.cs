using API_DDD.Application.Services.Images;
using API_DDD.Domain.Exceptions;
using API_DDD.Domain.ValueObjects;

namespace API_DDD.Infrastructure.Images;

public sealed class PublicProfileImageUrlResolver : IProfileImageUrlResolver
{
    private const string PublicPath = "/uploads";

    public string? Resolve(ProfileImage? profileImage)
        => profileImage is null ? null : $"{PublicPath}/{profileImage.FileName}";
}

