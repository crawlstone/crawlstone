using Crawlstone.Engine.Infrastructure.Settings;
using FluentValidation;

namespace Crawlstone.Engine.Features.Jobs.Webhooks;

public sealed class WebhooksOptionsValidator : SettingsValidator<WebhooksOptions>
{
    public WebhooksOptionsValidator() : base(WebhooksOptions.Section)
    {
        RuleFor(options => options.SigningSecret)
            .Matches(@"^(\S{16,})?\z")
            .WithMessage("{PropertyName} needs 16 characters or more, without spaces.");
    }
}
