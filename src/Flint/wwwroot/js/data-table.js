// Keeps the keyboard in a table whose rows move or leave under it: a row that moves takes the focus along, and focus
// that was on a row that left goes to the table. Imported by Components/Ui/DataDisplay/DataTable.razor.cs.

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

    const rows = new MutationObserver(records => {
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
    document.addEventListener("pointerdown", onPress, true);
    rows.observe(box, { childList: true, subtree: true });
    document.addEventListener("close", onClose, true);
    watches.set(box, () => {
        rows.disconnect();
        box.removeEventListener("focusin", onFocus);
        document.removeEventListener("pointerdown", onPress, true);
        document.removeEventListener("close", onClose, true);
    });
}

export function release(box) {
    watches.get(box)?.();
    watches.delete(box);
}
