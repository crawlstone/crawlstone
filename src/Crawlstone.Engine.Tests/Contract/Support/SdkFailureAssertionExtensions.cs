namespace Crawlstone.Engine.Tests.Contract.Support;

// Internal, as the assertions it returns are
internal static class SdkFailureAssertionExtensions
{
    extension(Exception? exception)
    {
        public SdkFailureAssertions Assert => new(exception);
    }
}
