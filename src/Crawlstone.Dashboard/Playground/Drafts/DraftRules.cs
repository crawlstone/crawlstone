using FluentValidation;

namespace Crawlstone.Dashboard.Playground.Drafts;

// Rules the fields of several drafts share
internal static class DraftRules
{
    extension<T>(IRuleBuilder<T, string> rule)
    {
        public IRuleBuilderOptions<T, string> WholeNumber() =>
            rule
                .Must(text => string.IsNullOrWhiteSpace(text) || DraftText.NumberOf(text) is not null)
                .WithMessage("Enter a whole number.");
    }
}
