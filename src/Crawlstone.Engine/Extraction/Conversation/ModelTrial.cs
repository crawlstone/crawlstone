using Crawlstone.Engine.Extraction.Options;
using Crawlstone.Engine.Settings;
using Crawlstone.Engine.Settings.Results;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Extraction.Conversation;

// Tries the server's own model from the settings
internal sealed class ModelTrial(IPageExtractors extractors, IOptionsMonitor<LlmOptions> options) : ISettingsTest
{
    public string Section => LlmOptions.Section;

    public string Name => "model";

    public bool IsReady => options.CurrentValue.NamesModel();

    public async Task<SettingsTestResult> RunAsync(CancellationToken cancellationToken)
    {
        var result = await extractors.TryAsync(options.CurrentValue, cancellationToken);

        return new SettingsTestResult(result.Succeeded, result.Message);
    }
}
