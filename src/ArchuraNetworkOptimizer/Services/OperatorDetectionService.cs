using System.Text.Json;
using ArchuraNetworkOptimizer.Models;

namespace ArchuraNetworkOptimizer.Services;

public sealed class OperatorDetectionService(
    NetworkDiagnosticsService diagnosticsService,
    CgnatDetectionService cgnatDetectionService,
    HttpClient? httpClient = null)
{
    private static readonly IReadOnlyDictionary<string, string> OperatorKeywordMap =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["turk telekom"] = "Turk Telekom",
            ["ttnet"] = "Turk Telekom",
            ["turknet"] = "TurkNet",
            ["superonline"] = "Superonline",
            ["vodafone"] = "Vodafone",
            ["millenicom"] = "Millenicom",
            ["netspeed"] = "Netspeed",
            ["comnet"] = "Comnet",
            ["kablonet"] = "Kablonet",
            ["turkcell"] = "Turkcell"
        };

    private readonly NetworkDiagnosticsService _diagnosticsService = diagnosticsService;
    private readonly CgnatDetectionService _cgnatDetectionService = cgnatDetectionService;
    private readonly HttpClient _httpClient = httpClient ?? new HttpClient { Timeout = TimeSpan.FromSeconds(6) };

    public async Task<OperatorDetectionResult> DetectAsync(
        string? wanIp = null,
        CancellationToken cancellationToken = default)
    {
        var methods = new List<string>();
        var warnings = new List<string>();

        var publicIp = await _cgnatDetectionService.GetPublicIpAsync(cancellationToken).ConfigureAwait(false);
        methods.Add("PublicIPLookup");

        string asn = "Unknown";
        string org = "Unknown";
        if (!string.Equals(publicIp, "Unknown", StringComparison.OrdinalIgnoreCase))
        {
            var lookup = await LookupAsnAsync(publicIp, cancellationToken).ConfigureAwait(false);
            asn = lookup.Asn;
            org = lookup.Org;
            methods.Add("ASNLookup");
        }
        else
        {
            warnings.Add("Public IP tespit edilemedi. Otomatik operator algilama dusuk guvenle donebilir.");
        }

        var mappedOperator = MapOperatorFromAsnOrOrg(asn, org);
        if (mappedOperator == "Unknown")
        {
            warnings.Add("Operator otomatik olarak net tespit edilemedi. Manuel secim onerilir.");
        }

        var snapshot = _diagnosticsService.GetActiveNetworkSnapshot();
        methods.Add("AdapterHeuristic");

        var connectionGuess = GuessConnectionType(snapshot.ConnectionType);
        if (connectionGuess != "Unknown")
        {
            warnings.Add("Baglanti turu yalnizca tahmindir; kesin VDSL/Fiber/Mobil cikarimi yapilmaz.");
        }

        var wanValue = string.IsNullOrWhiteSpace(wanIp) ? "Unknown" : wanIp.Trim();
        var cgnat = _cgnatDetectionService.Detect(publicIp, wanValue);
        methods.Add("CGNATComparison");

        var confidence = CalculateConfidence(mappedOperator, asn, publicIp);

        warnings.AddRange(cgnat.Warnings.Take(1));

        return new OperatorDetectionResult
        {
            DetectedOperatorName = mappedOperator,
            Asn = asn,
            PublicIp = publicIp,
            WanIp = wanValue,
            IsLikelyCgnat = cgnat.IsLikelyCgnat,
            ConnectionTypeGuess = connectionGuess,
            ConfidenceScore = confidence,
            DetectionMethods = methods,
            Warnings = warnings.Distinct().ToArray()
        };
    }

    public string MapOperatorFromAsnOrOrg(string asn, string org)
    {
        var haystack = $"{asn} {org}".ToLowerInvariant();
        foreach (var pair in OperatorKeywordMap)
        {
            if (haystack.Contains(pair.Key, StringComparison.OrdinalIgnoreCase))
            {
                return pair.Value;
            }
        }

        return "Unknown";
    }

    private async Task<(string Asn, string Org)> LookupAsnAsync(string ip, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _httpClient.GetStringAsync($"https://ipwho.is/{ip}", cancellationToken).ConfigureAwait(false);
            using var document = JsonDocument.Parse(response);
            var root = document.RootElement;

            if (root.TryGetProperty("success", out var successProp) && successProp.GetBoolean())
            {
                var connection = root.TryGetProperty("connection", out var conn) ? conn : default;
                var asn = connection.ValueKind == JsonValueKind.Object && connection.TryGetProperty("asn", out var asnValue)
                    ? asnValue.GetInt32().ToString()
                    : "Unknown";

                var org = connection.ValueKind == JsonValueKind.Object && connection.TryGetProperty("org", out var orgValue)
                    ? orgValue.GetString() ?? "Unknown"
                    : "Unknown";

                return (asn, org);
            }
        }
        catch
        {
            // Graceful fallback.
        }

        return ("Unknown", "Unknown");
    }

    private static string GuessConnectionType(string adapterType)
    {
        if (adapterType.Contains("Wireless", StringComparison.OrdinalIgnoreCase) ||
            adapterType.Contains("Wlan", StringComparison.OrdinalIgnoreCase))
        {
            return "LikelyWiFi";
        }

        if (adapterType.Contains("Ethernet", StringComparison.OrdinalIgnoreCase))
        {
            return "LikelyEthernet";
        }

        return "Unknown";
    }

    private static double CalculateConfidence(string detectedOperator, string asn, string publicIp)
    {
        double confidence = 10;
        if (!string.Equals(detectedOperator, "Unknown", StringComparison.OrdinalIgnoreCase))
        {
            confidence += 55;
        }

        if (!string.Equals(asn, "Unknown", StringComparison.OrdinalIgnoreCase))
        {
            confidence += 20;
        }

        if (!string.Equals(publicIp, "Unknown", StringComparison.OrdinalIgnoreCase))
        {
            confidence += 15;
        }

        return Math.Clamp(confidence, 0, 100);
    }
}
