// Loads the page again once Flint is ready. A reload on a timer would end on the browser's own error page.
import { whenReady } from "./readiness.js";

await whenReady();
location.reload();
