// The browser's half of FilterAddress.cs: whoever has gone on by a link or the back button stays there.

// While a page holds a NavigationLock, Blazor asks the server before it follows a link or changes the address. A change
// asked for meanwhile would take the place of that link, so each one waits for what is on its way
const longest = 5000;
let queue = Promise.resolve();
let left = null;

const goes = event => event.button === 0 && !(event.ctrlKey || event.metaKey || event.shiftKey || event.altKey);

window.addEventListener("click", event => {
    const link = event.target.closest?.("a[href]");
    left = link && !link.target && goes(event) && link.href !== location.href ? location.href : null;
}, true);
// A link the page refused is forgotten with whatever is typed next
window.addEventListener("input", () => left = null, true);

const until = isOver => new Promise(resolve => {
    const end = performance.now() + longest;
    const look = () => isOver() || performance.now() > end ? resolve() : setTimeout(look, 10);
    look();
});

const full = address => new URL(address, location.href).href;

async function change(from, to, replaces) {
    await until(() => left !== location.href);
    left = null;
    if (location.href === full(to)) return true;
    if (location.href !== full(from)) return false;

    Blazor.navigateTo(to, { replaceHistoryEntry: replaces });
    await until(() => location.href !== full(from));
    return location.href === full(to);
}

// Changes the address only where the change was made for, one after the other, and says whether it did
export function go(from, to, replaces) {
    const changed = queue.then(() => change(from, to, replaces));
    queue = changed.catch(() => {});
    return changed;
}
