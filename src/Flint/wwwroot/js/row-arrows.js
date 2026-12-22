// The arrow keys move between the row actions of a table, which Enter and Space then press on their own, and a click
// anywhere on a row is one on its action. Imported by RowArrows.cs of Activity and JobRowArrows.cs of Jobs.

const listeners = new WeakMap();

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
        // The later clicks of a double click, a click on a control of its own, and text that was just marked
        if (event.detail > 1 || event.target.closest("a, button, input, select, summary, label")) return;
        if (getSelection()?.type === "Range") return;

        const action = event.target.closest("tbody tr")?.querySelector("[data-row-action]");
        if (!action) return;

        // First the focus, which whatever opens gives back when it closes
        action.focus({ preventScroll: true });
        const { ctrlKey, metaKey, shiftKey } = event;
        action.dispatchEvent(new MouseEvent("click", { bubbles: true, cancelable: true, ctrlKey, metaKey, shiftKey }));
    };

    container.addEventListener("keydown", onKeyDown);
    container.addEventListener("click", onClick);
    listeners.set(container, { onKeyDown, onClick });
}

export function release(container) {
    const known = container && listeners.get(container);
    if (!known) return;

    container.removeEventListener("keydown", known.onKeyDown);
    container.removeEventListener("click", known.onClick);
    listeners.delete(container);
}
