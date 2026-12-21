namespace Flint.Features.Audit;

public static class AuditRegistration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddAudit() => services;
    }
}
