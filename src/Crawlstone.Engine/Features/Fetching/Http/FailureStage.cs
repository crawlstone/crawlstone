namespace Crawlstone.Engine.Features.Fetching.Http;

/// <summary>How far a request came before it failed, which tells whether another way could bring the page.</summary>
internal enum FailureStage
{
    // Decided, by Crawlstone or by an answer: the next way ends the same
    Final,

    // No connection to the site came about
    Unreachable,

    // The site was there and broke off, refused the handshake, stalled or sent the client in a circle
    Broken
}
