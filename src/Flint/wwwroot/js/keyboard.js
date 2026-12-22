// Prevents the browser's default action of the named keys on one element and does nothing else.
// A widget that moves focus with Home, End or the arrows names them here, so the page does not scroll under it;
// Blazor's @onkeydown:preventDefault cannot depend on the key. A key is named as KeyChord names it in C#:
// "ArrowDown" alone, "Alt+ArrowDown" with Alt held. A chord the widget does not name keeps its default, so browser
// shortcuts such as Alt+Left still work.

const handlers = new WeakMap();

export function preventKeys(element, keys) {
    release(element);

    const handler = event => {
        if (keys.includes(chordOf(event))) {
            event.preventDefault();
        }
    };

    element.addEventListener("keydown", handler);
    handlers.set(element, handler);
}

export function release(element) {
    const handler = handlers.get(element);
    if (!handler) return;

    element.removeEventListener("keydown", handler);
    handlers.delete(element);
}

// Control, Alt and Meta in that order before the key; Shift is left out, as it is part of the key typed
function chordOf(event) {
    const modifiers = [event.ctrlKey && "Control", event.altKey && "Alt", event.metaKey && "Meta"];

    return [...modifiers.filter(Boolean), event.key].join("+");
}
