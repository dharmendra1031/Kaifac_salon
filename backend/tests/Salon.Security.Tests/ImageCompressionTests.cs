using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Salon.Api.Endpoints.Media;
using SkiaSharp;
using Xunit;

namespace Salon.Security.Tests;

public sealed class ImageCompressionTests
{
    [Theory]
    [InlineData(SKEncodedImageFormat.Png, ".png")]
    [InlineData(SKEncodedImageFormat.Jpeg, ".jpg")]
    [InlineData(SKEncodedImageFormat.Webp, ".webp")]
    public void PhotoUpload_ReturnsRealWebpWithBoundedDimensions(SKEncodedImageFormat format, string extension)
    {
        var bytes = CreatePhoto(2400, 1200, format);
        var result = ImageCompression.Compress(bytes, extension);
        Assert.Equal(".webp", result.Extension);
        Assert.Equal("image/webp", result.ContentType);
        Assert.Equal("RIFF", System.Text.Encoding.ASCII.GetString(result.Bytes, 0, 4));
        Assert.Equal("WEBP", System.Text.Encoding.ASCII.GetString(result.Bytes, 8, 4));
        using var bitmap = SKBitmap.Decode(result.Bytes);
        Assert.Equal(1600, bitmap.Width);
        Assert.Equal(800, bitmap.Height);
        if (format != SKEncodedImageFormat.Webp)
            Assert.True(result.Bytes.Length < bytes.Length);
    }

    [Fact]
    public void TransparentPhotoAndReportLogo_KeepCorrectFormatAndAlpha()
    {
        using var source = new SKBitmap(new SKImageInfo(200, 100, SKColorType.Rgba8888, SKAlphaType.Premul));
        source.Erase(SKColors.Transparent);
        using (var canvas = new SKCanvas(source))
        using (var paint = new SKPaint { Color = SKColors.Red })
            canvas.DrawRect(0, 0, 100, 100, paint);
        using var png = source.Encode(SKEncodedImageFormat.Png, 100);

        var photo = ImageCompression.Compress(png.ToArray(), ".png");
        using var decoded = SKBitmap.Decode(photo.Bytes);
        Assert.Equal(0, decoded.GetPixel(150, 50).Alpha);
        Assert.Equal(255, decoded.GetPixel(50, 50).Alpha);

        var logo = ImageCompression.Compress(png.ToArray(), ".png", isLogo: true);
        Assert.Equal(".png", logo.Extension);
        Assert.Equal("image/png", logo.ContentType);
        using var logoBitmap = SKBitmap.Decode(logo.Bytes);
        Assert.Equal(0, logoBitmap.GetPixel(150, 50).Alpha);
        Assert.Throws<InvalidDataException>(() => ImageCompression.Compress(photo.Bytes, ".webp", isLogo: true));
    }

    [Fact]
    public void UploadedJpeg_RespectsPhoneExifOrientation()
    {
        var jpeg = CreatePhoto(400, 200, SKEncodedImageFormat.Jpeg);
        // EXIF orientation 6: rotate 90 degrees clockwise.
        byte[] exif = [
            0xff, 0xe1, 0x00, 0x22, 0x45, 0x78, 0x69, 0x66, 0x00, 0x00,
            0x49, 0x49, 0x2a, 0x00, 0x08, 0x00, 0x00, 0x00,
            0x01, 0x00, 0x12, 0x01, 0x03, 0x00, 0x01, 0x00,
            0x00, 0x00, 0x06, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00
        ];
        var rotated = jpeg.Take(2).Concat(exif).Concat(jpeg.Skip(2)).ToArray();
        using var bitmap = SKBitmap.Decode(ImageCompression.Compress(rotated, ".jpg").Bytes);
        Assert.Equal(200, bitmap.Width);
        Assert.Equal(400, bitmap.Height);
        Assert.True(bitmap.GetPixel(100, 50).Red > bitmap.GetPixel(100, 50).Blue);
        Assert.True(bitmap.GetPixel(100, 350).Blue > bitmap.GetPixel(100, 350).Red);
    }

    [Fact]
    public void InvalidAndMislabeledFilesAreRejected()
    {
        Assert.Throws<InvalidDataException>(() => ImageCompression.Compress([0xff, 0xd8, 0xff], ".jpg"));
        Assert.Throws<InvalidDataException>(() => ImageCompression.Compress(CreatePhoto(100, 100, SKEncodedImageFormat.Png), ".jpg"));
        Assert.Throws<InvalidDataException>(() => ImageCompression.Compress(new byte[ImageCompression.MaximumInputBytes + 1], ".jpg"));
    }

    [Fact]
    public void ExistingPhotos_PreviewThenApplyKeepsOriginalsAndGalleryOrder()
    {
        var root = Path.Combine(Path.GetTempPath(), "salon-images-" + Guid.NewGuid().ToString("N"));
        try
        {
            var folder = Path.Combine(root, "uploads", "7", "service");
            Directory.CreateDirectory(folder);
            var bytes = CreatePhoto(600, 300, SKEncodedImageFormat.Jpeg);
            var original = Path.Combine(folder, "one.jpg");
            File.WriteAllBytes(original, bytes);
            const string oldPath = "/uploads/7/service/one.jpg";
            const string newPath = "/uploads/7/service/one-jpg-optimized.webp";
            var preview = new ExistingImageCompression(root, 7, false);
            Assert.Equal(newPath, preview.ConvertPath(oldPath));
            Assert.Single(Directory.GetFiles(folder));
            Assert.Equal(newPath, preview.ConvertPath(oldPath));
            Assert.Equal(1, preview.Converted);
            var apply = new ExistingImageCompression(root, 7, true);
            Assert.Equal(newPath, apply.ConvertPath(oldPath));
            var gallery = apply.ConvertGallery("[\"/uploads/7/service/one.jpg\",\"https://other.example/image.jpg\"]");
            Assert.Equal(new[] { newPath, "https://other.example/image.jpg" }, System.Text.Json.JsonSerializer.Deserialize<string[]>(gallery!));
            Assert.Equal(1, apply.Converted);
            Assert.Equal(bytes, File.ReadAllBytes(original));
            using var webp = SKCodec.Create(Path.Combine(folder, "one-jpg-optimized.webp"));
            Assert.Equal(SKEncodedImageFormat.Webp, webp.EncodedFormat);
            Assert.Equal(newPath, new ExistingImageCompression(root, 7, true).ConvertPath(oldPath));
            Assert.Equal("/uploads/8/service/one.jpg", apply.ConvertPath("/uploads/8/service/one.jpg"));
            Assert.Equal("/uploads/7/salon/logo.png", apply.ConvertPath("/uploads/7/salon/logo.png"));
            Assert.Equal("/uploads/7/service/../one.jpg", apply.ConvertPath("/uploads/7/service/../one.jpg"));
            Assert.Equal("bad json", apply.ConvertGallery("bad json"));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Theory]
    [InlineData("service", "services.manage", ".webp", "image/webp")]
    [InlineData("salon", "branches.manage", ".png", "image/png")]
    public async Task ExistingUploadEndpoint_WritesCorrectImageAndReturnsStoredMetadata(
        string purpose, string permission, string extension, string mime)
    {
        var root = Path.Combine(Path.GetTempPath(), "salon-upload-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                ContentRootPath = root,
                WebRootPath = root
            });
            var salonId = Random.Shared.NextInt64(1_000_000, long.MaxValue);
            var context = new DefaultHttpContext();
            context.Request.Scheme = "https";
            context.Request.Host = new HostString("example.test");
            context.User = new ClaimsPrincipal(new ClaimsIdentity([
                new Claim("salon_id", salonId.ToString()),
                new Claim("sub", "1"),
                new Claim("permission", permission)
            ], "test"));
            var bytes = CreatePhoto(2000, 1000, SKEncodedImageFormat.Png);
            using var stream = new MemoryStream(bytes);
            var file = new FormFile(stream, 0, bytes.Length, "file", "photo.png")
            {
                Headers = new HeaderDictionary(), ContentType = "image/png"
            };
            var result = await MediaEndpoints.UploadImageAsync(
                context, builder.Environment, file, purpose, CancellationToken.None);
            Assert.Equal(200, ((IStatusCodeHttpResult)result).StatusCode);
            var payload = JsonSerializer.SerializeToElement(((IValueHttpResult)result).Value,
                new JsonSerializerOptions(JsonSerializerDefaults.Web));
            var path = payload.GetProperty("path").GetString()!;
            Assert.EndsWith(extension, path);
            Assert.Equal(mime, payload.GetProperty("contentType").GetString());
            var output = Path.Combine(root, path.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(output));
            Assert.Equal(new FileInfo(output).Length, payload.GetProperty("length").GetInt64());
            using var codec = SKCodec.Create(output);
            Assert.Equal(extension == ".webp" ? SKEncodedImageFormat.Webp : SKEncodedImageFormat.Png, codec.EncodedFormat);
            Assert.True(codec.Info.Width <= (purpose == "salon" ? 1200 : 1600));
            Assert.Single(Directory.GetFiles(Path.GetDirectoryName(output)!));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    private static byte[] CreatePhoto(int width, int height, SKEncodedImageFormat format)
    {
        using var bitmap = new SKBitmap(width, height);
        using var canvas = new SKCanvas(bitmap);
        using var red = new SKPaint { Color = SKColors.Red };
        using var blue = new SKPaint { Color = SKColors.Blue };
        canvas.DrawRect(0, 0, width / 2, height, red);
        canvas.DrawRect(width / 2, 0, width / 2, height, blue);
        canvas.Flush();
        using var encoded = bitmap.Encode(format, 100);
        return encoded.ToArray();
    }
}
