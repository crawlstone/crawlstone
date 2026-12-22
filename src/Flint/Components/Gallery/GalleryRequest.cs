namespace Flint.Components.Gallery;

public sealed record GalleryRequest(
    string Address,
    bool Failed,
    DateTimeOffset At
);
