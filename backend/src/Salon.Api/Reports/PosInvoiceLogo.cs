using System.Globalization;

namespace Salon.Api.Reports;

public static class PosInvoiceLogo
{
    public static async Task<(byte[]? Bytes, string Mime)> LoadAsync(
        string? logoUrl, long salonId, IWebHostEnvironment environment, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(logoUrl)) return (null, "image/png");
        // Only this salon's uploaded files are read; never fetch arbitrary external URLs.
        var path = Uri.TryCreate(logoUrl, UriKind.Absolute, out var uri) ? uri.AbsolutePath : logoUrl;
        path = Uri.UnescapeDataString(path).Replace('\\', '/');
        var prefix = $"/uploads/{salonId.ToString(CultureInfo.InvariantCulture)}/";
        if (!path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return (null, "image/png");
        var name = path[prefix.Length..];
        if (string.IsNullOrWhiteSpace(name) || name.Contains(':') || name.Split('/').Any(segment => segment is "" or "." or ".."))
            return (null, "image/png");
        var mime = Path.GetExtension(name).ToLowerInvariant() switch
        {
            ".png" => "image/png", ".jpg" or ".jpeg" => "image/jpeg", _ => null
        };
        if (mime is null) return (null, "image/png");
        var webRoot = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        var directory = Path.GetFullPath(Path.Combine(webRoot, "uploads", salonId.ToString(CultureInfo.InvariantCulture))) + Path.DirectorySeparatorChar;
        var file = Path.GetFullPath(Path.Combine(directory, name));
        if (!file.StartsWith(directory, StringComparison.OrdinalIgnoreCase)) return (null, "image/png");
        var info = new FileInfo(file);
        if (!info.Exists || info.Length > 5 * 1024 * 1024) return (null, "image/png");
        return (await File.ReadAllBytesAsync(file, token), mime);
    }
}
