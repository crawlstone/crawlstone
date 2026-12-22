namespace Flint.Tests.Contract.Support;

// Internal, or Flint.Tests.SdkFloor sees two of it: its own and that of Flint.Tests
internal static class SdkFailureAssertionExtensions
{
    extension(Exception? exception)
    {
        public SdkFailureAssertions Assert => new(exception);
    }
}
