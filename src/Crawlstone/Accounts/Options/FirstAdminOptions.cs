namespace Crawlstone.Accounts.Options;

/// <summary>
/// The local admin a new Crawlstone makes at its start, the settings <c>Admin</c>.
/// They do nothing once there is a local admin.
/// </summary>
public sealed class FirstAdminOptions
{
    public const string Section = "Admin";

    public string Username { get; set; } = "admin";

    /// <summary>
    /// Empty when the first visitor makes the admin.
    /// </summary>
    public string Password { get; set; } = "";
}
