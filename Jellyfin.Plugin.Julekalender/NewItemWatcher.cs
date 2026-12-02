using MediaBrowser.Controller.Library;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.Julekalender;

public sealed class NewItemWatcher : IHostedService
{
    private readonly ILibraryManager _libraryManager;
    private readonly JulekalenderService _service;
    private readonly ILogger<NewItemWatcher> _logger;

    public NewItemWatcher(ILibraryManager libraryManager, JulekalenderService service, ILogger<NewItemWatcher> logger)
    {
        _libraryManager = libraryManager;
        _service = service;
        _logger = logger;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _libraryManager.ItemAdded += OnItemAdded;
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _libraryManager.ItemAdded -= OnItemAdded;
        return Task.CompletedTask;
    }

    private void OnItemAdded(object? sender, ItemChangeEventArgs e)
    {
        var item = e.Item;
        _ = Task.Run(async () =>
        {
            try
            {
                await _service.ApplyToItemAsync(item, CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Julekalender: could not evaluate new item {Name}", item.Name);
            }
        });
    }
}
