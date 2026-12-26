// Focus that the server moves after a round trip, by which the person may be somewhere else. It moves only from within
// home, from an ancestor of home such as the body, or from a dialog that has closed, and both are decided here at once
export function focusFrom(home, target) {
    const active = document.activeElement;
    const free = !active || home?.contains(active) || active.contains(home)
        || active.closest("dialog:not([open])") !== null;

    if (free) target?.focus();
}

// The first control a form's validation marked, whichever kind it is
export function focusInvalid(form) {
    form?.querySelector('[aria-invalid="true"]')?.focus();
}
