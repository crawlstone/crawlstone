using FluentValidation;

namespace Crawlstone.Engine.Features.Scraping.Requests;

internal static class ProblemRule
{
    /// <summary>
    /// Refuses a value with the sentence <paramref name="problemOf"/> answers, <c>null</c> for one without a problem.
    /// </summary>
    public static IRuleBuilderOptionsConditions<T, TValue> HasNoProblem<T, TValue>(
        this IRuleBuilder<T, TValue> rule, Func<TValue, string?> problemOf) =>
        rule.Custom((value, context) =>
        {
            if (problemOf(value) is { } problem) context.AddFailure(problem);
        });
}
