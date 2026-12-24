namespace Crawlstone.Engine.Features.Proxies;

public sealed record ProxyAdded(
    string? Label,
    ProxyScheme Scheme,
    string Host,
    int Port,
    string? User,
    string? PasswordProtected,
    string? Country,
    string? Note
);
