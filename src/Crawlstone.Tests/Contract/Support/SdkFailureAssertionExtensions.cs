namespace Crawlstone.Tests.Contract.Support;

// Internal, or Crawlstone.Tests.SdkFloor sees two of it: its own and that of Crawlstone.Tests
internal static class SdkFailureAssertionExtensions
{
    extension(Exception? exception)
    {
        public SdkFailureAssertions Assert => new(exception);
    }
}
