// What only the browser knows: the time zone its user reads times in
export function timeZone() {
    return Intl.DateTimeFormat().resolvedOptions().timeZone;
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
