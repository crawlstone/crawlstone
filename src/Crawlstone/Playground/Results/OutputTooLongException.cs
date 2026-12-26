using Crawlstone.Engine.Features;

namespace Crawlstone.Playground.Results;

internal sealed class OutputTooLongException() : Exception("The output grew past its limit");
