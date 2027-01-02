using SkiaSharp;

namespace Salon.Api.Endpoints.Media;

public static class ImageCompression
{
    public const int MaximumInputBytes = 5 * 1024 * 1024;
    private const int MaximumPixels = 25_000_000;
    private const int MaximumPhotoSide = 1600;
    private const int MaximumLogoSide = 1200;
    private const int WebpQuality = 82;

    public sealed record CompressedImage(byte[] Bytes, string Extension, string ContentType);

    public static CompressedImage Compress(byte[] input, string extension, bool isLogo = false)
    {
        if (input.Length is 0 or > MaximumInputBytes)
            throw new InvalidDataException("Image must be between 1 byte and 5 MB.");

        using var data = SKData.CreateCopy(input);
        using var codec = SKCodec.Create(data)
            ?? throw new InvalidDataException("The uploaded file content is not a valid image.");
        var expected = extension.ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => SKEncodedImageFormat.Jpeg,
            ".png" => SKEncodedImageFormat.Png,
            ".webp" => SKEncodedImageFormat.Webp,
            _ => throw new InvalidDataException("Only JPEG, PNG and WebP images are allowed.")
        };
        if (codec.EncodedFormat != expected || (isLogo && expected == SKEncodedImageFormat.Webp))
            throw new InvalidDataException("Image format does not match the uploaded file type.");

        var width = codec.Info.Width;
        var height = codec.Info.Height;
        if (width <= 0 || height <= 0 || (long)width * height > MaximumPixels)
            throw new InvalidDataException("Image resolution is too large. Maximum is 25 megapixels.");
        if (codec.FrameCount > 1)
            throw new InvalidDataException("Please upload a still photo, not an animated image.");

        var sourceInfo = new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var source = new SKBitmap(sourceInfo);
        if (codec.GetPixels(sourceInfo, source.GetPixels()) != SKCodecResult.Success)
            throw new InvalidDataException("Image is damaged or incomplete.");

        var origin = codec.EncodedOrigin;
        var rotated = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop
            or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var orientedWidth = rotated ? height : width;
        var orientedHeight = rotated ? width : height;
        var maximumSide = isLogo ? MaximumLogoSide : MaximumPhotoSide;
        var scale = Math.Min(1d, (double)maximumSide / Math.Max(orientedWidth, orientedHeight));
        var targetWidth = Math.Max(1, (int)Math.Round(orientedWidth * scale));
        var targetHeight = Math.Max(1, (int)Math.Round(orientedHeight * scale));
        using var target = new SKBitmap(new SKImageInfo(targetWidth, targetHeight,
            SKColorType.Rgba8888, SKAlphaType.Premul));
        using (var canvas = new SKCanvas(target))
        using (var image = SKImage.FromBitmap(source))
        {
            canvas.Clear(SKColors.Transparent);
            canvas.Scale((float)targetWidth / orientedWidth, (float)targetHeight / orientedHeight);
            Orient(canvas, origin, width, height);
            canvas.DrawImage(image, 0, 0, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
            canvas.Flush();
        }

        var format = isLogo ? expected : SKEncodedImageFormat.Webp;
        using var encoded = target.Encode(format, format == SKEncodedImageFormat.Png ? 100 : WebpQuality)
            ?? throw new InvalidDataException("Image could not be compressed.");
        var bytes = encoded.ToArray();
        // Do not re-compress a small existing WebP or logo if the output is larger.
        if (format == expected && scale == 1 && origin == SKEncodedOrigin.TopLeft &&
            bytes.Length >= input.Length)
            bytes = input;
        if (bytes.Length > MaximumInputBytes)
            throw new InvalidDataException("Compressed image is too large.");
        return format switch
        {
            SKEncodedImageFormat.Png => new(bytes, ".png", "image/png"),
            SKEncodedImageFormat.Jpeg => new(bytes, ".jpg", "image/jpeg"),
            _ => new(bytes, ".webp", "image/webp")
        };
    }

    private static void Orient(SKCanvas canvas, SKEncodedOrigin origin, int width, int height)
    {
        switch (origin)
        {
            case SKEncodedOrigin.TopRight:
                canvas.Translate(width, 0); canvas.Scale(-1, 1); break;
            case SKEncodedOrigin.BottomRight:
                canvas.Translate(width, height); canvas.RotateDegrees(180); break;
            case SKEncodedOrigin.BottomLeft:
                canvas.Translate(0, height); canvas.Scale(1, -1); break;
            case SKEncodedOrigin.LeftTop:
                canvas.RotateDegrees(90); canvas.Scale(1, -1); break;
            case SKEncodedOrigin.RightTop:
                canvas.Translate(height, 0); canvas.RotateDegrees(90); break;
            case SKEncodedOrigin.RightBottom:
                canvas.Translate(height, width); canvas.RotateDegrees(90); canvas.Scale(-1, 1); break;
            case SKEncodedOrigin.LeftBottom:
                canvas.Translate(0, width); canvas.RotateDegrees(-90); break;
        }
    }
}
