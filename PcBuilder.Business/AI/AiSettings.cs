using Microsoft.Extensions.Configuration;

namespace PcBuilder.Business.AI;

/// <summary>
/// Configuration settings for Google Gemini AI integration.
/// Supports binding from the <c>Gemini</c> section (with fallback to <c>AiSettings</c> for backward compatibility).
/// </summary>
public sealed class AiSettings
{
    public const string DefaultModel = "gemini-3.5-flash-lite";
    public const int DefaultTimeoutSeconds = 20;

    public string ApiKey { get; set; } = string.Empty;

    public string Model { get; set; } = DefaultModel;

    public int TimeoutSeconds { get; set; } = DefaultTimeoutSeconds;

    /// <summary>
    /// Returns true when a non-empty, non-placeholder Gemini API key is configured.
    /// </summary>
    public bool HasValidApiKey()
    {
        if (string.IsNullOrWhiteSpace(ApiKey))
        {
            return false;
        }

        var trimmed = ApiKey.Trim();
        return !trimmed.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase) &&
               !string.Equals(trimmed, "REPLACE_ME", StringComparison.OrdinalIgnoreCase) &&
               !string.Equals(trimmed, "TODO", StringComparison.OrdinalIgnoreCase);
    }

    public static AiSettings FromConfiguration(IConfiguration? configuration)
    {
        var settings = new AiSettings();
        if (configuration is null)
        {
            return settings;
        }

        var geminiSection = configuration.GetSection("Gemini");
        var legacySection = configuration.GetSection("AiSettings");

        var apiKey = FirstNonPlaceholder(
            geminiSection["ApiKey"],
            legacySection["ApiKey"],
            Environment.GetEnvironmentVariable("GEMINI_API_KEY"));

        var model = FirstNonEmpty(
            geminiSection["Model"],
            legacySection["Model"],
            DefaultModel);

        var timeoutRaw = FirstNonEmpty(
            geminiSection["TimeoutSeconds"],
            legacySection["TimeoutSeconds"]);

        settings.ApiKey = apiKey;
        settings.Model = model;
        settings.TimeoutSeconds = int.TryParse(timeoutRaw, out var parsedTimeout) && parsedTimeout > 0
            ? parsedTimeout
            : DefaultTimeoutSeconds;

        return settings;
    }

    private static string FirstNonPlaceholder(params string?[] candidates)
    {
        foreach (var candidate in candidates)
        {
            if (string.IsNullOrWhiteSpace(candidate))
            {
                continue;
            }

            var trimmed = candidate.Trim();
            if (!trimmed.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase))
            {
                return trimmed;
            }
        }

        return candidates.FirstOrDefault(c => !string.IsNullOrWhiteSpace(c))?.Trim() ?? string.Empty;
    }

    private static string FirstNonEmpty(params string?[] candidates)
    {
        foreach (var candidate in candidates)
        {
            if (!string.IsNullOrWhiteSpace(candidate))
            {
                return candidate.Trim();
            }
        }

        return string.Empty;
    }
}
