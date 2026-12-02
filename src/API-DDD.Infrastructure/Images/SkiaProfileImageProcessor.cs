using API_DDD.Application.Services.Images;
using API_DDD.Domain.Exceptions;
using SkiaSharp;

namespace API_DDD.Infrastructure.Images;

public sealed class SkiaProfileImageProcessor : IProfileImageProcessor
{
    private const int TargetSize = 512;
    private const int WebpQuality = 80;
    private const long MaxPixels = 25_000_000; // protects against "decompression bombs"

    private static readonly SKEncodedImageFormat[] AllowedFormats =
        [SKEncodedImageFormat.Jpeg, SKEncodedImageFormat.Png, SKEncodedImageFormat.Webp];

    private static readonly SKSamplingOptions Sampling = new(SKFilterMode.Linear, SKMipmapMode.Linear);

    public string OutputExtension => ".webp";

    public Task<Stream> ProcessAsync(Stream input, CancellationToken cancellationToken) =>
        Task.Run(() => Process(input), cancellationToken);

    private static Stream Process(Stream input)
    {
        using var data = SKData.Create(input);
        using var codec = SKCodec.Create(data)
                          ?? throw new ValidationException("The file is not a valid image.");

        EnsureSafeImage(codec);

        using var bitmap = SKBitmap.Decode(codec)
                           ?? throw new ValidationException("The file is not a valid image.");

        return new MemoryStream(Render(bitmap, codec.EncodedOrigin));
    }

    private static void EnsureSafeImage(SKCodec codec)
    {
        if (!AllowedFormats.Contains(codec.EncodedFormat))
            throw new ValidationException("Only JPEG, PNG and WebP images are allowed.");

        if ((long)codec.Info.Width * codec.Info.Height > MaxPixels)
            throw new ValidationException("The image dimensions are too large.");
    }

    private static byte[] Render(SKBitmap bitmap, SKEncodedOrigin origin)
    {
        var (orientation, swapsAxes) = GetOrientationTransform(origin, bitmap.Width, bitmap.Height);

        var orientedWidth = swapsAxes ? bitmap.Height : bitmap.Width;
        var orientedHeight = swapsAxes ? bitmap.Width : bitmap.Height;

        var cropSide = Math.Min(orientedWidth, orientedHeight);
        var cropX = (orientedWidth - cropSide) / 2f;
        var cropY = (orientedHeight - cropSide) / 2f;

        using var surface = SKSurface.Create(new SKImageInfo(TargetSize, TargetSize));
        var canvas = surface.Canvas;

        canvas.Scale((float)TargetSize / cropSide);
        canvas.Translate(-cropX, -cropY);
        canvas.Concat(in orientation);

        using var image = SKImage.FromBitmap(bitmap);
        canvas.DrawImage(image, 0, 0, Sampling);

        using var snapshot = surface.Snapshot();
        using var encoded = snapshot.Encode(SKEncodedImageFormat.Webp, WebpQuality)
                            ?? throw new InvalidOperationException("Could not encode the image as WebP.");

        return encoded.ToArray();
    }

    private static (SKMatrix Matrix, bool SwapsAxes) GetOrientationTransform(
        SKEncodedOrigin origin, int width, int height) => origin switch
    {
        SKEncodedOrigin.TopRight    => (CreateMatrix(-1, 0, width, 0, 1, 0), false),       // mirror horizontal
        SKEncodedOrigin.BottomRight => (CreateMatrix(-1, 0, width, 0, -1, height), false), // rotate 180
        SKEncodedOrigin.BottomLeft  => (CreateMatrix(1, 0, 0, 0, -1, height), false),      // mirror vertical
        SKEncodedOrigin.LeftTop     => (CreateMatrix(0, 1, 0, 1, 0, 0), true),             // transpose
        SKEncodedOrigin.RightTop    => (CreateMatrix(0, -1, height, 1, 0, 0), true),       // rotate 90 CW (common on phones)
        SKEncodedOrigin.RightBottom => (CreateMatrix(0, -1, height, -1, 0, width), true),  // transverse
        SKEncodedOrigin.LeftBottom  => (CreateMatrix(0, 1, 0, -1, 0, width), true),        // rotate 270 CW
        _                           => (SKMatrix.Identity, false)                          // TopLeft: already upright
    };

    private static SKMatrix CreateMatrix(
        float scaleX, float skewX, float transX, float skewY, float scaleY, float transY) => new()
    {
        ScaleX = scaleX, SkewX = skewX, TransX = transX,
        SkewY = skewY, ScaleY = scaleY, TransY = transY,
        Persp2 = 1
    };
}