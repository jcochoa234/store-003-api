namespace Store003Api.Api.Settings;

public sealed class CorsSettings
{
    public const string SectionName = "CorsSettings";

    /// <summary>
    /// List of allowed origins. Use ["*"] to allow all (Development only).
    /// In Production, specify explicit origins: ["https://app.mydomain.com"].
    /// </summary>
    public string[] AllowedOrigins { get; init; } = [];
}
