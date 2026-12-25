using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Content;

public sealed class ContentLimitsOptionsValidator : SettingsValidator<ContentLimitsOptions>
{
    public ContentLimitsOptionsValidator() : base(ContentLimitsOptions.Section)
    {
        RuleFor(options => options.ParallelDocuments).Between(1, 256);
        RuleFor(options => options.MaxDocumentPages).Between(1, 10_000);
        RuleFor(options => options.MaxMarkdownMegabytes).Between(1, 100);
    }
}
