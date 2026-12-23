using System.Security.Claims;

namespace Crawlstone.Infrastructure.Authentication;

/// <summary>A caller of the API; the key scheme alone creates one, so no cookie can hold it.</summary>
public sealed class ApiKeyIdentity(PresentedKey key) : ClaimsIdentity(
    claims: [new Claim(IdentityClaims.Name, key.Name)],
    authenticationType: AuthenticationSchemes.ApiKey,
    nameType: IdentityClaims.Name,
    roleType: null)
{
    public PresentedKey Key { get; } = key;
}
