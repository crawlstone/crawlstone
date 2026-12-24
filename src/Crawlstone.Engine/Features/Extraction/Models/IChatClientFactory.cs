using Microsoft.Extensions.AI;

namespace Crawlstone.Engine.Features.Extraction.Models;

/// <summary>Builds the client of a provider; `ModelConnections` keeps it. Tests put a scripted one here.</summary>
internal interface IChatClientFactory
{
    IChatClient Create(ModelAddress address);
}
