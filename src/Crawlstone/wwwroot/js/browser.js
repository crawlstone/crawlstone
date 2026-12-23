// What only the browser knows: the time zone its user reads times in
export function timeZone() {
    return Intl.DateTimeFormat().resolvedOptions().timeZone;
}

// Where a person types: a click or a key there says they are past the heading
const typing = "main :is(textarea, select, [contenteditable], "
    + "input:not([type=checkbox], [type=radio], [type=button], [type=submit]))";

// Ends the wait for the dialog that kept the heading from taking the focus
let stopWaiting = () => {};

// The heading of the page just arrived at, so that a screen reader says it. Over a slow line this comes after the page
// shows: whoever is typing in it by then keeps the focus, and every letter. A page arrived at with a dialog is inert,
// so there the heading has its turn once the dialog is closed, if nothing else holds the focus then
export function focusHeading() {
    stopWaiting();

    const heading = document.querySelector("h1");
    if (!heading) return;

    if (!heading.hasAttribute("tabindex")) heading.tabIndex = -1;
    if (document.querySelector("dialog:modal")) focusOnceClosed(heading);
    else if (!document.activeElement?.matches(typing)) heading.focus({ preventScroll: true });
}

function focusOnceClosed(heading) {
    const closed = () => {
        if (document.querySelector("dialog:modal")) return;

        stopWaiting();
        if (heading.isConnected && isFree(heading)) heading.focus({ preventScroll: true });
    };

    stopWaiting = () => document.removeEventListener("close", closed, true);
    document.addEventListener("close", closed, true);
}

// Nobody holds the focus: it is on an ancestor, as the body is, or still on a control of a dialog that just closed
function isFree(element) {
    const active = document.activeElement;
    return !active || active.contains(element) || active.closest("dialog:not([open])") !== null;
}

// Focus falls to the body when what has it is taken out of the page: a virtualized row, a button that did its work.
// Then it goes to the nearest ancestor still there that takes it, so that a table's keys go on working
export function keepFocus(main) {
    let target = null;
    let ancestors = [];
    let waiting = 0;

    // A dialog or popover hands focus back to what opened it, which therefore stays remembered
    const overlay = element => element.closest("dialog, [popover]");

    const note = event => {
        const element = event.target;
        if (overlay(element)) return;

        target = element !== main && main.contains(element) ? element : null;
        ancestors = [];
        for (let next = target?.parentElement; next && next !== main; next = next.parentElement) ancestors.push(next);
    };

    // A press outside leaves main on purpose, also where nothing takes focus
    const press = event => {
        if (!main.contains(event.target) && !overlay(event.target)) target = null;
    };

    const lost = () => target !== null && !target.isConnected && document.activeElement === document.body
        && !document.querySelector("dialog[open]");

    const restore = () => {
        waiting = 0;
        if (!lost()) return;

        for (const element of [...ancestors, main]) {
            if (!element.isConnected) continue;

            element.focus({ preventScroll: true });
            if (document.activeElement === element) return;
        }
    };

    // A moment later, so that a component's own focus call goes first
    const check = () => {
        if (!waiting && lost()) waiting = setTimeout(restore, 100);
    };

    const observer = new MutationObserver(check);
    observer.observe(main, { childList: true, subtree: true });
    document.addEventListener("focusin", note);
    document.addEventListener("pointerdown", press, true);
    document.addEventListener("close", check, true);

    return {
        stop() {
            observer.disconnect();
            clearTimeout(waiting);
            document.removeEventListener("focusin", note);
            document.removeEventListener("pointerdown", press, true);
            document.removeEventListener("close", check, true);
        }
    };
}
