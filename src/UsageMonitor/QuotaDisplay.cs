using System.Globalization;

namespace UsageMonitor;

// Quota bars and percentages show what is LEFT: a full bar at 100%, draining to an all-grey track
// at 0%. usage-api's windows carry the share used (UsageApiService turns Antigravity's
// remaining_percent into used) and the pace target as expected *used*. This is the one place that
// converts them; the popup keeps used values for its "is it full" checks and passes them here to draw.
internal static class QuotaDisplay
{
    public static double Left(double used) => Math.Clamp(100 - used, 0, 100);

    public static double? ExpectedLeft(double? expectedUsed) =>
        expectedUsed is double e && double.IsFinite(e) ? Math.Clamp(100 - e, 0, 100) : null;

    // Providers can report usage past the limit (e.g. 112%); that still reads 0% left, flagged as over.
    public static bool Over(double used) => used > 100;

    public static bool Empty(double used) => Left(used) <= 0;

    // The pace tick marks expected left on the same axis as the fill. It is hidden once nothing is left
    // (the track is all grey) and at the ends of the track, where it would only look like a border.
    public static double? TickLeft(double used, double? expectedUsed) =>
        !Empty(used) && ExpectedLeft(expectedUsed) is double e && e > 0 && e < 100 ? e : null;

    public static string Percent(double value) => value.ToString("0", CultureInfo.InvariantCulture) + "%";

    public static string Tooltip(double used, double? expectedUsed)
    {
        if (Over(used))
            return $"0% left: over the limit ({used.ToString("0.#", CultureInfo.InvariantCulture)}% used)";
        var text = $"{Percent(Left(used))} left ({Percent(Math.Max(0, used))} used)";
        if (!Empty(used) && ExpectedLeft(expectedUsed) is double e)
            text += $"\nExpected {Percent(e)} left at an even pace";
        return text;
    }
}
