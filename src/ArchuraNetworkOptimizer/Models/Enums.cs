namespace ArchuraNetworkOptimizer.Models;

public enum RiskLevel
{
    Low,
    Medium,
    High
}

public enum OperatorCategory
{
    Fixed,
    Mobile,
    Fiber,
    VDSL,
    DOCSIS,
    CGNATLikely
}

public enum DohPreference
{
    Auto,
    PreferOn,
    PreferOff,
    TestFirst
}

public enum Ipv6Recommendation
{
    Auto,
    PreferOn,
    PreferOff,
    TestFirst
}

public enum MtuStrategy
{
    DoNotChangeWithoutTest,
    TestAndSuggest,
    FiberDefault,
    VdslPppoeLikely,
    DocsisDefault,
    MobileDefault
}

public enum NetworkGoal
{
    Gaming,
    Download,
    Upload,
    Discord,
    Balanced
}

public enum RecommendationImpact
{
    Low,
    Medium,
    High
}
