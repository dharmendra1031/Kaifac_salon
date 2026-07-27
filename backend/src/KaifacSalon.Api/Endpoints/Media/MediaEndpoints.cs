using System.Security.Claims;

namespace KaifacSalon.Api.Endpoints.Media;

public static class MediaEndpoints
{
    private const long MaximumImageBytes = 5 * 1024 * 1024;
    private static readonly IReadOnlyDictionary<string, string> AllowedTypes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["image/jpeg"] = ".jpg",
        ["image/png"] = ".png",
        ["image/webp"] = ".webp"
    };
    private static readonly HashSet<string> AllowedPurposes = new(StringComparer.OrdinalIgnoreCase)
    {
        "employee", "customer", "product", "service", "package", "membership", "salon", "branch", "expense", "inventory", "appointment", "user", "loyalty", "notification"
    };

    public static IEndpointRouteBuilder MapMediaEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/media/images", UploadImageAsync)
            .RequireAuthorization()
            .DisableAntiforgery()
            .WithTags("Media");
        return endpoints;
    }

    private static async Task<IResult> UploadImageAsync(
        HttpContext context,
        IWebHostEnvironment environment,
        IFormFile file,
        string purpose,
        CancellationToken token)
    {
        var salonText = context.User.FindFirstValue("salon_id");
        if (!Guid.TryParse(salonText, out var salonId)) return Results.Unauthorized();
        var normalizedPurpose = purpose.Trim().ToLowerInvariant();
        if (!AllowedPurposes.Contains(normalizedPurpose))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["purpose"] = ["Unsupported image purpose."] });
        if (file.Length <= 0 || file.Length > MaximumImageBytes)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["file"] = ["Image must be between 1 byte and 5 MB."] });
        if (!AllowedTypes.TryGetValue(file.ContentType, out var extension))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["file"] = ["Only JPEG, PNG and WebP images are allowed."] });
        if (!await HasValidSignatureAsync(file, extension, token))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["file"] = ["The uploaded file content is not a valid image."] });

        var webRoot = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        var relativeDirectory = Path.Combine("uploads", salonId.ToString("N"), normalizedPurpose);
        var destinationDirectory = Path.Combine(webRoot, relativeDirectory);
        Directory.CreateDirectory(destinationDirectory);
        var fileName = $"{Guid.NewGuid():N}{extension}";
        var destination = Path.Combine(destinationDirectory, fileName);
        await using (var output = File.Create(destination)) await file.CopyToAsync(output, token);

        var path = $"/{relativeDirectory.Replace(Path.DirectorySeparatorChar, '/')}/{fileName}";
        var url = $"{context.Request.Scheme}://{context.Request.Host}{path}";
        return Results.Ok(new { path, url, fileName, file.Length, file.ContentType });
    }

    private static async Task<bool> HasValidSignatureAsync(IFormFile file, string extension, CancellationToken token)
    {
        var header = new byte[12];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAsync(header.AsMemory(0, header.Length), token);
        return extension switch
        {
            ".jpg" => read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => read >= 8 && header.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
            ".webp" => read >= 12 && header.AsSpan(0, 4).SequenceEqual("RIFF"u8) && header.AsSpan(8, 4).SequenceEqual("WEBP"u8),
            _ => false
        };
    }
}
