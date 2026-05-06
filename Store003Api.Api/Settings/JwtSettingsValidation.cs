using Microsoft.Extensions.Options;

namespace Store003Api.Api.Settings;

/// <summary>
/// Validates <see cref="JwtSettings"/> on application startup.
/// The app will fail fast with a descriptive error rather than crashing at runtime.
/// </summary>
public sealed class JwtSettingsValidation : IValidateOptions<JwtSettings>
{
    public ValidateOptionsResult Validate(string? name, JwtSettings options)
    {
        var failures = new List<string>();

        if (string.IsNullOrWhiteSpace(options.Authority))
            failures.Add($"'{nameof(options.Authority)}' is required in JwtSettings.");

        if (string.IsNullOrWhiteSpace(options.Audience))
            failures.Add($"'{nameof(options.Audience)}' is required in JwtSettings.");

        return failures.Count > 0
            ? ValidateOptionsResult.Fail(failures)
            : ValidateOptionsResult.Success;
    }
}
