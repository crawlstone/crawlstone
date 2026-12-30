using Crawlstone.Engine.Activity.Log;
using Crawlstone.Engine.Jobs.ValueObjects;
using Crawlstone.Ui.Foundations.Icons;
using Crawlstone.Ui.Foundations.Indicators;

namespace Crawlstone.Dashboard.Formats;

/// <summary>
/// The color and icon of what was asked for: what reads pages it was given, follows links, searches or lists a site.
/// </summary>
public static class KindLooks
{
    extension(RequestKind kind)
    {
        public Hue Hue =>
            kind switch
            {
                RequestKind.Scrape or RequestKind.Batch or RequestKind.JobPage or RequestKind.Parse => Hue.Lava,
                RequestKind.Search => Hue.Teal,
                RequestKind.Crawl => Hue.Violet,
                RequestKind.Map => Hue.Rose,
                _ => Hue.Neutral
            };

        public IconName Icon =>
            kind switch
            {
                RequestKind.Batch => IconName.List,
                RequestKind.JobPage => IconName.File,
                RequestKind.Search => IconName.Search,
                RequestKind.Crawl => IconName.Layers,
                RequestKind.Map => IconName.Link,
                _ => IconName.FileText
            };
    }

    extension(JobKind kind)
    {
        public RequestKind Request =>
            kind switch
            {
                JobKind.Batch => RequestKind.Batch,
                _ => RequestKind.Crawl
            };
    }
}
