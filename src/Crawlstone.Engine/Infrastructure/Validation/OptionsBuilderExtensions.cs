using Microsoft.Extensions.Options;

namespace Crawlstone.Engine.Infrastructure.Validation;

public static class OptionsBuilderExtensions
{
    public static OptionsBuilder<TOptions> ValidateFluentValidation<TOptions>(this OptionsBuilder<TOptions> builder)
        where TOptions : class
    {
        builder.Services.AddSingleton<IValidateOptions<TOptions>>(services =>
            new FluentValidateOptions<TOptions>(services, builder.Name));

        return builder;
    }
}
