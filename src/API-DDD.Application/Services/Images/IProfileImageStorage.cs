namespace API_DDD.Application.Services.Images;

public interface IProfileImageStorage
{
    Task SaveAsync(string fileName, Stream content, CancellationToken cancellationToken);
    Task DeleteAsync(string fileName, CancellationToken cancellationToken);
    string GetPublicUrl(string fileName);
}