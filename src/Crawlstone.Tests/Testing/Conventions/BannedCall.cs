using System.Text.RegularExpressions;

namespace Crawlstone.Tests.Testing.Conventions;

// A pattern no test writes, with what it writes instead; one the shared Testing/ wraps once may stand there
public sealed record BannedCall(
    Regex Pattern,
    string Hint,
    bool WrappedInTesting = false
);
