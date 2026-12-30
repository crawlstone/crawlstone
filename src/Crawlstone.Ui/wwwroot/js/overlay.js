// The dialog and popover calls the browser offers to script only, imported lazily by
// Overlays/OverlayModule.cs. Blazor itself delivers the close and toggle events (@onclose, @ontoggle), so this
// module only opens, closes and reads, moves focus into what opened and back from a dismissed toast, holds Escape for
// a dialog whose action runs or whose page asks first (data-dismissible "false" or "ask"), and lets Escape reach a
// tooltip the pointer shows. Each call does nothing when the element is already in the asked state, or when it is
// gone because its component was removed meanwhile.

// What a person operates; a scroll container the browser makes focusable on its own is none of these
const controls = "button, [href], input, select, textarea, summary, [tabindex]:not([tabindex='-1'])";

let tooltipEscapeWatched = false;

// Where focus came from as it entered a toast region, to return to once a toast that held it is gone
const focusOrigins = new WeakMap();

// The popovers that close as focus leaves them
const closedOnFocusOut = new WeakSet();

// The roots whose triggers open their popover with the arrows
const openedOnArrows = new WeakSet();

// The dialogs whose cancel event this module watches, so Escape leaves one that holds it open
const escapeHeld = new WeakSet();

// The dialogs this module closes on a click outside
const closedOnOutsideClick = new WeakSet();

// The dialogs somebody typed or chose something in since they opened
const typedIn = new WeakSet();

// When each dialog opened. The second click of a double click on its opener lands on the backdrop
const openedAt = new WeakMap();
const doubleClickTime = 500;

// Controls of ours that change a value without an input event
const choices = "[role=option], [role=checkbox], [role=switch]";

// A modal dialog: top layer, inert page behind it, Escape closes it and focus returns to the opener. The browser
// focuses an autofocus element or the first focusable one, which may be a scroll container: focus moves on to a control
export function showModal(dialog) {
    if (!dialog || dialog.open) return;

    holdEscapeWhileNotDismissible(dialog);
    closeOnOutsideClick(dialog);
    dialog.showModal();
    if (!isOnControl(dialog)) firstControlIn(dialog)?.focus();
}

// Moves focus into an element that just opened: to its first control, else to the element itself, unless an
// autofocus control inside took focus already
export function focusInside(element) {
    if (!element || isOnControl(element)) return;

    (firstControlIn(element) ?? element).focus({ preventScroll: true });
}

// An open popover closes once focus moves to an element outside it, as Radix's DismissableLayer does. Focus that
// leaves the page names no element and keeps it open, and so does its trigger, whose click toggles it itself
export function closeOnFocusOut(popover) {
    if (!popover || closedOnFocusOut.has(popover)) return;

    closedOnFocusOut.add(popover);
    popover.addEventListener("focusout", event => {
        const target = event.relatedTarget;
        const outside = target && !popover.contains(target) && target.getAttribute("popovertarget") !== popover.id;

        if (outside && isPopoverOpen(popover)) popover.hidePopover();
    });
}

// The arrows open a menu here, not after a round trip, in which the next key would scroll the page or a table. The
// menu takes the focus as it opens, so that key is already its own
export function openOnArrows(root, popover) {
    if (!root || !popover || openedOnArrows.has(root)) return;

    openedOnArrows.add(root);
    root.addEventListener("keydown", event => {
        const opens = (event.key === "ArrowDown" || event.key === "ArrowUp")
            && !event.ctrlKey && !event.altKey && !event.metaKey;

        if (opens && !popover.contains(event.target)) showPopover(popover);
    });
}

// Remembers where focus came from each time it enters the region from outside
export function trackFocusOrigin(region) {
    if (!region || focusOrigins.has(region)) return;

    focusOrigins.set(region, null);
    region.addEventListener("focusin", event => {
        if (!region.contains(event.relatedTarget)) focusOrigins.set(region, event.relatedTarget);
    });
}

// A toast's button held focus and left with the toast, which drops focus on the body: it goes back to where it was
export function returnFocus(region) {
    const origin = region && focusOrigins.get(region);
    const lost = document.activeElement === document.body || region?.contains(document.activeElement);

    if (origin?.isConnected && lost) origin.focus({ preventScroll: true });
}

export function close(dialog) {
    if (dialog?.open) dialog.close();
}

// For a popover C# opens itself; its invoker's popovertarget opens it without script
export function showPopover(popover) {
    if (popover && !isPopoverOpen(popover)) popover.showPopover();
}

export function hidePopover(popover) {
    if (isPopoverOpen(popover)) popover.hidePopover();
}

// The toggle event Blazor delivers carries no newState, so a component reads the state it toggled to
export function isPopoverOpen(popover) {
    return popover?.matches(":popover-open") ?? false;
}

function isOnControl(element) {
    return element.contains(document.activeElement) && document.activeElement.matches(controls);
}

function firstControlIn(element) {
    return [...element.querySelectorAll(controls)].find(control => !control.disabled && control.checkVisibility());
}

// Razor offers no preventDefault on the cancel event, so a dialog whose action runs, or whose page asks before it
// closes, holds Escape here; the attribute is read at the event, as it changes while the dialog stays open
function holdEscapeWhileNotDismissible(dialog) {
    if (escapeHeld.has(dialog)) return;
    escapeHeld.add(dialog);

    dialog.addEventListener("cancel", event => {
        if (dialog.dataset.dismissible === "false" || dialog.dataset.dismissible === "ask") event.preventDefault();
    });
}

// A press that begins and ends on the backdrop asks the dialog to close as Escape does. It closes nothing while an
// action runs or once something was typed or chosen, which closedby="any" would lose, and with a list or menu open inside it
// closes that alone. A palette has closedby and loses nothing, so this is only for a browser that doesn't know it
function closeOnOutsideClick(dialog) {
    const light = dialog.getAttribute("closedby") === "any";
    if (light && "closedBy" in HTMLDialogElement.prototype) return;

    typedIn.delete(dialog);
    openedAt.set(dialog, performance.now());
    if (closedOnOutsideClick.has(dialog)) return;
    closedOnOutsideClick.add(dialog);

    let began = false;
    dialog.addEventListener("input", () => typedIn.add(dialog));
    dialog.addEventListener("pointerdown", event => began = isOnBackdrop(dialog, event) && !hasOpenPopup(dialog)
        && performance.now() - openedAt.get(dialog) > doubleClickTime);
    dialog.addEventListener("click", event => {
        if (event.target.closest(choices)) typedIn.add(dialog);

        const held = dialog.dataset.dismissible === "false" || dialog.dataset.outside === "keep"
            || (!light && typedIn.has(dialog));
        if (!began || held || !dialog.open || !isOnBackdrop(dialog, event)) return;

        began = false;
        if (dialog.dispatchEvent(new Event("cancel", { cancelable: true }))) dialog.close();
    });
}

// Toasts stand in a popover too, which a click elsewhere leaves alone
function hasOpenPopup(dialog) {
    return dialog.querySelector(":popover-open:not([role='region'])") !== null;
}

function isOnBackdrop(dialog, event) {
    const box = dialog.getBoundingClientRect();
    const inside = event.clientX >= box.left && event.clientX <= box.right
        && event.clientY >= box.top && event.clientY <= box.bottom;

    return event.target === dialog && !inside;
}

// Escape hides a tooltip the pointer shows, which keyboard focus elsewhere cannot reach (WCAG 1.4.13), and the hint
// shows again once the pointer has left it. One listener for the page, in the capture phase, so no handler that stops
// the key's propagation keeps it from the tooltip
export function dismissTooltipsOnEscape() {
    if (tooltipEscapeWatched) return;
    tooltipEscapeWatched = true;

    document.addEventListener("keydown", event => {
        if (event.key !== "Escape") return;

        for (const tooltip of document.querySelectorAll(":is(.tooltip, .chart-tooltip):hover")) {
            tooltip.setAttribute("data-escaped", "true");
            tooltip.addEventListener("pointerleave", () => tooltip.removeAttribute("data-escaped"), { once: true });
        }
    }, true);
}
