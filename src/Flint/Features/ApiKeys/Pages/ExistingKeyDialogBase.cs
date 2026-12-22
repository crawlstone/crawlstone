using Microsoft.AspNetCore.Components;

namespace Flint.Features.ApiKeys.Pages;

/// <summary>
/// A dialog about one key. The page hands it the key as it is now, so what changed elsewhere while it was open is told
/// without touching what was typed.
/// </summary>
public abstract class ExistingKeyDialogBase : KeyDialogBase
{
    /// <summary>The key as the list holds it now.</summary>
    [Parameter, EditorRequired]
    public ApiKey Key { get; set; } = null!;

    /// <summary>The key as it was when the dialog opened.</summary>
    protected ApiKey Opened { get; private set; } = null!;

    protected bool IsRevokedMeanwhile => Key.RevokedAt is not null && Opened.RevokedAt is null;

    protected override void OnInitialized() => Opened = Key;
}
