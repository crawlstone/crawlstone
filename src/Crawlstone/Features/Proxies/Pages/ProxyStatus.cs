using Crawlstone.Engine.Features;
using Crawlstone.Engine.Features.Proxies;

namespace Crawlstone.Features.Proxies.Pages;

// What a member reads as the state of a proxy
public enum ProxyStatus
{
    Available,
    NotTested,
    Failing,
    Resting,
    Disabled
}
