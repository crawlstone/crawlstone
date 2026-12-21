using Flint.Components.Ui.Foundations;

namespace Flint.Tests.Components.Ui.Navigation.Support;

// A sidebar link; the slug is the name its rendered icon carries
public sealed record NavigationLink(
    string Href,
    string Label,
    IconName Icon,
    string IconSlug
);
