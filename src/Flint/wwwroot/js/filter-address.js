// The browser's half of FilterAddress.cs, in one step: whoever has gone on by a link or the back button stays there.
// Changes the address only where the change was made for, and says whether it did.
export function replace(from, to) {
    if (location.href !== new URL(from, location.href).href) return false;

    Blazor.navigateTo(to, { replaceHistoryEntry: true });
    return true;
}
