namespace Store003Api.Api.Settings;

public sealed class JwtSettings
{
    public const string SectionName = "JwtSettings";

    public string Authority { get; init; } = string.Empty;
    public string Audience { get; init; } = string.Empty;
    public bool RequireHttpsMetadata { get; init; }
}
