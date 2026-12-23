// The first match in the order of the page, scrolled into view as a browser does for any focus.
export function focusFirst(selector) {
    document.querySelector(selector)?.focus();
}
