// Keeps the keyboard in a table whose rows move or leave under it: a row that moves takes the focus along, and focus
// that was on a row that left goes to the table. It also keeps a table without a stated count from going blank.
// Imported by Components/Ui/DataDisplay/DataTable.razor.cs.

const watches = new WeakMap();

export function watch(box) {
    if (!box || watches.has(box)) return;

    // The control of a row that last had the focus
    let held = null;
    // Focus may still be on a control of a dialog that has just closed, which the browser moves to the body later
    const lost = () => {
        const active = document.activeElement;
        return !active || active === document.body || !!active.closest("dialog:not([open])");
    };
    const restore = () => (held.isConnected ? held : box).focus({ preventScroll: true });
    const onFocus = event => held = event.target.closest("tbody tr") ? event.target : null;

    // Long enough for rows on their way to arrive first
    let check = 0;
    const checkSoon = () => {
        clearTimeout(check);
        check = setTimeout(() => askForRows(box), 200);
    };

    const rows = new MutationObserver(records => {
        checkSoon();
        const took = records.some(record => [...record.removedNodes].some(node => node === held || node.contains(held)));
        if (held && took && lost()) restore();
    });

    // A dialog opened from a row gives focus back to it, and finds nothing once the row left meanwhile
    const onClose = () => {
        if (held && !held.isConnected && lost()) restore();
    };

    // A press elsewhere leaves the table on purpose, also where nothing takes the focus
    const onPress = event => {
        if (!box.contains(event.target) && !event.target.closest("dialog, [popover]")) held = null;
    };

    box.addEventListener("focusin", onFocus);
    box.addEventListener("keydown", hideEnd, true);
    box.addEventListener("scroll", checkSoon, { passive: true });
    document.addEventListener("pointerdown", onPress, true);
    rows.observe(box, { childList: true, subtree: true });
    document.addEventListener("close", onClose, true);
    watches.set(box, () => {
        rows.disconnect();
        box.removeEventListener("focusin", onFocus);
        box.removeEventListener("keydown", hideEnd, true);
        box.removeEventListener("scroll", checkSoon);
        clearTimeout(check);
        document.removeEventListener("pointerdown", onPress, true);
        document.removeEventListener("close", onClose, true);
    });
}

// Virtualize asks for rows when one of its spacers, the empty rows above and below them, comes into view or changes its
// height, and takes the question for its own scrolling until a wheel or a key says otherwise: a jump into a spacer can
// stay blank. A spacer in view after things settled gets a wheel of no length and a pixel more for two frames, so
// Virtualize asks again, and as for the reader.
function askForRows(box) {
    const view = box.getBoundingClientRect();

    for (const spacer of box.querySelectorAll("tbody > tr:empty")) {
        const { top: from, bottom: to } = spacer.getBoundingClientRect();
        if (Math.min(to, view.bottom) - Math.max(from, view.top) < 1) continue;

        box.dispatchEvent(new WheelEvent("wheel"));
        // Not from the style, which Chrome writes with six digits from a million pixels on
        const height = spacer.offsetHeight;
        spacer.style.height = `${height + 1}px`;
        const taller = spacer.style.height;
        requestAnimationFrame(() => requestAnimationFrame(() => {
            if (spacer.style.height === taller) spacer.style.height = `${height}px`;
        }));
    }
}

// After End, Virtualize keeps the box at its bottom. Without a stated count the bottom moves as rows are walked, and
// the view stays in the empty space below them for good. So its listener on the box reads no key there: the browser
// alone jumps to the end there is, where the rows load. Every other listener reads End.
function hideEnd(event) {
    const box = event.currentTarget;
    const isOpenEnded = box.querySelector("table")?.getAttribute("aria-rowcount") === "-1";
    const key = event.key;
    if (key !== "End" || !isOpenEnded) return;

    Object.defineProperty(event, "key", { configurable: true, get: () => event.currentTarget === box ? "PageDown" : key });
}

export function release(box) {
    watches.get(box)?.();
    watches.delete(box);
}
