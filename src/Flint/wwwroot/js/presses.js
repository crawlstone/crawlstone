// Drops what a person pressed once and the browser reports again: the later clicks of a double click, which land on
// whatever took the first control's place, and a held Enter. Blazor and the browser itself see neither.
// Loaded by Components/App.razor before the circuit starts, for the life of the page.

const controls = "button, a[href], input[type=submit], [role=menuitem], [role=menuitemradio], [role=option]";

// Where every press counts: <Button Repeats>, and what one switches there and back
const repeating = "[data-repeats], [role=switch], [role=checkbox], [role=tab]";

// Whether the first of a row of quick clicks was on a control where every press counts
let repeats = false;

const drop = event => {
    event.preventDefault();
    event.stopImmediatePropagation();
};

const onClick = event => {
    const control = event.target.closest?.(controls);
    const counts = !!control?.matches(repeating);
    if (event.detail <= 1) repeats = counts;
    else if (control && !(counts && repeats)) drop(event);
};

// Typing goes on: a plain Enter in a textarea is a line, and a space is a letter outside a menu
const isTyped = event =>
    event.key === "Enter"
        ? !!event.target.closest?.("textarea, [contenteditable]") && !event.ctrlKey && !event.metaKey
        : event.key !== " " || !event.target.closest?.("[role=menu]");

const onKeyDown = event => {
    if (event.repeat && !event.isComposing && !isTyped(event)) drop(event);
};

window.addEventListener("click", onClick, true);
window.addEventListener("keydown", onKeyDown, true);
