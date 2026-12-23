namespace Crawlstone.Components.Gallery;

public partial class GalleryForms
{
    private static readonly string[] Countries = ["Austria", "Germany", "Switzerland", "United States"];

    private string? _name;

    private string? _limit = "zero";

    private string? _note;

    private string? _country;

    private string _fetch = "auto";

    private bool? _mainOnly = true;

    private bool _mobile;
}
