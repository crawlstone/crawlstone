using System.Reflection;
using Crawlstone.Engine.Infrastructure.Validation;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Infrastructure.Settings;

public static class RuntimeSettingsRegistration
{
    private const string Root = "Crawlstone";

    private static readonly MethodInfo Register = typeof(RuntimeSettingsRegistration)
        .GetMethod(nameof(AddSection), BindingFlags.NonPublic | BindingFlags.Static)!;

    // The configuration key of a setting or a section, such as Crawlstone:Fetching:HostDelayMs
    public static string KeyOf(string path) => $"{Root}:{path}";

    // Every class of the assembly marked [RuntimeSettings] with its validator, so a feature registers neither
    public static IServiceCollection AddRuntimeSettings(this IServiceCollection services, Assembly assembly)
    {
        services.TryAddSingleton<SettingsCatalog>();
        services.TryAddSingleton<SettingsOverlay>();

        foreach (var type in assembly.GetTypes().Where(type => type.IsDefined(typeof(RuntimeSettingsAttribute))))
        {
            Register.MakeGenericMethod(type).Invoke(null, [services]);
        }

        foreach (var validator in assembly.GetTypes().Where(IsSettingsValidator))
        {
            services.AddSingleton(typeof(IValidator<>).MakeGenericType(OptionsOf(validator)), validator);
        }

        return services;
    }

    private static bool IsSettingsValidator(Type type) =>
        type.BaseType is { IsGenericType: true } parent
        && parent.GetGenericTypeDefinition() == typeof(SettingsValidator<>);

    private static Type OptionsOf(Type validator) => validator.BaseType!.GetGenericArguments()[0];

    // One section object is the options' factory, their change token and what the settings service checks against
    private static void AddSection<TOptions>(IServiceCollection services) where TOptions : class, new()
    {
        services.AddOptionsWithFluentValidation<TOptions>(KeyOf(SettingsSection.Of(typeof(TOptions)).Name));

        services.AddSingleton<RuntimeSection<TOptions>>();
        services.AddSingleton<IRuntimeSection>(SectionOf<TOptions>);
        services.AddSingleton<IOptionsFactory<TOptions>>(SectionOf<TOptions>);
        services.AddSingleton<IOptionsChangeTokenSource<TOptions>>(SectionOf<TOptions>);
    }

    private static RuntimeSection<TOptions> SectionOf<TOptions>(IServiceProvider services)
        where TOptions : class, new() =>
        services.GetRequiredService<RuntimeSection<TOptions>>();
}
