using ArchuraNetworkOptimizer.Models;
using ArchuraNetworkOptimizer.Services;

namespace ArchuraNetworkOptimizer.Tests;

public sealed class OperatorProfileParserTests
{
    [Fact]
    public async Task LoadsTurkishOperatorProfilesAndValidatesVdslDefaults()
    {
        var path = ResolveOperatorProfilesPath();
        var service = new OperatorProfileService(path);

        var config = await service.LoadAsync();
        var profile = config.Profiles.Single(p => p.Id == "turk-telekom-vdsl");

        Assert.Equal("TR", config.Country);
        Assert.True(config.Profiles.Count >= 13);
        Assert.Equal(MtuStrategy.TestAndSuggest, profile.MtuStrategy);
        Assert.Contains(OperatorCategory.VDSL, profile.Category);
        Assert.Contains("DnsBenchmark", profile.SuggestedTests);
    }

    [Fact]
    public async Task AllProfilesShouldPassMinimumValidationRules()
    {
        var path = ResolveOperatorProfilesPath();
        var service = new OperatorProfileService(path);

        var config = await service.LoadAsync();
        foreach (var profile in config.Profiles)
        {
            var errors = service.ValidateProfile(profile);
            Assert.True(errors.Count == 0, $"Profile {profile.Id} has errors: {string.Join(", ", errors)}");
        }
    }

    private static string ResolveOperatorProfilesPath()
    {
        return Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..",
            "..",
            "..",
            "..",
            "..",
            "src",
            "ArchuraNetworkOptimizer",
            "Config",
            "operator_profiles_tr.json"));
    }
}
