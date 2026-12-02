namespace API_DDD.Application.Services.Images;

public interface IProfileImageProcessor
{
    string OutputExtension { get; }

    Task<Stream> ProcessAsync(Stream input, CancellationToken cancellationToken);
}