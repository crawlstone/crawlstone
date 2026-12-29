---
description: Use the local admin with two-factor sign-in, connect your own OpenID Connect provider, and get back in.
---

# Sign-in

There are two ways into the dashboard. The local admin has a username and a password in Crawlstone itself. Everyone else
signs in through an OpenID Connect provider such as Authentik, Keycloak or Entra ID. You can use either one, or both.
Everyone who gets in can do everything, since there are no roles.

## The local admin

`ADMIN_PASSWORD` creates this account at the first start, with the name `admin`. Without that variable, the first person to
open a new Crawlstone creates it. There is only one. You change its password under
**Account**, behind the person icon. That ends every session of the account, and you sign in again.

### Two-factor sign-in

Under **Account**, select **Turn on**, scan the code with an authenticator app, and enter the code it shows together
with your password. You then get eight recovery codes. Each one signs you in once without the app, so store them where
you find them without your phone.

People who sign in through a provider don't have this option, because their provider takes care of it.

## Connect a provider

Your provider needs a discovery document, and it has to put a person's groups into the ID token. Only members of one
group get in.

1. At your provider, create the group `crawlstone-admins` and add yourself.
2. Register a confidential client with these two addresses:
   - Redirect URI: `https://<domain>/signin-oidc`
   - Redirect URI after a sign-out: `https://<domain>/signout-callback-oidc`
3. In Crawlstone, open **Settings**, select **Sign-in** and fill in:

| Field | What to enter | Variable |
|---|---|---|
| **Issuer** | The `issuer` from the discovery document, copied exactly | `OIDC_AUTHORITY` |
| **Client ID** | From the client you registered | `OIDC_CLIENT_ID` |
| **Client secret** | From the same client | `OIDC_CLIENT_SECRET` |
| **Required group** | The group exactly as the token has it, which may be an ID or a path | `OIDC_REQUIRED_GROUP` |
| **Groups claim** | The claim that lists the groups | `OIDC_GROUPS_CLAIM` |
| **Scopes** | Add one if your provider only sends the groups when asked | `OIDC_SCOPE` |

The sign-in page now has the button **Sign in with your provider**. Try it in a private window and stay signed in as the
local admin until it works.

You can also set the variables before the first start. Crawlstone then has no local admin until you
[create one](#when-you-are-locked-out).

### Authentik

- Add people to the group directly. Authentik doesn't report groups within groups.
- Create an application with the slug `crawlstone` and an OAuth2/OpenID provider of the type Confidential. The first
  address is a redirect URI of the type Authorization, the second of the type Post Logout.
- As the invalidation flow choose `default-invalidation-flow`. With the other default, someone who signs out is
  signed in again at the next click.
- This shows the issuer:

```bash
curl -s https://<authentik>/application/o/crawlstone/.well-known/openid-configuration | head -c 100
```

## How long a session lasts

A session lasts 12 hours, and the groups are read when it starts. Someone you remove from the group can therefore stay
in until their session ends. Signing out also ends the sessions your account has in other browsers.

## When you are locked out

If the password or the authenticator app is gone, run this on the server. It prints a new password for the local admin,
turns two-factor sign-in off and ends the account's sessions. It also creates the admin if there is none.

```bash
docker compose exec crawlstone dotnet Crawlstone.dll reset-admin
```

If somebody else got in, restart Crawlstone afterwards, which closes the tabs they have open.

If the provider was saved with wrong values, sign in as the local admin and correct them. Without a local admin, set
`OIDC_IGNORE_STORED=true` and run `docker compose up -d`. The provider from your environment then counts, so you can
sign in, correct the values, and remove the variable again.

| You see | What to do |
|---|---|
| **No access** | Add the person to the group, then let them sign in again. If they are in it, check **Groups claim** and **Required group** |
| **Sign-in failed** | Look into the log. `invalid_client` means the client secret, an issuer error means the issuer |
| **Too many tries** | Wait a minute. After five wrong codes, the account takes none for 15 minutes |
| The sign-in fails right after the setup, or the provider shows a redirect URI with `http://` | Crawlstone doesn't trust your reverse proxy yet, see [Reverse proxy](../install/reverse-proxy.md#connect-it) |
