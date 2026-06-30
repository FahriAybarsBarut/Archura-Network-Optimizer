namespace ArchuraNetworkOptimizer.Utilities;

public static class StatisticsCalculator
{
    public static double Average(IReadOnlyList<double> values) =>
        values.Count == 0 ? 0 : values.Average();

    public static double Min(IReadOnlyList<double> values) =>
        values.Count == 0 ? 0 : values.Min();

    public static double Max(IReadOnlyList<double> values) =>
        values.Count == 0 ? 0 : values.Max();

    public static double Jitter(IReadOnlyList<double> values)
    {
        if (values.Count < 2)
        {
            return 0;
        }

        var deltas = new List<double>(values.Count - 1);
        for (var i = 1; i < values.Count; i++)
        {
            deltas.Add(Math.Abs(values[i] - values[i - 1]));
        }

        return deltas.Average();
    }
}
