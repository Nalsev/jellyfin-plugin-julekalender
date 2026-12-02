using MediaBrowser.Model.Tasks;

namespace Jellyfin.Plugin.Julekalender;

public class JulekalenderTask : IScheduledTask
{
    private readonly JulekalenderService _service;

    public JulekalenderTask(JulekalenderService service)
    {
        _service = service;
    }

    public string Name => "Update Christmas calendars";

    public string Key => "JulekalenderUnlock";

    public string Description => "Opens today's Christmas calendar episode and hides the ones that are not due yet.";

    public string Category => "Julekalender";

    public Task ExecuteAsync(IProgress<double> progress, CancellationToken cancellationToken)
        => _service.RunAsync(progress, cancellationToken);

    public IEnumerable<TaskTriggerInfo> GetDefaultTriggers()
    {
        yield return new TaskTriggerInfo { Type = TaskTriggerInfoType.StartupTrigger };
        yield return new TaskTriggerInfo { Type = TaskTriggerInfoType.IntervalTrigger, IntervalTicks = TimeSpan.FromMinutes(15).Ticks };
    }
}
