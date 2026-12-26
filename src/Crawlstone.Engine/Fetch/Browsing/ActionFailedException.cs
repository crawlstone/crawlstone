namespace Crawlstone.Engine.Fetch.Browsing;

// An action came to nothing; `what` goes on from its name, such as "threw an error"
internal sealed class ActionFailedException(string what) : Exception(what);
