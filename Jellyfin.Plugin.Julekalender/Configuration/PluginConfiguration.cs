using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.Julekalender.Configuration;

public class PluginConfiguration : BasePluginConfiguration
{
    /// <summary>Gets or sets the tag put on episodes that are not open yet. The chosen users get it as a blocked tag.</summary>
    public string LockTag { get; set; } = "julekalender-locked";

    /// <summary>Gets or sets the library (virtual folder) ids. Empty means every library whose name looks like a Christmas library.</summary>
    public string[] LibraryIds { get; set; } = Array.Empty<string>();

    /// <summary>Gets or sets the user ids the lock applies to. Empty means every user.</summary>
    public string[] UserIds { get; set; } = Array.Empty<string>();

    /// <summary>Gets or sets a value indicating whether every episode stays locked from January to November.</summary>
    public bool LockOutsideDecember { get; set; }

    /// <summary>Gets or sets the last calendar day; from this day on everything is open. Usually 24.</summary>
    public int LastDay { get; set; } = 24;

    /// <summary>Gets or sets the IANA time zone used to decide which day it is. Empty means the server's local time.</summary>
    public string TimeZone { get; set; } = string.Empty;
}
