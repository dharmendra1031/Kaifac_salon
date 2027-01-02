using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Salon.Infrastructure.Persistence;

namespace Salon.Api.Endpoints.Media;

// Explicit maintenance command, never runs during web requests or application startup.
public static class ExistingImageCompressionCommand
{
    public static bool IsRequested(string[] args) =>
        args.Contains("--compress-existing-images", StringComparer.OrdinalIgnoreCase);

    public static async Task ExecuteAsync(WebApplication app, string[] args)
    {
        var database = args.FirstOrDefault(arg => arg.StartsWith("--expected-database=", StringComparison.Ordinal))?
            .Split('=', 2)[1];
        var salonText = args.FirstOrDefault(arg => arg.StartsWith("--salon-id=", StringComparison.Ordinal))?
            .Split('=', 2)[1];
        if (string.IsNullOrWhiteSpace(database) || !long.TryParse(salonText, out var salonId) || salonId <= 0)
            throw new InvalidOperationException("Specify --expected-database=<database> and --salon-id=<id>.");
        var apply = args.Contains("--apply", StringComparer.OrdinalIgnoreCase);

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SalonDbContext>();
        if (!string.Equals(database, db.Database.GetDbConnection().Database, StringComparison.OrdinalIgnoreCase)
            || !await db.Salons.AnyAsync(salon => salon.Id == salonId))
            throw new InvalidOperationException("The database or salon does not match the selected site.");

        var webRoot = app.Environment.WebRootPath
            ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot");
        var conversion = new ExistingImageCompression(webRoot, salonId, apply);

        // Only the actual media fields are modified. Branding logos stay PNG/JPEG for RDLC.
        foreach (var row in await db.Products.Where(x => x.SalonId == salonId &&
                     (x.PrimaryImageUrl != null || x.GalleryImageUrlsJson != null)).ToListAsync())
        {
            row.PrimaryImageUrl = conversion.ConvertPath(row.PrimaryImageUrl);
            row.GalleryImageUrlsJson = conversion.ConvertGallery(row.GalleryImageUrlsJson);
        }
        foreach (var row in await db.Branches.Where(x => x.SalonId == salonId &&
                     (x.CoverImageUrl != null || x.GalleryImageUrlsJson != null)).ToListAsync())
        {
            row.CoverImageUrl = conversion.ConvertPath(row.CoverImageUrl);
            row.GalleryImageUrlsJson = conversion.ConvertGallery(row.GalleryImageUrlsJson);
        }
        foreach (var row in await db.Services.Where(x => x.SalonId == salonId && x.ImageUrl != null).ToListAsync())
            row.ImageUrl = conversion.ConvertPath(row.ImageUrl);
        foreach (var row in await db.Employees.Where(x => x.SalonId == salonId && x.PhotoUrl != null).ToListAsync())
            row.PhotoUrl = conversion.ConvertPath(row.PhotoUrl);
        foreach (var row in await db.Customers.Where(x => x.SalonId == salonId && x.PhotoUrl != null).ToListAsync())
            row.PhotoUrl = conversion.ConvertPath(row.PhotoUrl);
        foreach (var row in await db.AppUsers.Where(x => x.SalonId == salonId && x.AvatarUrl != null).ToListAsync())
            row.AvatarUrl = conversion.ConvertPath(row.AvatarUrl);
        foreach (var row in await db.ServicePackages.Where(x => x.SalonId == salonId && x.BannerImageUrl != null).ToListAsync())
            row.BannerImageUrl = conversion.ConvertPath(row.BannerImageUrl);
        foreach (var row in await db.MembershipPlans.Where(x => x.SalonId == salonId && x.ArtworkUrl != null).ToListAsync())
            row.ArtworkUrl = conversion.ConvertPath(row.ArtworkUrl);
        foreach (var row in await db.NotificationTemplates.Where(x => x.SalonId == salonId && x.BannerImageUrl != null).ToListAsync())
            row.BannerImageUrl = conversion.ConvertPath(row.BannerImageUrl);

        // All WebP copies exist before a single database transaction changes references.
        // Old files are retained for rollback and older cached links.
        if (apply) await db.SaveChangesAsync();
        Console.WriteLine($"{(apply ? "APPLIED" : "PREVIEW (no changes)")}: {conversion.Converted} unique photos, " +
            $"{conversion.OriginalBytes:N0} -> {conversion.CompressedBytes:N0} bytes; {conversion.Skipped} skipped.");
        Console.WriteLine("Original files and report logos remain unchanged.");
    }
}

public sealed class ExistingImageCompression(string webRoot, long salonId, bool apply)
{
    private readonly Dictionary<string, string?> _converted = new(StringComparer.Ordinal);
    public int Converted { get; private set; }
    public int Skipped { get; private set; }
    public long OriginalBytes { get; private set; }
    public long CompressedBytes { get; private set; }

    public string? ConvertPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return path;
        if (_converted.TryGetValue(path, out var previous)) return previous;
        var result = ConvertLocalPath(path);
        _converted[path] = result;
        return result;
    }

    public string? ConvertGallery(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return json;
        try
        {
            var paths = JsonSerializer.Deserialize<string?[]>(json);
            if (paths is null) return json;
            var converted = paths.Select(ConvertPath).ToArray();
            if (paths.SequenceEqual(converted)) return json;
            var updated = JsonSerializer.Serialize(converted);
            if (updated.Length <= 4000) return updated;
        }
        catch (JsonException) { }
        Skipped++;
        return json;
    }

    private string ConvertLocalPath(string path)
    {
        var prefix = $"/uploads/{salonId.ToString(CultureInfo.InvariantCulture)}/";
        if (!path.StartsWith(prefix, StringComparison.Ordinal) || path.Length > 500)
            return Skip(path);

        var parts = path[prefix.Length..].Split('/');
        if (parts.Length != 2 || parts[0] == "salon" ||
            parts.Any(part => part.Length == 0 || part.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not '-' and not '_' and not '.')
                || part is "." or ".."))
            return Skip(path);

        var extension = Path.GetExtension(parts[1]).ToLowerInvariant();
        if (extension == ".webp") return path;
        if (extension is not (".jpg" or ".jpeg" or ".png")) return Skip(path);
        var source = Path.Combine(webRoot, "uploads", salonId.ToString(CultureInfo.InvariantCulture), parts[0], parts[1]);
        var file = new FileInfo(source);
        if (!file.Exists || file.Length is 0 or > ImageCompression.MaximumInputBytes ||
            (file.Attributes & FileAttributes.ReparsePoint) != 0)
            return Skip(path);

        try
        {
            var input = File.ReadAllBytes(source);
            var output = ImageCompression.Compress(input, extension);
            // Keep the original extension in the new stem so different originals never collide.
            var name = $"{Path.GetFileNameWithoutExtension(parts[1])}-{extension[1..]}-optimized.webp";
            var destination = Path.Combine(file.DirectoryName!, name);
            var newPath = prefix + parts[0] + "/" + name;
            if (newPath.Length > 500) return Skip(path);
            if (File.Exists(destination))
            {
                if (new FileInfo(destination).Length != output.Bytes.Length ||
                    !File.ReadAllBytes(destination).AsSpan().SequenceEqual(output.Bytes))
                    return Skip(path);
            }
            else if (apply)
            {
                var temporary = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    File.WriteAllBytes(temporary, output.Bytes);
                    File.Move(temporary, destination);
                }
                finally
                {
                    if (File.Exists(temporary)) File.Delete(temporary);
                }
            }
            Converted++;
            OriginalBytes += input.Length;
            CompressedBytes += output.Bytes.Length;
            return newPath;
        }
        catch (InvalidDataException)
        {
            return Skip(path); // Keep damaged/unsupported originals and references intact.
        }
    }

    private string Skip(string path)
    {
        Skipped++;
        return path;
    }
}
