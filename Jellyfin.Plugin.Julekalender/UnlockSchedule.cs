using System.Globalization;
using System.Text.RegularExpressions;

namespace Jellyfin.Plugin.Julekalender;

/// <summary>Pure calendar rules, kept free of Jellyfin types so they can be unit tested.</summary>
public static partial class UnlockSchedule
{
    /// <summary>Highest episode number open on <paramref name="today"/>; int.MaxValue means all, 0 means none.</summary>
    public static int OpenUpTo(DateTime today, int lastDay, bool lockOutsideDecember)
    {
        lastDay = Math.Clamp(lastDay, 1, 31);
        if (today.Month == 12)
        {
            return today.Day >= lastDay ? int.MaxValue : today.Day;
        }

        return lockOutsideDecember ? 0 : int.MaxValue;
    }

    /// <summary>Today's date in the given IANA/Windows time zone, or the server's local date when it is empty or unknown.</summary>
    public static DateTime Today(DateTime utcNow, string? timeZone)
    {
        if (!string.IsNullOrWhiteSpace(timeZone))
        {
            try
            {
                var tz = TimeZoneInfo.FindSystemTimeZoneById(timeZone.Trim());
                return TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc), tz).Date;
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        return utcNow.ToLocalTime().Date;
    }

    /// <summary>Episode number from metadata, falling back to the file name (e.g. "Show - Ep07.mkv", "S01E07").</summary>
    public static int? EpisodeNumber(int? indexNumber, string? path)
    {
        if (indexNumber is int n && n > 0)
        {
            return n;
        }

        var name = Path.GetFileNameWithoutExtension(path ?? string.Empty);
        var m = EpisodeNumberRegex().Match(name);
        return m.Success ? int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) : null;
    }

    /// <summary>Default library match when no library is chosen.</summary>
    public static bool LooksLikeChristmasLibrary(string name)
        => new[] { "jul", "advent", "christmas", "xmas", "weihnacht" }
            .Any(w => name.Contains(w, StringComparison.OrdinalIgnoreCase));

    [GeneratedRegex(@"(?:\b(?:ep|episode|afsnit|avsnitt|folge|teil)\s*\.?\s*|(?<=\d)e|\be)(\d{1,2})(?!\d)", RegexOptions.IgnoreCase)]
    private static partial Regex EpisodeNumberRegex();
}
