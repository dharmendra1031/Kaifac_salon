namespace KaifacSalon.Api.Configuration;

public sealed class CorsOptions
{
    public const string SectionName = "Cors";
    public const string AdminFrontendPolicy = "AdminFrontend";

    public string[] AllowedOrigins { get; init; } = [];
}
