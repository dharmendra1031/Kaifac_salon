using System.Globalization;

namespace Salon.Api.Reports;

/// <summary>
/// Loads a configured salon logo only from the salon's own upload directory.
/// Arbitrary external URLs are intentionally rejected.
/// </summary>
public static class ReportLogoLoader
{
    private const long MaximumLogoBytes = 5 * 1024 * 1024;

    private const string FallbackLogoResource =
        "Salon.Api.Reports.salon-logo.png";

    public static async Task<(byte[]? Bytes, string Mime)> LoadAsync(
        string? logoUrl,
        long salonId,
        IWebHostEnvironment environment,
        CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(logoUrl))
        {
            return LoadFallbackLogo();
        }

        var path = Uri.TryCreate(
                logoUrl,
                UriKind.Absolute,
                out var uri)
            ? uri.AbsolutePath
            : logoUrl;

        path = Uri.UnescapeDataString(path)
            .Replace('\\', '/');

        var prefix =
            $"/uploads/{salonId.ToString(CultureInfo.InvariantCulture)}/";

        if (!path.StartsWith(
                prefix,
                StringComparison.OrdinalIgnoreCase))
        {
            return LoadFallbackLogo();
        }

        var name = path[prefix.Length..];

        if (string.IsNullOrWhiteSpace(name) ||
            name.Contains(':') ||
            name.Split('/').Any(segment =>
                segment is "" or "." or ".."))
        {
            return LoadFallbackLogo();
        }

        var mime = Path.GetExtension(name)
            .ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            _ => null
        };

        if (mime is null)
        {
            return LoadFallbackLogo();
        }

        var webRoot = environment.WebRootPath ??
            Path.Combine(
                environment.ContentRootPath,
                "wwwroot");

        var directory = Path.GetFullPath(
                Path.Combine(
                    webRoot,
                    "uploads",
                    salonId.ToString(CultureInfo.InvariantCulture))) +
            Path.DirectorySeparatorChar;

        var file = Path.GetFullPath(
            Path.Combine(
                directory,
                name));

        if (!file.StartsWith(
                directory,
                StringComparison.OrdinalIgnoreCase))
        {
            return LoadFallbackLogo();
        }

        var info = new FileInfo(file);

        if (!info.Exists ||
            info.Length > MaximumLogoBytes)
        {
            return LoadFallbackLogo();
        }

        return (
            await File.ReadAllBytesAsync(
                file,
                token),
            mime);
    }

    private static (byte[]? Bytes, string Mime) LoadFallbackLogo()
    {
        using var stream = typeof(ReportLogoLoader)
            .Assembly
            .GetManifestResourceStream(FallbackLogoResource);

        if (stream is null ||
            !stream.CanRead ||
            stream.Length <= 0 ||
            stream.Length > MaximumLogoBytes)
        {
            return (null, "image/png");
        }

        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);

        return (
            buffer.ToArray(),
            "image/png");
    }

}
