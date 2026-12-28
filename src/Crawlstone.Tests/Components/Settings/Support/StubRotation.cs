using Crawlstone.Engine.Infrastructure.Security.Callers;
using Crawlstone.Engine.Infrastructure.Settings;
using Crawlstone.Engine.Settings;
using Crawlstone.Engine.Settings.Results;

namespace Crawlstone.Tests.Components.Settings.Support;

// Each rotation waits until the test answers it, with null for a conflict
public sealed class StubRotation : ISecretRotation
{
    public EditableSection Section => StubSettingsEditor.Section;

    public List<TaskCompletionSource<string?>> Rotations { get; } = [];

    public List<int> Revisions { get; } = [];

    public async Task<RotatedSecret?> RotateAsync(
        int expectedRevision, Caller by, CancellationToken cancellationToken)
    {
        var rotation = new TaskCompletionSource<string?>();
        Rotations.Add(rotation);
        Revisions.Add(expectedRevision);

        return await rotation.Task is { } secret
            ? new RotatedSecret(secret, expectedRevision + 1)
            : null;
    }
}
