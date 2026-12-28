using System.Security.Claims;

namespace Crawlstone.Engine.Infrastructure.Security.Authentication;

/// <summary>
/// The identity of an API caller.
/// Only the key scheme creates one, so no cookie can hold it.
/// </summary>
public sealed class ApiKeyIdentity(PresentedKey key) : ClaimsIdentity(
    claims: [new Claim(NameClaim, key.Name)],
    authenticationType: AuthenticationSchemes.ApiKey,
    nameType: NameClaim,
    roleType: null)
{
    private const string NameClaim = "name";

    public PresentedKey Key { get; } = key;
}
