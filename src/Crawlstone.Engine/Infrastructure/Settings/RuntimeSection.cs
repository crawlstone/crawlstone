using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;

namespace Crawlstone.Engine.Infrastructure.Settings;

/// <summary>
/// Builds a section's options in place of the framework's factory: bound from the configuration, then the dashboard's
/// overrides, then validated. The overrides stay out of `IConfiguration`, whose debug view prints every value.
/// </summary>
public sealed class RuntimeSection<TOptions>(
    IConfiguration configuration, IEnumerable<IConfigureOptions<TOptions>> setups,
    IEnumerable<IPostConfigureOptions<TOptions>> finishes, IEnumerable<IValidateOptions<TOptions>> validators)
    : IRuntimeSection, IOptionsFactory<TOptions>, IOptionsChangeTokenSource<TOptions>
    where TOptions : class, new()
{
    // What stands in a message for a secret a validator quoted
    private const string Redacted = "***";

    private volatile IReadOnlyList<SettingOverride> _overrides = [];

    private ConfigurationReloadToken _changed = new();

    public SettingsSection Definition { get; } = SettingsSection.Of(typeof(TOptions));

    public string Name => Options.DefaultName;

    public IChangeToken GetChangeToken() => Volatile.Read(ref _changed);

    // The settings have no named instances, so every name gets the one there is
    public TOptions Create(string name)
    {
        var composition = Compose(_overrides);
        if (composition.Problems.Count > 0)
            throw new OptionsValidationException(name, typeof(TOptions), composition.Problems);

        return (TOptions)composition.Options;
    }

    public SectionComposition Apply(IReadOnlyList<SettingOverride> overrides)
    {
        _overrides = overrides;
        return Compose(overrides);
    }

    public void NotifyChanged() => Interlocked.Exchange(ref _changed, new()).OnReload();

    // All of them when they are valid together, else as many as are: one bad value must not cost the others
    public SectionComposition Compose(IReadOnlyList<SettingOverride> overrides)
    {
        IReadOnlyList<SettingOverride> own = [.. overrides.Where(item => DefinitionOf(item) is not null)];
        var (options, problems) = Build(own);
        if (problems.Count == 0) return new(options, own, new Dictionary<string, IReadOnlyList<string>>(), []);

        var accepted = AcceptedOf(own);
        var refused = own
            .Except(accepted)
            .ToDictionary(item => item.Path, item => Build([.. accepted, item]).Problems);

        var (rest, remaining) = Build(accepted);

        return new(rest, accepted, refused, remaining);
    }

    // Mostly one value is to blame, the oldest that can be: without it the others stay as they were saved
    private IReadOnlyList<SettingOverride> AcceptedOf(IReadOnlyList<SettingOverride> overrides) =>
        overrides
            .Reverse()
            .Select(IReadOnlyList<SettingOverride> (culprit) => [.. overrides.Where(item => item != culprit)])
            .FirstOrDefault(rest => Build(rest).Problems.Count == 0)
        ?? OneByOne(overrides);

    // Again until none is added, since one override may be valid only beside another
    private List<SettingOverride> OneByOne(IReadOnlyList<SettingOverride> overrides)
    {
        var accepted = new List<SettingOverride>();
        int before;

        do
        {
            before = accepted.Count;

            foreach (var candidate in overrides.Except(accepted).ToList())
            {
                if (Build([.. accepted, candidate]).Problems.Count == 0) accepted.Add(candidate);
            }
        }
        while (accepted.Count > before);

        return accepted;
    }

    private (TOptions Options, IReadOnlyList<string> Problems) Build(IReadOnlyList<SettingOverride> overrides)
    {
        var options = Bind();
        var unreadable = overrides
            .Where(item => !DefinitionOf(item)!.TryWrite(options, item.Text))
            .Select(item => DefinitionOf(item)!.NotAccepted)
            .ToList();

        foreach (var finish in finishes)
        {
            finish.PostConfigure(Name, options);
        }

        return (options, [.. unreadable, .. ProblemsOf(options)]);
    }

    private TOptions Bind()
    {
        var options = new TOptions();

        foreach (var setup in setups)
        {
            if (setup is IConfigureNamedOptions<TOptions> named)
                named.Configure(Name, options);
            else
                setup.Configure(options);
        }

        ReplaceLists(options);

        return options;
    }

    // The binder adds a configured list to the default one, where every other setting replaces its default
    private void ReplaceLists(TOptions options)
    {
        foreach (var list in Definition.Settings.Where(setting => setting.Kind == SettingKind.List))
        {
            var items = configuration
                .GetSection(RuntimeSettingsRegistration.KeyOf(list.Path))
                .Get<string[]>();

            if (items is not null) list.Write(options, items);
        }
    }

    // The attributes first, whose messages name the setting, then the rules over the whole section
    private List<string> ProblemsOf(TOptions options)
    {
        var problems = Definition.Settings
            .SelectMany(setting => setting.ProblemsOf(options))
            .ToList();

        if (problems.Count == 0) problems.AddRange(PartsOf(options).SelectMany(ObjectProblemsOf));

        problems.AddRange(validators
            .Select(validator => validator.Validate(Name, options))
            .Where(result => result.Failed)
            .SelectMany(result => result.Failures!));

        return [.. problems.Select(problem => WithoutSecrets(problem, options))];
    }

    // The options and those nested in them, each of which may bring rules of its own
    private IEnumerable<object> PartsOf(TOptions options) =>
        Definition.Settings
            .SelectMany(setting => setting.NestedOf(options))
            .Prepend(options)
            .Distinct(ReferenceEqualityComparer.Instance)!;

    private static IEnumerable<string> ObjectProblemsOf(object part)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(part, new ValidationContext(part), results);

        return results.Select(result => result.ErrorMessage ?? $"{part.GetType().Name} is not valid.");
    }

    // A validator may quote the value it refuses, and its message reaches the log and the dashboard
    private string WithoutSecrets(string problem, TOptions options) =>
        Definition.Settings
            .Where(setting => setting.IsSecret)
            .Select(setting => setting.Read(options))
            .Where(secret => secret.Length > 0)
            .Aggregate(problem, (text, secret) => text.Replace(secret, Redacted));

    private SettingDefinition? DefinitionOf(SettingOverride item) => Definition.Find(item.Path);
}
