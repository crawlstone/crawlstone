// Focus over a slow line, counted: the heading after the dialog of /api-keys?action=issue, a setting saved while the
// person goes on to another field, and Settings asked for while a search is under way. It issues keys and changes a
// setting of the database.   NODE_PATH=$(npm root -g) node tools/qa/focus-slow.js [port] [tries] [delays] [parts]
// The app runs on the port (tools/qa/serve.sh), the script delays each way through a proxy on the next one.
const net = require("net");
const { chromium } = require("playwright");

const port = Number(process.argv[2] || 5120);
const tries = Number(process.argv[3] || 10);
const delays = (process.argv[4] || "0,75,250").split(",").map(Number);
const parts = (process.argv[5] || "keys,save,search").split(",");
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
const open = async (browser, path, theme = "light", width = 1440) => {
    const context = await browser.newContext({ viewport: { width, height: 900 }, colorScheme: theme,
        permissions: ["clipboard-read", "clipboard-write"] });
    const page = await context.newPage();
    page.on("pageerror", error => errors.push(error.message));
    await page.goto(base + path);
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
        await page.goto(`${base}/api-keys?action=issue`);
        await dialog(page).waitFor();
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

// RS28G-2: a save under way takes the focus from nobody who has gone on
async function save(browser) {
    const page = await open(browser, "/settings/search");
    const rows = page.locator(".setting-row").filter({ has: page.locator("input[inputmode=numeric]") });
    const first = rows.nth(0).locator("input");
    const other = rows.nth(1).locator("input");
    const firstPath = await rows.nth(0).getAttribute("data-path");
    const otherPath = await rows.nth(1).getAttribute("data-path");
    const kept = { clicked: {}, tabbed: {}, stayed: {} };
    const before = await first.inputValue();
    const type = async value => {
        await first.fill(String(value));
        await rest(page);
        await first.press("Enter");
    };
    for (let i = 0; i < tries; i++) {
        await type(2 + i % 2);
        await other.click();
        await rest(page);
        count(kept.clicked, (await focused(page)).replace(otherPath, "the other field"));
        if (i === 0) await shot(page, `save-other-field-${state.delay}`);

        // Tab on past the row's own controls, until another row's field has the focus
        await type(4 + i % 2);
        const elsewhere = () => page.evaluate(path => document.activeElement.matches("input") &&
            document.activeElement.closest("[data-path]")?.dataset.path !== path, firstPath);
        for (let tab = 0; tab < 12 && !await elsewhere(); tab++) await page.keyboard.press("Tab");
        const went = await focused(page);
        await rest(page);
        count(kept.tabbed, await focused(page) === went && await elsewhere()
            ? "in the field the person went to" : `moved from ${went} to ${await focused(page)}`);
        if (i === 0) await shot(page, `save-tabbed-on-${state.delay}`);

        await type(2 + (i + 1) % 2);
        await rest(page);
        count(kept.stayed, await focused(page));
    }
    await type(before);
    await rest(page);
    for (const [way, at] of Object.entries(kept)) console.log(state.delay, "save", way, JSON.stringify(at));
    await page.context().close();
}

// RS28G-3: Settings asked for while a search is under way still names a section
async function search(browser) {
    const page = await open(browser, "/settings/webhooks");
    const landed = {};
    for (let i = 0; i < tries; i++) {
        await nav(page, "Jobs");
        await rest(page);
        await nav(page, "Settings");
        await rest(page);
        await page.getByRole("navigation", { name: "Setting sections" }).getByRole("link", { name: "Webhooks" }).click();
        await rest(page);
        const box = page.getByRole("searchbox", { name: "Search all settings" });
        await box.pressSequentially("secret");
        // Leaving the field hands the text on at once, and the link is pressed with it
        await nav(page, "Settings");
        await rest(page);
        await rest(page);
        const current = await page.locator(".settings-nav a[aria-current=page]").count();
        count(landed, `${new URL(page.url()).pathname}${new URL(page.url()).search}, ${current} section marked`);
    }
    console.log(state.delay, "search", JSON.stringify(landed));
    await shot(page, `search-then-settings-${state.delay}`);
    await page.context().close();
}

(async () => {
    await new Promise(done => proxy.listen(port + 1, "127.0.0.1", done));
    const browser = await chromium.launch({ executablePath: "/opt/pw-browsers/chromium" });
    const all = { keys, save, search };
    for (const delay of delays) {
        state.delay = delay;
        for (const part of parts) await all[part](browser).catch(error => console.log(delay, part, error.message.slice(0, 400)));
    }
    await browser.close();
    proxy.close();
    console.log("page errors:", errors.length, errors.slice(0, 3).join(" | "));
    process.exit(0);
})();
