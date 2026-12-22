// The arrow keys move between the row buttons of a table, which Enter and Space then press on their own.
// Imported by Features/Activity/Pages/RowArrows.cs.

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

    container.addEventListener("keydown", onKeyDown);
    listeners.set(container, onKeyDown);
}

export function release(container) {
    if (!container) return;

    container.removeEventListener("keydown", listeners.get(container));
    listeners.delete(container);
}
