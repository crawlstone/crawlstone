using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.ApiKeys;

namespace Crawlstone.Components.ApiKeys;

/// <summary>What a dialog of the page does.</summary>
internal enum KeyAction
{
    Issue,
    Rename,
    Limit,
    Rotate,
    Revoke
}
