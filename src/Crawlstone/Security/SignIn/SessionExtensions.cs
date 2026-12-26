using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Crawlstone.Security.Accounts;
using Microsoft.AspNetCore.Authentication;

namespace Crawlstone.Security.SignIn;

/// <summary>
/// Whose account a session belongs to, and as of when.
/// </summary>
public static class SessionExtensions
{
    private const string StampItem = "crawlstone.stamp";

    extension(ClaimsPrincipal user)
    {
        public bool IsLocalAdmin => user.Identity?.AuthenticationType == SignInSchemes.LocalAdmin;

        /// <summary>
        /// The id of the account; for a person of the provider it is made of the issuer and their subject.
        /// </summary>
        public string AccountId =>
            user.IsLocalAdmin
                ? DashboardAccount.AdminId
                : IdOf(user.FindFirst(IdentityClaims.SubjectId));
    }

    extension(AuthenticationProperties properties)
    {
        /// <summary>
        /// The account's stamp when the sign-in began.
        /// </summary>
        public string? Stamp
        {
            get => properties.GetString(StampItem);
            set => properties.SetString(StampItem, value);
        }
    }

    // Two providers may give two people the same subject
    private static string IdOf(Claim? subject)
    {
        var person = Encoding.UTF8.GetBytes($"{subject?.Issuer}\n{subject?.Value}");
        return $"oidc-{Convert.ToHexStringLower(SHA256.HashData(person))}";
    }
}
