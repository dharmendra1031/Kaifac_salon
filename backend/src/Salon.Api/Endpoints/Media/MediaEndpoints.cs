using System.Collections.Concurrent;
using System.Globalization;
using System.Security.Claims;
using Salon.Application.Features.Administration;
using Salon.Application.Features.Appointments;
using Salon.Application.Features.CustomerBenefits;
using Salon.Application.Features.Customers;
using Salon.Application.Features.Employees;
using Salon.Application.Features.Inventory;
using Salon.Application.Features.Loyalty;
using Salon.Application.Features.Products;
using Salon.Application.Features.Services;

namespace Salon.Api.Endpoints.Media;

public static class MediaEndpoints
{
    private const long MaximumImageBytes = ImageCompression.MaximumInputBytes;
    private const long MaximumSalonUploadBytes = 250L * 1024 * 1024;
    private const long MaximumPurposeUploadBytes = 75L * 1024 * 1024;
    private const long MaximumServiceUploadBytes = 200L * 1024 * 1024;
    private const int MaximumPurposeFileCount = 1_000;
    private const int MaximumUploadsPerWindow = 20;
    private static readonly TimeSpan UploadRateWindow = TimeSpan.FromMinutes(10);

    private static readonly IReadOnlyDictionary<string, string> AllowedTypes =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["image/jpeg"] = ".jpg",
            ["image/png"] = ".png",
            ["image/webp"] = ".webp"
        };

    private static readonly IReadOnlyDictionary<string, string[]> PurposePermissions =
        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["employee"] = [EmployeePermissionCodes.Manage],
            ["customer"] = [CustomerPermissionCodes.Manage],
            ["product"] = [ProductPermissionCodes.Manage],
            ["service"] = [ServicePermissionCodes.Manage],
            ["package"] = ["packages.manage"],
            ["membership"] = [MembershipPermissionCodes.Manage],
            ["salon"] =
            [
                AdministrationPermissionCodes.BranchSettingsManage,
                AdministrationPermissionCodes.BranchesManage
            ],
            ["branch"] =
            [
                AdministrationPermissionCodes.BranchesManage,
                AdministrationPermissionCodes.BranchSettingsManage
            ],
            ["inventory"] =
            [
                InventoryPurchasePermissionCodes.InventoryAdjust,
                InventoryPurchasePermissionCodes.PurchaseManage
            ],
            ["appointment"] = [AppointmentPermissionCodes.Manage],
            ["user"] = [AdministrationPermissionCodes.UsersManage],
            ["loyalty"] = [LoyaltyPermissionCodes.Manage],
            ["notification"] = [FoundationSettingsPermissionCodes.NotificationTemplatesManage]
        };

    private static readonly ConcurrentDictionary<string, Queue<DateTime>> UploadWindows = new();
    private static readonly ConcurrentDictionary<long, SemaphoreSlim> SalonUploadLocks = new();

    public static IEndpointRouteBuilder MapMediaEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/media/images", UploadImageAsync)
            .RequireAuthorization()
            .DisableAntiforgery()
            .WithTags("Media");
        return endpoints;
    }

    internal static async Task<IResult> UploadImageAsync(
        HttpContext context,
        IWebHostEnvironment environment,
        IFormFile file,
        string purpose,
        CancellationToken token)
    {
        var salonText = context.User.FindFirstValue("salon_id");
        if (!long.TryParse(salonText, out var salonId)) return Results.Unauthorized();

        var normalizedPurpose = purpose.Trim().ToLowerInvariant();
        if (!PurposePermissions.TryGetValue(normalizedPurpose, out var requiredPermissions))
        {
            return Results.ValidationProblem(
                new Dictionary<string, string[]>
                {
                    ["purpose"] = ["Unsupported image purpose."]
                });
        }

        var grantedPermissions = context.User
            .FindAll("permission")
            .Select(claim => claim.Value)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!IsPurposeAuthorized(normalizedPurpose, grantedPermissions)) return Results.Forbid();

        var userKey = context.User.FindFirstValue("sub")
            ?? context.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? "unknown";
        var rateKey = $"{salonId}:{userKey}";
        if (!TryConsumeUploadPermit(rateKey, DateTime.UtcNow, out var retryAfterSeconds))
        {
            context.Response.Headers["Retry-After"] =
                retryAfterSeconds.ToString(CultureInfo.InvariantCulture);
            return Results.Problem(
                statusCode: StatusCodes.Status429TooManyRequests,
                title: "Image upload rate limit exceeded",
                detail: $"Try again in {retryAfterSeconds} seconds.");
        }

        if (file.Length <= 0 || file.Length > MaximumImageBytes)
        {
            return Results.ValidationProblem(
                new Dictionary<string, string[]>
                {
                    ["file"] = ["Image must be between 1 byte and 5 MB."]
                });
        }

        if (!AllowedTypes.TryGetValue(file.ContentType, out var extension))
        {
            return Results.ValidationProblem(
                new Dictionary<string, string[]>
                {
                    ["file"] = ["Only JPEG, PNG and WebP images are allowed."]
                });
        }

        // RDLC/PDF rendering uses the salon logo directly as image bytes.
        // Keep salon branding to formats supported reliably by the report renderer.
        if (normalizedPurpose == "salon" &&
            extension == ".webp")
        {
            return Results.ValidationProblem(
                new Dictionary<string, string[]>
                {
                    ["file"] =
                    [
                        "Salon logos must be PNG or JPEG so they can be printed in reports."
                    ]
                });
        }

        if (!await HasValidSignatureAsync(file, extension, token))
        {
            return Results.ValidationProblem(
                new Dictionary<string, string[]>
                {
                    ["file"] = ["The uploaded file content is not a valid image."]
                });
        }

        var webRoot = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        var salonDirectory = Path.Combine(webRoot, "uploads", salonId.ToString(global::System.Globalization.CultureInfo.InvariantCulture));
        var destinationDirectory = Path.Combine(salonDirectory, normalizedPurpose);
        var uploadLock = SalonUploadLocks.GetOrAdd(salonId, _ => new SemaphoreSlim(1, 1));

        await uploadLock.WaitAsync(token);
        try
        {
            ImageCompression.CompressedImage compressed;
            try
            {
                using var input = new MemoryStream((int)file.Length);
                await file.CopyToAsync(input, token);
                compressed = ImageCompression.Compress(input.ToArray(), extension, normalizedPurpose == "salon");
            }
            catch (InvalidDataException exception)
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["file"] = [exception.Message]
                });
            }

            Directory.CreateDirectory(destinationDirectory);
            var salonUsage = CalculateUsage(salonDirectory, SearchOption.AllDirectories);
            var purposeUsage = CalculateUsage(destinationDirectory, SearchOption.TopDirectoryOnly);

            if (salonUsage.Bytes + compressed.Bytes.Length > MaximumSalonUploadBytes)
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status413PayloadTooLarge,
                    title: "Salon media quota exceeded",
                    detail: "The salon has reached its 250 MB media storage quota.");
            }

            var purposeLimit = normalizedPurpose == "service"
                ? MaximumServiceUploadBytes
                : MaximumPurposeUploadBytes;
            if (purposeUsage.Bytes + compressed.Bytes.Length > purposeLimit ||
                purposeUsage.FileCount >= MaximumPurposeFileCount)
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status413PayloadTooLarge,
                    title: "Media category quota exceeded",
                    detail: $"This image category is limited to {purposeLimit / 1024 / 1024} MB or {MaximumPurposeFileCount} files.");
            }

            var fileName = $"{Convert.ToHexString(global::System.Security.Cryptography.RandomNumberGenerator.GetBytes(16))}{compressed.Extension}";
            var destination = Path.Combine(destinationDirectory, fileName);
            var temporary = destination + ".tmp";
            try
            {
                await File.WriteAllBytesAsync(temporary, compressed.Bytes, token);
                File.Move(temporary, destination);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }

            var relativeDirectory = Path.Combine(
                "uploads",
                salonId.ToString(global::System.Globalization.CultureInfo.InvariantCulture),
                normalizedPurpose);
            var path = $"/{relativeDirectory.Replace(Path.DirectorySeparatorChar, '/')}/{fileName}";
            var url = $"{context.Request.Scheme}://{context.Request.Host}{path}";
            return Results.Ok(new { path, url, fileName, Length = compressed.Bytes.Length, compressed.ContentType });
        }
        finally
        {
            uploadLock.Release();
        }
    }

    // Share the exact authorization rule with security regression tests.
    // The caller still checks that the purpose itself is supported.
    public static bool IsPurposeAuthorized(string purpose, IEnumerable<string> permissions)
    {
        if (!PurposePermissions.TryGetValue(purpose, out var required))
            return false;

        var granted = permissions.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return required.Any(granted.Contains);
    }

    private static bool TryConsumeUploadPermit(
        string key,
        DateTime nowUtc,
        out int retryAfterSeconds)
    {
        var requests = UploadWindows.GetOrAdd(key, _ => new Queue<DateTime>());
        lock (requests)
        {
            var cutoff = nowUtc - UploadRateWindow;
            while (requests.Count > 0 && requests.Peek() <= cutoff)
            {
                requests.Dequeue();
            }

            if (requests.Count >= MaximumUploadsPerWindow)
            {
                var nextPermitUtc = requests.Peek() + UploadRateWindow;
                retryAfterSeconds = Math.Max(
                    1,
                    (int)Math.Ceiling((nextPermitUtc - nowUtc).TotalSeconds));
                return false;
            }

            requests.Enqueue(nowUtc);
            retryAfterSeconds = 0;
            return true;
        }
    }

    private static (long Bytes, int FileCount) CalculateUsage(
        string directory,
        SearchOption searchOption)
    {
        if (!Directory.Exists(directory)) return (0, 0);

        long bytes = 0;
        var fileCount = 0;
        foreach (var path in Directory.EnumerateFiles(directory, "*", searchOption))
        {
            var file = new FileInfo(path);
            bytes += file.Length;
            fileCount += 1;
        }

        return (bytes, fileCount);
    }

    private static async Task<bool> HasValidSignatureAsync(
        IFormFile file,
        string extension,
        CancellationToken token)
    {
        var header = new byte[12];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAsync(header.AsMemory(0, header.Length), token);
        return extension switch
        {
            ".jpg" => read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => read >= 8 && header.AsSpan(0, 8).SequenceEqual(new byte[]
            {
                0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A
            }),
            ".webp" => read >= 12 &&
                       header.AsSpan(0, 4).SequenceEqual("RIFF"u8) &&
                       header.AsSpan(8, 4).SequenceEqual("WEBP"u8),
            _ => false
        };
    }
}
