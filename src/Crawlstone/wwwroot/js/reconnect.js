// After a restart Blazor reaches a Crawlstone that doesn't know the tab's session, or has given up before it was back.
// Then the page starts anew by itself, unless a dialog holds what a reload would lose: a secret that is shown once, which
// Components/Secrets marks with data-shown-once, or what somebody typed.
import { whenReady } from "./readiness.js";

const kept = "dialog[open] :is(input, textarea, [data-shown-once])";
const lost = ["failed", "rejected", "resume-failed"];
const banner = document.getElementById("components-reconnect-modal");
let waiting = null;

async function restart() {
    waiting = new AbortController();
    const { signal } = waiting;

    if (await whenReady(signal) && !document.querySelector(kept)) location.reload();
}

banner?.addEventListener("components-reconnect-state-changed", ({ detail: { state } }) => {
    if (lost.includes(state) && !waiting) {
        restart();
    } else if (state === "hide") {
        // Connected again after all, by the button for example
        waiting?.abort();
        waiting = null;
    }
});
