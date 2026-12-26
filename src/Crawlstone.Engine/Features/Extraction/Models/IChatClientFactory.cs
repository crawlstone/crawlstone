using Microsoft.Extensions.AI;

namespace Crawlstone.Engine.Features.Extraction.Models;

// Builds the client of a provider, which `ModelConnections` keeps; tests put a scripted one here
internal interface IChatClientFactory
{
    IChatClient Create(ModelAddress address);
}
