using Jellyfin.Plugin.Julekalender.Configuration;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace Jellyfin.Plugin.Julekalender;

/// <summary>Opens one episode of a Christmas calendar (julekalender) per day in December.</summary>
public class Plugin : BasePlugin<PluginConfiguration>, IHasWebPages
{
    public Plugin(IApplicationPaths applicationPaths, IXmlSerializer xmlSerializer)
        : base(applicationPaths, xmlSerializer)
    {
        Instance = this;
    }

    public static Plugin? Instance { get; private set; }

    public override string Name => "Julekalender";

    public override Guid Id => Guid.Parse("4c1a7d3e-9b62-4f0e-8d15-2a6e5c0b9f71");

    public override string Description => "Opens one episode of a Christmas calendar series per day in December and hides the episodes that are not due yet.";

    public IEnumerable<PluginPageInfo> GetPages()
    {
        return new[]
        {
            new PluginPageInfo
            {
                Name = "Julekalender",
                EmbeddedResourcePath = GetType().Namespace + ".Web.configPage.html"
            }
        };
    }
}
