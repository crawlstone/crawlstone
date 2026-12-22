// After a restart Blazor reaches a Flint that doesn't know the tab's session, or has given up before it was back. The
// page starts anew by itself, unless a dialog is open: it can show a key that nobody sees twice.
import { whenReady } from "./readiness.js";

const banner = document.getElementById("components-reconnect-modal");

async function start() {
    await whenReady();
    if (!document.querySelector("dialog[open]")) location.reload();
}

banner?.addEventListener("components-reconnect-state-changed", event => {
    if (["failed", "rejected", "resume-failed"].includes(event.detail.state)) start();
});
