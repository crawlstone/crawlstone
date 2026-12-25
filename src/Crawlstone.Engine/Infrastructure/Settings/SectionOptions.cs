using FluentValidation;
using FluentValidation.Results;

namespace Crawlstone.Engine.Infrastructure.Settings;

public sealed class SectionOptions<TOptions>(EditableSection section, IValidator<TOptions> validator) : ISectionOptions
    where TOptions : class, new()
{
    public EditableSection Section => section;

    public string DefaultOf(EditableSetting setting) =>
        typeof(TOptions).GetProperty(setting.Name)?.GetValue(new TOptions()) as string
        ?? throw new InvalidOperationException($"{typeof(TOptions)} has no text property {setting.Name}");

    public IReadOnlyList<ValidationFailure> Check(IReadOnlyDictionary<string, string?> values)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();

        var options = configuration
            .GetSection(section.Key)
            .Get<TOptions>() ?? new TOptions();

        return validator.Validate(options).Errors;
    }
}
