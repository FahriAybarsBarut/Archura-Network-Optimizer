using ArchuraNetworkOptimizer.Models;

namespace ArchuraNetworkOptimizer.Services;

public sealed class OperatorRecommendationEngine
{
    public OperatorRecommendationReport BuildReport(
        OperatorProfile profile,
        NetworkHealthReport healthReport,
        IReadOnlyList<DnsBenchmarkResult> dnsResults,
        MtuTestResult mtuResult,
        BufferbloatReport bufferbloatReport,
        CgnatDetectionResult cgnatResult,
        IReadOnlyList<string> activeDpiOrTunnelServices,
        NetworkGoal goal,
        PacketLossAnalysis? packetLossAnalysis = null)
    {
        var actions = new List<OperatorRecommendedAction>();
        var summaryParts = new List<string>();

        var bestDns = SelectBestDns(dnsResults);
        var dnsStable = DnsBenchmarkService.IsStableEnoughForAutomaticSwitch(dnsResults);

        var recommendedDns = dnsStable && bestDns is not null
            ? $"{bestDns.ProviderName} ({bestDns.PrimaryDns}, {bestDns.SecondaryDns})"
            : "DNS benchmark tutarsiz veya dusuk guvenli. Otomatik degisim yerine manuel onay + tekrar test onerilir.";

        var recommendedMtuAction = BuildMtuAction(profile, mtuResult);
        var recommendedTcpProfile = BuildTcpProfile(profile, goal);
        var recommendedDpiMode = goal == NetworkGoal.Gaming
            ? "Sistem geneli bypass yerine uygulama bazli split tunneling"
            : "Gereksiz proxy/tunel katmanlarini kapatarak daha direkt routing";

        if (goal == NetworkGoal.Gaming)
        {
            actions.Add(new OperatorRecommendedAction
            {
                Id = "dpi-split-tunnel",
                Title = "Split tunneling kullan",
                Description = "Oyun hedefinde sistem geneli bypass yerine uygulama bazli tunelleme daha stabil olabilir.",
                Impact = RecommendationImpact.High,
                Risk = RiskLevel.Low,
                Reversible = true,
                RequiresAdmin = false,
                Steps = new[]
                {
                    "Oyun istemcisi/discord gibi gerekli uygulamalari tunelden gecir.",
                    "Tarayici ve arka plan uygulamalarini normal rotada birak."
                },
                RollbackSteps = new[]
                {
                    "Split tunneling ayarlarini kaldir ve onceki profile don."
                }
            });
        }

        if (packetLossAnalysis is not null)
        {
            if (packetLossAnalysis.GatewayPacketLossPercent > 0.5)
            {
                summaryParts.Add("Gateway tarafinda paket kaybi tespit edildi. Sorun buyuk olasilikla yerel ag/Wi-Fi/modem kaynakli.");
                actions.Add(new OperatorRecommendedAction
                {
                    Id = "local-network-fix",
                    Title = "Yerel agi iyilestir",
                    Description = "DNS/TCP degisimi ana cozum degil; once yerel ag kalitesini iyilestirmek gerekir.",
                    Impact = RecommendationImpact.High,
                    Risk = RiskLevel.Low,
                    Reversible = true,
                    RequiresAdmin = false,
                    Steps = new[]
                    {
                        "Gateway ping testini kablolu baglantida tekrar et.",
                        "Router firmware ve kablo/sinyal kalitesini kontrol et.",
                        "Wi-Fi kullaniyorsan kanal kalabaligini azalt."
                    },
                    RollbackSteps = Array.Empty<string>()
                });
            }
            else if (packetLossAnalysis.ExternalPacketLossPercent > 0.5)
            {
                summaryParts.Add("Gateway temiz, dis hedefte kayip var. ISP routing veya hedef servis/CDN kaynakli olabilir.");
            }
        }

        if (cgnatResult.IsLikelyCgnat)
        {
            summaryParts.Add("CGNAT olasiligi yuksek. NAT type ve port yonlendirme sorunlari gorulebilir.");
            actions.Add(new OperatorRecommendedAction
            {
                Id = "cgnat-warning",
                Title = "CGNAT konusunda operator ile gorus",
                Description = "Public/statik IP talebi, NAT type ve P2P baglanti sorunlarini azaltabilir.",
                Impact = RecommendationImpact.Medium,
                Risk = RiskLevel.Low,
                Reversible = true,
                RequiresAdmin = false,
                Steps = cgnatResult.Warnings,
                RollbackSteps = Array.Empty<string>()
            });
        }

        if (bufferbloatReport.SuspectedBufferbloat)
        {
            summaryParts.Add("Bufferbloat supheleniliyor. Router seviyesinde SQM/QoS adimlari onceliklidir.");
            actions.Add(new OperatorRecommendedAction
            {
                Id = "bufferbloat-sqm",
                Title = "Router SQM/QoS optimize et",
                Description = "Bu sorun Windows tarafinda tamamen cozulmez; router tarafi SQM/CAKE/FQ-CoDel gerekebilir.",
                Impact = RecommendationImpact.High,
                Risk = RiskLevel.Low,
                Reversible = true,
                RequiresAdmin = false,
                Steps = bufferbloatReport.Recommendations,
                RollbackSteps = Array.Empty<string>()
            });
        }

        if (ShouldAvoidAggressiveForMobile(profile))
        {
            summaryParts.Add("Mobil profilde agresif MTU/TCP degisiklikleri onerilmez.");
        }

        if (activeDpiOrTunnelServices.Count > 0)
        {
            summaryParts.Add("Aktif DPI/tunel servisleri algilandi; oyun ve throughput profilleriyle cakisma olabilir.");
        }

        if (dnsStable && bestDns is not null)
        {
            actions.Add(new OperatorRecommendedAction
            {
                Id = "dns-apply",
                Title = "Benchmark kazanan DNS'i uygula",
                Description = "Degisiklik kullanici onayi ve rollback ile uygulanmalidir.",
                Impact = RecommendationImpact.Medium,
                Risk = RiskLevel.Low,
                Reversible = true,
                RequiresAdmin = true,
                Steps = new[]
                {
                    $"DNS'i {bestDns.PrimaryDns} / {bestDns.SecondaryDns} olarak ayarla.",
                    "Gecmis DNS ayarlarini kaydet.",
                    "Sorun olursa DHCP moduna don."
                },
                RollbackSteps = new[]
                {
                    "DNS'i onceki degerlere veya DHCP'ye geri al."
                }
            });
        }

        var wifiWarning = healthReport.ConnectionType.Contains("Wireless", StringComparison.OrdinalIgnoreCase)
            ? "Wi-Fi kullaniminda sinyal gucu ve kanal kalabaligi gecikmeyi etkileyebilir. Ethernet onceliklidir."
            : "Baglanti Ethernet veya benzeri gorunuyor.";

        var gameNotes = MergeNotes(profile.GamingNotes, goal == NetworkGoal.Gaming
            ? ["Oyun sunuculari ICMP yanitlamiyorsa TCP connect latency fallback kullanin."]
            : []);

        var downloadNotes = MergeNotes(profile.DownloadNotes, goal is NetworkGoal.Download or NetworkGoal.Upload
            ? ["Throughput testi sirasinda aktif tunel/proxy katmanlarini raporlayin."]
            : []);

        return new OperatorRecommendationReport
        {
            SelectedOperatorProfile = profile.DisplayName,
            Goal = goal,
            Summary = summaryParts.Count == 0
                ? "Canli diagnostiklere gore kritik bir anomali tespit edilmedi. Degisiklikler yine de dry-run ile uygulanmali."
                : string.Join(" ", summaryParts),
            RecommendedDns = recommendedDns,
            RecommendedMtuAction = recommendedMtuAction,
            RecommendedTcpProfile = recommendedTcpProfile,
            RecommendedDpiMode = recommendedDpiMode,
            CgnatWarning = cgnatResult.IsLikelyCgnat
                ? "CGNAT uygulama tarafindan kaldirilamaz; operator ile public/static IP secenegi gorusulebilir."
                : "CGNAT icin guclu bir bulgu yok.",
            BufferbloatWarning = bufferbloatReport.SuspectedBufferbloat
                ? "Bufferbloat sorunu router QoS/SQM gerektirebilir."
                : "Belirgin bufferbloat bulgusu yok.",
            WifiWarning = wifiWarning,
            GameSpecificNotes = gameNotes,
            DownloadSpecificNotes = downloadNotes,
            Actions = actions,
            RollbackPlan = BuildRollbackPlan(actions)
        };
    }

    private static DnsBenchmarkResult? SelectBestDns(IReadOnlyList<DnsBenchmarkResult> dnsResults)
    {
        return dnsResults
            .Where(r => r.SuccessRate > 0)
            .OrderByDescending(r => r.Score)
            .ThenByDescending(r => r.ConsistencyScore)
            .ThenBy(r => r.AverageResolveMs)
            .FirstOrDefault();
    }

    private static string BuildMtuAction(OperatorProfile profile, MtuTestResult mtuResult)
    {
        if (ShouldAvoidAggressiveForMobile(profile))
        {
            return "Mobil profil: MTU degisikligi varsayilan olarak onerilmez. Yalnizca test sonucu ve kullanici onayi ile degerlendirin.";
        }

        if (profile.MtuStrategy == MtuStrategy.DoNotChangeWithoutTest || profile.MtuStrategy == MtuStrategy.TestAndSuggest)
        {
            return mtuResult.FragmentationDetected
                ? $"Path MTU testi parcalanma gosterdigi icin {mtuResult.RecommendedMtu} degeri test-first yaklasimiyla onerilir."
                : "MTU degistirmeden once test devam etmeli. Rastgele deger yazmayin.";
        }

        return mtuResult.FragmentationDetected
            ? $"MTU uyumsuzlugu suphelisi: onerilen deger {mtuResult.RecommendedMtu} (kullanici onayli)."
            : "MTU simdilik mevcut degerde kalabilir.";
    }

    private static string BuildTcpProfile(OperatorProfile profile, NetworkGoal goal)
    {
        if (ShouldAvoidAggressiveForMobile(profile))
        {
            return "Conservative Mobile Profile (agresif TCP kapali, test-first).";
        }

        return goal switch
        {
            NetworkGoal.Gaming => "Gaming Low Latency",
            NetworkGoal.Download => "Download/Upload Throughput",
            NetworkGoal.Upload => "Download/Upload Throughput",
            NetworkGoal.Discord => "Discord Stability",
            _ => "Balanced Safe Profile"
        };
    }

    private static bool ShouldAvoidAggressiveForMobile(OperatorProfile profile) =>
        profile.Category.Contains(OperatorCategory.Mobile);

    private static IReadOnlyList<string> MergeNotes(IReadOnlyList<string> primary, IReadOnlyList<string> secondary) =>
        primary.Concat(secondary).Distinct().ToArray();

    private static IReadOnlyList<string> BuildRollbackPlan(IEnumerable<OperatorRecommendedAction> actions)
    {
        var rollback = actions.SelectMany(a => a.RollbackSteps).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct().ToList();
        if (rollback.Count == 0)
        {
            rollback.Add("Degisiklikleri varsayilan Windows profiline donus ile geri alin.");
        }

        return rollback;
    }
}
