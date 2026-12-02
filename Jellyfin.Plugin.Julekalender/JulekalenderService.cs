using System.Globalization;
using Jellyfin.Data;
using Jellyfin.Data.Enums;
using Jellyfin.Database.Implementations.Enums;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.Julekalender;

public sealed class JulekalenderService : IDisposable
{
    private readonly ILibraryManager _libraryManager;
    private readonly IUserManager _userManager;
    private readonly ILogger<JulekalenderService> _logger;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public JulekalenderService(ILibraryManager libraryManager, IUserManager userManager, ILogger<JulekalenderService> logger)
    {
        _libraryManager = libraryManager;
        _userManager = userManager;
        _logger = logger;
    }

    private static Configuration.PluginConfiguration Config => Plugin.Instance!.Configuration;

    private static string Tag => string.IsNullOrWhiteSpace(Config.LockTag) ? "julekalender-locked" : Config.LockTag.Trim();

    private static int OpenUpToNow()
        => UnlockSchedule.OpenUpTo(UnlockSchedule.Today(DateTime.UtcNow, Config.TimeZone), Config.LastDay, Config.LockOutsideDecember);

    public IReadOnlyList<(Guid Id, string Name)> CalendarLibraries()
    {
        var chosen = Config.LibraryIds.Where(s => !string.IsNullOrWhiteSpace(s)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return _libraryManager.GetVirtualFolders()
            .Where(f => chosen.Count > 0 ? chosen.Contains(f.ItemId) : UnlockSchedule.LooksLikeChristmasLibrary(f.Name))
            .Select(f => (Guid.Parse(f.ItemId), f.Name))
            .ToList();
    }

    public async Task RunAsync(IProgress<double>? progress, CancellationToken ct)
    {
        await _lock.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var tag = Tag;
            var today = UnlockSchedule.Today(DateTime.UtcNow, Config.TimeZone);
            var openUpTo = OpenUpToNow();

            await EnsureBlockedTagAsync(tag).ConfigureAwait(false);
            progress?.Report(10);

            var libraries = CalendarLibraries();
            int locked = 0, open = 0, changed = 0;

            var episodes = libraries.Count == 0
                ? new List<BaseItem>()
                : _libraryManager.GetItemList(new InternalItemsQuery
                {
                    IncludeItemTypes = new[] { BaseItemKind.Episode },
                    AncestorIds = libraries.Select(l => l.Id).ToArray(),
                    Recursive = true,
                    IsVirtualItem = false
                });

            // Episodes still tagged outside the chosen libraries (a library was deselected) are released.
            var tagged = _libraryManager.GetItemList(new InternalItemsQuery
            {
                IncludeItemTypes = new[] { BaseItemKind.Episode },
                Tags = new[] { tag },
                Recursive = true
            });

            var inScope = episodes.Select(e => e.Id).ToHashSet();
            var work = episodes.Concat(tagged.Where(t => !inScope.Contains(t.Id))).ToList();

            for (var i = 0; i < work.Count; i++)
            {
                ct.ThrowIfCancellationRequested();
                var ep = work[i];
                var number = UnlockSchedule.EpisodeNumber(ep.IndexNumber, ep.Path);
                var shouldLock = inScope.Contains(ep.Id) && number is int k && k > openUpTo;
                if (await SetTagAsync(ep, tag, shouldLock, ct).ConfigureAwait(false))
                {
                    changed++;
                }

                if (shouldLock)
                {
                    locked++;
                }
                else
                {
                    open++;
                }

                progress?.Report(10 + (90.0 * (i + 1) / Math.Max(1, work.Count)));
            }

            _logger.LogInformation(
                "Julekalender {Date}: open up to episode {OpenUpTo} in {Libraries}; {Open} open, {Locked} locked, {Changed} changed",
                today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                openUpTo == int.MaxValue ? "all" : openUpTo.ToString(CultureInfo.InvariantCulture),
                string.Join(", ", libraries.Select(l => l.Name)),
                open,
                locked,
                changed);
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>Evaluates a single new item so a freshly added episode is never visible ahead of time.</summary>
    public async Task ApplyToItemAsync(BaseItem item, CancellationToken ct)
    {
        if (item is not Episode)
        {
            return;
        }

        var libraries = CalendarLibraries().Select(l => l.Id).ToHashSet();
        if (libraries.Count == 0 || !item.GetAncestorIds().Any(libraries.Contains))
        {
            // Ancestors are not always resolvable this early; the scheduled task catches those.
            return;
        }

        var number = UnlockSchedule.EpisodeNumber(item.IndexNumber, item.Path);
        await SetTagAsync(item, Tag, number is int k && k > OpenUpToNow(), ct).ConfigureAwait(false);
    }

    public void Dispose() => _lock.Dispose();

    private async Task<bool> SetTagAsync(BaseItem item, string tag, bool locked, CancellationToken ct)
    {
        var tags = item.Tags ?? Array.Empty<string>();
        var has = tags.Contains(tag, StringComparer.OrdinalIgnoreCase);
        if (has == locked)
        {
            return false;
        }

        item.Tags = locked
            ? tags.Append(tag).ToArray()
            : tags.Where(t => !string.Equals(t, tag, StringComparison.OrdinalIgnoreCase)).ToArray();
        await _libraryManager.UpdateItemAsync(item, item.GetParent(), ItemUpdateType.MetadataEdit, ct).ConfigureAwait(false);
        _logger.LogDebug(
            "Julekalender: {Action} {Series} episode {Number} ({Name})",
            locked ? "locked" : "opened",
            (item as Episode)?.SeriesName,
            UnlockSchedule.EpisodeNumber(item.IndexNumber, item.Path),
            item.Name);
        return true;
    }

    private async Task EnsureBlockedTagAsync(string tag)
    {
        var chosen = Config.UserIds.Where(s => Guid.TryParse(s, out _)).Select(Guid.Parse).ToHashSet();
        foreach (var user in _userManager.GetUsers().ToList())
        {
            var applies = chosen.Count == 0 || chosen.Contains(user.Id);
            var blocked = user.GetPreference(PreferenceKind.BlockedTags) ?? Array.Empty<string>();
            var has = blocked.Contains(tag, StringComparer.OrdinalIgnoreCase);
            if (has == applies)
            {
                continue;
            }

            user.SetPreference(
                PreferenceKind.BlockedTags,
                applies
                    ? blocked.Append(tag).ToArray()
                    : blocked.Where(t => !string.Equals(t, tag, StringComparison.OrdinalIgnoreCase)).ToArray());
            await _userManager.UpdateUserAsync(user).ConfigureAwait(false);
            _logger.LogInformation("Julekalender: {Action} blocked tag {Tag} for {User}", applies ? "added" : "removed", tag, user.Username);
        }
    }
}
