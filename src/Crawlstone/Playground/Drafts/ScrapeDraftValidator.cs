using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Fetching;
using FluentValidation;

namespace Crawlstone.Playground.Drafts;

// What is wrong with a scrape as typed, by the field of the API it goes into
internal sealed class ScrapeDraftValidator : AbstractValidator<ScrapeDraft>
{
    public ScrapeDraftValidator()
    {
        RuleLevelCascadeMode = CascadeMode.Stop;

        RuleFor(draft => draft.Url)
            .NotEmpty()
            .WithMessage("Enter an address, such as example.com.")
            .Must(url => ScrapeDraft.AddressOf(url) is not null)
            .WithMessage("This is no web address. Check it for typing errors.")
            .OverridePropertyName("url");

        RuleFor(draft => draft.Formats)
            .NotEmpty()
            .WithMessage("Choose at least one format.")
            .OverridePropertyName("formats");

        When(draft => draft.Formats.Contains(ResultFormat.Json), JsonRules);

        RuleFor(draft => draft.WaitMs)
            .WholeNumber()
            .OverridePropertyName("browser.waitForMs");

        RuleForEach(draft => draft.Actions)
            .SetValidator(new ActionDraftValidator())
            .OverridePropertyName("actions");

        RuleFor(draft => draft.Mode)
            .Must((draft, mode) => mode is not BrowserMode.Never || !draft.NeedsBrowser())
            .WithMessage("Waits, actions and screenshots need the browser. Choose another mode.")
            .OverridePropertyName("browser.mode");

        RuleFor(draft => draft.Headers)
            .Must(text => ScrapeDraft.HeadersOf(text).Count == DraftText.LinesOf(text).Length)
            .WithMessage("Write each header once, a line for each: Name: value.")
            .OverridePropertyName("request.headers");

        RuleFor(draft => draft.TimeoutMs)
            .WholeNumber()
            .OverridePropertyName("request.timeoutMs");

        RuleFor(draft => draft.MaxPages)
            .WholeNumber()
            .OverridePropertyName("documents.maxPages");
    }

    private void JsonRules()
    {
        RuleFor(draft => draft.JsonPrompt)
            .Must((draft, prompt) => SaysWhatToRead(prompt, draft.JsonSchema))
            .WithMessage("Say what to read out of the page, here or as a schema.")
            .OverridePropertyName(ScrapeDraft.PromptField);

        RuleFor(draft => draft.JsonSchema)
            .Custom((text, context) =>
            {
                ScrapeDraft.SchemaOf(text, out var problem);
                if (problem is not null) context.AddFailure(ScrapeDraft.SchemaField, problem);
            });
    }

    private static bool SaysWhatToRead(string prompt, string schema) =>
        DraftText.OrNull(prompt) is not null || DraftText.OrNull(schema) is not null;
}
