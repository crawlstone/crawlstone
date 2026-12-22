// The arrow keys move between the row actions of a table, which Enter and Space then press on their own, and a click
// anywhere on a row is one on its action. Imported by RowArrows.cs of Activity, JobRowArrows.cs and ProxyRowArrows.cs.

const listeners = new WeakMap();

// What a row holds that takes a click for itself, its menu and all that lies in it included
const own = "a, button, input, select, summary, label, dialog, [popover], [role=menu]";

export function watch(container) {
    if (!container || listeners.has(container)) return;

    const onKeyDown = event => {
        if (event.key !== "ArrowDown" && event.key !== "ArrowUp") return;

        const current = event.target.closest("[data-row-action]");
        if (!current) return;

        event.preventDefault();
        const row = current.closest("tr");
        const next = event.key === "ArrowDown" ? row.nextElementSibling : row.previousElementSibling;
        next?.querySelector("[data-row-action]")?.focus();
    };

    const onClick = event => {
        // The later clicks of a double click, and text that was just marked, which Shift goes on with
        if (event.detail > 1 || event.shiftKey || getSelection()?.type === "Range") return;
        if (event.target.closest(own)) return;

        const action = event.target.closest("tbody tr")?.querySelector("[data-row-action]");
        if (!action) return;

        // First the focus, which whatever opens gives back when it closes
        action.focus({ preventScroll: true });
        const { ctrlKey, metaKey } = event;
        action.dispatchEvent(new MouseEvent("click", { bubbles: true, cancelable: true, ctrlKey, metaKey }));
    };

    // The second press of a double click would take the focus from the row before its sheet is there
    const onPress = event => {
        if (event.detail > 1 && event.target.closest("tbody tr") && !event.target.closest(own)) event.preventDefault();
    };

    container.addEventListener("keydown", onKeyDown);
    container.addEventListener("mousedown", onPress);
    container.addEventListener("click", onClick);
    listeners.set(container, { onKeyDown, onPress, onClick });
}

export function release(container) {
    const known = container && listeners.get(container);
    if (!known) return;

    container.removeEventListener("keydown", known.onKeyDown);
    container.removeEventListener("mousedown", known.onPress);
    container.removeEventListener("click", known.onClick);
    listeners.delete(container);
}
