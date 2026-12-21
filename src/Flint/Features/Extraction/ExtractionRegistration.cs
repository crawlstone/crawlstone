namespace Flint.Features.Extraction;

public static class ExtractionRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddExtraction() => services;
    }
}
