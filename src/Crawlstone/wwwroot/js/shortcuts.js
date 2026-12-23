// The dashboard's keys: Ctrl+K, ? and g then a letter. Only a match calls .NET, so typing costs no round trip.
const singleKeys = "crawlstone-single-keys";
const sequenceMs = 1500;
const typing = "input, textarea, select, [contenteditable], [role=menu], [role=listbox], [role=combobox]";

export function singleKeysEnabled() {
    try {
        return localStorage.getItem(singleKeys) !== "off";
    } catch {
        return true;
    }
}

export function setSingleKeys(enabled) {
    try {
        localStorage.setItem(singleKeys, enabled ? "on" : "off");
    } catch {
        // A browser that keeps nothing keeps the default
    }
}

export function start(dotnet, letters) {
    let goUntil = 0;
    const call = (name, ...args) => dotnet.invokeMethodAsync(name, ...args).catch(() => {});

    const onKeyDown = event => {
        if (event.defaultPrevented || event.isComposing || event.repeat) return;

        const modal = document.querySelector("dialog:modal");
        const key = event.key.toLowerCase();

        if ((event.ctrlKey || event.metaKey) && !event.altKey && !event.shiftKey && key === "k") {
            event.preventDefault();
            if (!modal || modal.classList.contains("command-palette")) call("TogglePaletteAsync");
            return;
        }

        if (modal || event.ctrlKey || event.metaKey || event.altKey) return;
        if (event.target instanceof Element && event.target.closest(typing)) return;
        if (!singleKeysEnabled()) return;

        if (event.key === "?") {
            event.preventDefault();
            call("OpenShortcutsAsync");
        } else if (key === "g") {
            goUntil = performance.now() + sequenceMs;
        } else if (performance.now() < goUntil && letters.includes(key)) {
            event.preventDefault();
            goUntil = 0;
            call("GoToAsync", key);
        } else {
            goUntil = 0;
        }
    };

    document.addEventListener("keydown", onKeyDown);
    return { stop: () => document.removeEventListener("keydown", onKeyDown) };
}
