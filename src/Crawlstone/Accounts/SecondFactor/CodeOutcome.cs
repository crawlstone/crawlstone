namespace Crawlstone.Accounts.SecondFactor;

/// <summary>
/// What became of a code from an authenticator app or a recovery code.
/// </summary>
public enum CodeOutcome
{
    Right,
    Wrong,
    /// <summary>
    /// Too many were wrong, so none counts for a while.
    /// </summary>
    Locked
}

public static class CodeOutcomeExtensions
{
    extension(CodeOutcome outcome)
    {
        /// <summary>
        /// What to tell whoever entered the code, <c>null</c> when it was right.
        /// </summary>
        public string? Problem =>
            outcome switch
            {
                CodeOutcome.Wrong => "This code is wrong or was used already. Try the next one.",
                CodeOutcome.Locked => "Too many codes were wrong. Try again in 15 minutes.",
                _ => null
            };
    }
}
