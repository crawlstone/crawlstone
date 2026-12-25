using Crawlstone.Engine.Infrastructure.Settings;

namespace Crawlstone.Engine.Features.Settings;

/// <summary>A setting as the dashboard shows it. A secret has no `Value`, only whether it `IsSet`.</summary>
public sealed record SettingState(EditableSetting Setting, string? Value, bool IsSet);
