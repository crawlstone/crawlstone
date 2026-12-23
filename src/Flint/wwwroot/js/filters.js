// Empties the search fields of a list at the press on its "Clear filters", in place of the answer, which over a slow line
// would wipe what was typed since. The server hears of the empty field right before the press.
// Loaded by Components/App.razor after presses.js, whose dropped clicks never come here.

window.addEventListener("click", event => {
    if (!event.target.closest?.("[data-clears-filters]")) return;

    for (const field of document.querySelectorAll("[data-filter]")) {
        if (field.value === "") continue;

        field.value = "";
        field.dispatchEvent(new Event("input", { bubbles: true }));
    }
}, true);
