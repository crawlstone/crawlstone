// Shows a theme at once and keeps it in the cookie ThemeCookie reads on the next load; null follows the system.
// A plain cookie, since script writes it and it holds nothing private.
const cookie = "crawlstone-theme";
const oneYear = 60 * 60 * 24 * 365;

export function setTheme(theme) {
    const root = document.documentElement;

    if (theme) root.dataset.theme = theme;
    else delete root.dataset.theme;

    const age = theme ? oneYear : 0;
    const secure = location.protocol === "https:" ? "; Secure" : "";
    document.cookie = `${cookie}=${theme ?? ""}; Path=/; Max-Age=${age}; SameSite=Lax${secure}`;
}
