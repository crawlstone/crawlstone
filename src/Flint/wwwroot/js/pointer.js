// Highlights follow the pointer without a message per move: .NET hears of an option only when the pointer is on one
// that is not highlighted, so moving within an option, or over the highlighted one, sends nothing. A list's options
// carry data-option, and the highlighted one data-active="true" or the focus; a disabled one counts as none.
// Imported by Primitives/PointerHighlight.cs.

const watches = new WeakMap();

export function watch(list, target, reportsLeave) {
    if (!list) return;
    release(list);

    // The option the pointer is on, and the one .NET was told of and has not highlighted
    let over = null;
    let told = null;
    let wheeled = false;

    const call = (name, ...args) => target.invokeMethodAsync(name, ...args).catch(() => {});
    const isActive = option => option.dataset.active === "true" || option === document.activeElement;
    const isSettled = option => isActive(option) && list.dataset.navigation !== "keyboard";

    const leave = () => {
        if (reportsLeave && over) call("PointerLeftAsync", Number(over.dataset.option));
        over = null;
        told = null;
    };

    const onMove = async event => {
        const option = event.target.closest("[data-option]:not([aria-disabled=true])");
        if (!option || !list.contains(option)) {
            leave();
            return;
        }

        over = option;
        if (option === told || isSettled(option)) return;

        told = option;
        await call("PointerOverAsync", Number(option.dataset.option), event.pointerType);

        // Highlighted now, so a later move that finds it without the highlight tells again
        if (told === option && isActive(option)) told = null;
    };

    const onWheel = async () => {
        if (wheeled || list.dataset.navigation !== "keyboard") return;

        wheeled = true;
        await call("WheelAsync");
        wheeled = false;
    };

    list.addEventListener("pointermove", onMove);
    list.addEventListener("pointerleave", leave);
    list.addEventListener("wheel", onWheel, { passive: true });

    watches.set(list, () => {
        list.removeEventListener("pointermove", onMove);
        list.removeEventListener("pointerleave", leave);
        list.removeEventListener("wheel", onWheel);
    });
}

export function release(list) {
    if (!list) return;

    watches.get(list)?.();
    watches.delete(list);
}
