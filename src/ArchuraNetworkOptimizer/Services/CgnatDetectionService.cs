using System.Net;
using ArchuraNetworkOptimizer.Models;

namespace ArchuraNetworkOptimizer.Services;

public sealed class CgnatDetectionService(HttpClient? httpClient = null)
{
    private readonly HttpClient _httpClient = httpClient ?? new HttpClient { Timeout = TimeSpan.FromSeconds(5) };

    public async Task<string> GetPublicIpAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var ip = await _httpClient.GetStringAsync("https://api.ipify.org", cancellationToken).ConfigureAwait(false);
            return ip.Trim();
        }
        catch
        {
            return "Unknown";
        }
    }

    public CgnatDetectionResult Detect(string publicIp, string wanIp)
    {
        var warnings = new List<string>();
        var isPublicKnown = IPAddress.TryParse(publicIp, out var publicAddress);
        var isWanKnown = IPAddress.TryParse(wanIp, out var wanAddress);
        var matchedRange = string.Empty;
        var isPrivateOrShared = false;

        if (isWanKnown && wanAddress is not null)
        {
            if (InRange(wanAddress, "100.64.0.0", "100.127.255.255"))
            {
                isPrivateOrShared = true;
                matchedRange = "100.64.0.0/10";
            }
            else if (InRange(wanAddress, "10.0.0.0", "10.255.255.255"))
            {
                isPrivateOrShared = true;
                matchedRange = "10.0.0.0/8";
            }
            else if (InRange(wanAddress, "172.16.0.0", "172.31.255.255"))
            {
                isPrivateOrShared = true;
                matchedRange = "172.16.0.0/12";
            }
            else if (InRange(wanAddress, "192.168.0.0", "192.168.255.255"))
            {
                isPrivateOrShared = true;
                matchedRange = "192.168.0.0/16";
            }
        }

        var ipMismatch = isPublicKnown && isWanKnown && !publicAddress!.Equals(wanAddress);
        var likelyCgnat = isPrivateOrShared || ipMismatch;

        if (likelyCgnat)
        {
            warnings.Add("CGNAT ihtimali var. NAT type, port forwarding ve P2P baglantilar etkilenebilir.");
            warnings.Add("Uygulama CGNAT'i kaldiramaz. Operatorunuzden public/statik IP talebi gerekebilir.");
            warnings.Add("Bu sonuc kesin garanti degildir; operator politikalarina baglidir.");
        }
        else
        {
            warnings.Add("Belirgin CGNAT bulgusu yok, ancak kesinlik icin modem WAN IP degeri dogrulanmalidir.");
        }

        if (!isWanKnown)
        {
            warnings.Add("WAN IP otomatik okunamadi. Daha dogru sonuc icin modem WAN IP degerini manuel girin.");
        }

        return new CgnatDetectionResult
        {
            PublicIp = publicIp,
            WanIp = wanIp,
            IsLikelyCgnat = likelyCgnat,
            IsWanPrivateOrSharedAddress = isPrivateOrShared,
            MatchedAddressRange = matchedRange,
            Warnings = warnings,
            Summary = likelyCgnat
                ? "CGNAT olasiligi yuksek."
                : "CGNAT olasiligi dusuk."
        };
    }

    private static bool InRange(IPAddress ip, string startIp, string endIp)
    {
        var value = ToUInt(ip);
        var start = ToUInt(IPAddress.Parse(startIp));
        var end = ToUInt(IPAddress.Parse(endIp));
        return value >= start && value <= end;
    }

    private static uint ToUInt(IPAddress ip)
    {
        var bytes = ip.GetAddressBytes();
        if (BitConverter.IsLittleEndian)
        {
            Array.Reverse(bytes);
        }

        return BitConverter.ToUInt32(bytes, 0);
    }
}
