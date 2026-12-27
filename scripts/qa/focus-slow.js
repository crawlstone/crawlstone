// Focus over a slow line, counted: the heading after the dialog of /api-keys?action=issue. It issues keys.
//   NODE_PATH=$(npm root -g) node scripts/qa/focus-slow.js [port] [tries] [delays]
// The app runs on the port (scripts/qa/serve.sh), the script delays each way through a proxy on the next one.
const net = require("net");
const { chromium } = require("playwright");

const port = Number(process.argv[2] || 5120);
const tries = Number(process.argv[3] || 10);
const delays = (process.argv[4] || "0,75,250").split(",").map(Number);
const shots = process.env.SHOTS;
const base = `http://127.0.0.1:${port + 1}`;
const state = { delay: 0 };
const forward = (from, to) => {
    from.on("data", chunk => setTimeout(() => to.writable && to.write(chunk), state.delay));
    from.on("end", () => setTimeout(() => to.end(), state.delay));
    from.on("error", () => to.destroy());
};
const proxy = net.createServer(client => {
    const server = net.connect(port, "127.0.0.1");
    forward(client, server);
    forward(server, client);
});
const errors = [];

const focused = page => page.evaluate(() => {
    const e = document.activeElement;
    const name = e.getAttribute("aria-label") || e.closest("[data-path]")?.dataset.path
        || (e === document.body || e.id === "main" ? "" : e.innerText?.trim().slice(0, 30));
    return `${e.tagName} ${name || ""}`.trim();
});
const count = (into, key) => into[key] = (into[key] || 0) + 1;
const rest = page => page.waitForTimeout(8 * state.delay + 900);
const shot = async (page, name) => shots && page.screenshot({ path: `${shots}/${name}.png` });
// A container that starts or stops changes the machine's interfaces, and Chrome then drops what it is loading: the page
// stays blank. Only such a load is repeated.
const load = async (page, path, ready) => {
    let dropped;
    const watch = request => dropped ||= request.failure()?.errorText === "net::ERR_NETWORK_CHANGED";
    page.on("requestfailed", watch);
    for (let left = 4; ; left--) {
        dropped = false;
        try {
            await page.goto(base + path);
            await ready.waitFor();
            break;
        } catch (error) {
            if (!dropped || !left) throw error;
            console.log(state.delay, "network changed, loading again", path);
        }
    }
    page.off("requestfailed", watch);
};
const open = async (browser, path, theme = "light", width = 1440) => {
    const context = await browser.newContext({ viewport: { width, height: 900 }, colorScheme: theme,
        permissions: ["clipboard-read", "clipboard-write"] });
    const page = await context.newPage();
    page.on("pageerror", error => errors.push(error.message));
    await load(page, path, page.getByRole("navigation", { name: "Main" }));
    await page.waitForLoadState("networkidle");
    await page.waitForTimeout(20 * state.delay + 1500);
    return page;
};
const nav = (page, name) => page.getByRole("navigation", { name: "Main" }).getByRole("link", { name }).click();
const dialog = page => page.locator("dialog[open]");

// RS28G-1: the heading has the focus once the dialog is gone, however it was arrived at and left
async function keys(browser) {
    const page = await open(browser, "/jobs");
    const landed = { load: {}, cancel: {}, palette: {}, issued: {}, back: {} };
    const arrive = async () => {
        await load(page, "/api-keys?action=issue", dialog(page));
        await page.waitForTimeout(20 * state.delay + 1200);
    };
    for (let i = 0; i < tries; i++) {
        await arrive();
        if (i === 0) await shot(page, `issue-open-${state.delay}`);
        await page.keyboard.press("Escape");
        await rest(page);
        count(landed.load, await focused(page));
        if (i === 0) await shot(page, `issue-escaped-${state.delay}`);

        await arrive();
        await dialog(page).getByRole("button", { name: "Cancel" }).click();
        await rest(page);
        count(landed.cancel, await focused(page));

        // By the command palette from another page: an arrival over the circuit
        await nav(page, "Jobs");
        await rest(page);
        await page.keyboard.press("Control+k");
        await dialog(page).waitFor();
        await page.keyboard.type("Issue");
        await rest(page);
        await page.keyboard.press("Enter");
        await dialog(page).filter({ hasText: "Issue API key" }).waitFor();
        await rest(page);
        await page.keyboard.press("Escape");
        await rest(page);
        count(landed.palette, await focused(page));

        // Back and forward leave no dialog behind, and the heading has the focus
        await page.goBack();
        await rest(page);
        await page.goForward();
        await rest(page);
        count(landed.back, `${await dialog(page).count()} dialog, ${await focused(page)}`);

        await arrive();
        await dialog(page).getByLabel("Name").fill(`fake-focus-${state.delay}-${i}-${Date.now()}`);
        await page.keyboard.press("Enter");
        await dialog(page).getByRole("button", { name: "Copy" }).waitFor();
        await rest(page);
        await dialog(page).getByRole("button", { name: "Copy" }).click();
        await rest(page);
        await dialog(page).getByRole("button", { name: /I have stored it/ }).click();
        await rest(page);
        count(landed.issued, await focused(page));
    }
    for (const [way, at] of Object.entries(landed)) console.log(state.delay, "issue", way, JSON.stringify(at));
    await page.context().close();
}

(async () => {
    await new Promise(done => proxy.listen(port + 1, "127.0.0.1", done));
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH || "/opt/pw-browsers/chromium" });
    for (const delay of delays) {
        state.delay = delay;
        await keys(browser).catch(error => console.log(delay, error.message.slice(0, 400)));
    }
    await browser.close();
    proxy.close();
    console.log("page errors:", errors.length, errors.slice(0, 3).join(" | "));
    process.exit(0);
})();
