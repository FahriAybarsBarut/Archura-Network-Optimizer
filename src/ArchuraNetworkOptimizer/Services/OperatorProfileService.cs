using System.Text.Json;
using System.Text.Json.Serialization;
using ArchuraNetworkOptimizer.Models;

namespace ArchuraNetworkOptimizer.Services;

public sealed class OperatorProfileService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    static OperatorProfileService()
    {
        JsonOptions.Converters.Add(new JsonStringEnumConverter());
    }

    private readonly string _configPath;

    public OperatorProfileService(string configPath)
    {
        _configPath = configPath;
    }

    public async Task<OperatorProfilesConfig> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_configPath))
        {
            return new OperatorProfilesConfig
            {
                Disclaimer = "Operator profiles are starting presets only. Always run diagnostics before applying changes.",
                Profiles = Array.Empty<OperatorProfile>()
            };
        }

        await using var stream = File.OpenRead(_configPath);
        var config = await JsonSerializer.DeserializeAsync<OperatorProfilesConfig>(stream, JsonOptions, cancellationToken).ConfigureAwait(false);
        return config ?? new OperatorProfilesConfig();
    }

    public async Task SaveAsync(OperatorProfilesConfig config, CancellationToken cancellationToken = default)
    {
        await using var stream = File.Create(_configPath);
        await JsonSerializer.SerializeAsync(stream, config, JsonOptions, cancellationToken).ConfigureAwait(false);
    }

    public IReadOnlyList<string> ValidateProfile(OperatorProfile profile)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(profile.Id))
        {
            errors.Add("Id zorunludur.");
        }

        if (string.IsNullOrWhiteSpace(profile.DisplayName))
        {
            errors.Add("DisplayName zorunludur.");
        }

        if (profile.DefaultDnsCandidates.Count == 0)
        {
            errors.Add("En az bir varsayilan DNS adayi tanimlanmalidir.");
        }

        if (profile.Category.Count == 0)
        {
            errors.Add("En az bir operator category secilmelidir.");
        }

        return errors;
    }

    public OperatorProfile CreateCustomProfile(
        string displayName,
        IEnumerable<string> dnsCandidates,
        IEnumerable<OperatorCategory> categories)
    {
        return new OperatorProfile
        {
            Id = displayName.Trim().ToLowerInvariant().Replace(' ', '-'),
            DisplayName = displayName.Trim(),
            Category = categories.Distinct().ToArray(),
            DefaultDnsCandidates = dnsCandidates.Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
            AlternativeDnsCandidates = Array.Empty<string>(),
            DohPreference = DohPreference.TestFirst,
            Ipv6Recommendation = Ipv6Recommendation.TestFirst,
            MtuStrategy = MtuStrategy.TestAndSuggest,
            CommonIssues = new[]
            {
                "Bu profil custom olarak olusturuldu. Kesin performans vaadi yoktur."
            },
            SuggestedTests = new[]
            {
                "GatewayPing", "PacketLoss", "DnsBenchmark", "MtuDiscovery", "Bufferbloat"
            },
            RiskLevel = RiskLevel.Medium,
            LastUpdated = DateOnly.FromDateTime(DateTime.UtcNow.Date),
            SourceNotes = "User custom preset. Always validate with live diagnostics."
        };
    }

    public async Task<OperatorProfilesConfig> UpsertProfileAsync(
        OperatorProfile profile,
        CancellationToken cancellationToken = default)
    {
        var current = await LoadAsync(cancellationToken).ConfigureAwait(false);
        var profiles = current.Profiles.ToList();
        var index = profiles.FindIndex(p => string.Equals(p.Id, profile.Id, StringComparison.OrdinalIgnoreCase));

        if (index >= 0)
        {
            profiles[index] = profile;
        }
        else
        {
            profiles.Add(profile);
        }

        var updated = new OperatorProfilesConfig
        {
            Version = current.Version,
            Country = current.Country,
            Disclaimer = current.Disclaimer,
            LastUpdated = DateTime.UtcNow.ToString("yyyy-MM-dd"),
            Profiles = profiles
        };

        await SaveAsync(updated, cancellationToken).ConfigureAwait(false);
        return updated;
    }
}
