namespace API_DDD.Application.Services.Images;

public sealed record UploadProfileImageCommand(Guid UserId, Stream Content, long Length);

public sealed record UploadProfileImageResult(string Url);