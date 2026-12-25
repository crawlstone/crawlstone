// Slice F26: what changed, at four widths and in both themes, with axe-core, and the screenshots of the UX pass.
// Against a running app with fresh demo data. It adds one SOCKS5 proxy, for its line in the audit log.
//   NODE_PATH=$(npm root -g) CHROME_PATH=... AXE_PATH=axe.min.js node tools/qa/f26.js [appPort]
const { chromium } = require("playwright");

const base = `http://127.0.0.1:${process.argv[2] || 5120}`;
const out = ".context/qa/F26";
const job = "/jobs/0000003a-0521-4001-8000-000000000001";
const heights = { 1440: 900, 1366: 768, 1280: 800, 1024: 768, 390: 844 };
const found = [];
let shots = 0;

const settle = page => page.waitForTimeout(800);
async function go(page, path) {
    await page.goto(base + path);
    await page.waitForLoadState("networkidle");
    await page.locator("h1").first().waitFor();
    await settle(page);
}

async function check(page, name, shoot) {
    const sideways = await page.evaluate(() => [document.documentElement, ...document.querySelectorAll(".shell-content, dialog[open]")]
        .some(e => e.scrollWidth > e.clientWidth + 1));
    if (sideways) found.push(`${name}: scrolls sideways`);
    if (process.env.AXE_PATH) {
        await page.addScriptTag({ path: process.env.AXE_PATH });
        const bad = await page.evaluate(async () => (await window.axe.run()).violations
            .map(v => `${v.impact} ${v.id} ${v.nodes.slice(0, 2).map(n => n.target).join(" ")}`));
        bad.forEach(v => found.push(`${name}: axe ${v}`));
    }
    if (shoot) {
        await page.screenshot({ path: `${out}/${name}.png` });
        shots++;
    }
}

const firstRow = page => page.locator("main tbody tr.data-table-row:not([aria-hidden])").first();

async function hover(page, row) {
    const box = await row.boundingBox();
    await page.mouse.move(box.x + box.width * 0.6, box.y + box.height / 2);
    await page.waitForTimeout(300);
}

// name, path, what to do there first, the "width-theme" kept as screenshots
const states = [
    ["request-log-populated", "/request-log", null, ["1440-light"]],
    ["request-log-filtered", "/request-log?range=24h&outcome=failed", null, ["1024-dark"]],
    ["request-log-empty", "/request-log?host=nothing.invalid", null, ["1440-light"]],
    ["request-sheet-options", "/request-log", async page => {
        await firstRow(page).locator("[data-row-action]").click();
        await page.locator("dialog[open]").waitFor();
        await settle(page);
    }, ["1440-dark"]],
    ["activity-populated", "/", null, ["1440-light", "1024-dark"]],
    ["api-keys-revoke", "/api-keys", async page => {
        await page.locator("main tbody tr:not([aria-hidden])").first().locator("td").last().locator("button").first().click();
        await page.getByRole("menuitem", { name: /Revoke/ }).click();
        await page.locator("dialog[open]").waitFor();
        await settle(page);
    }, ["1440-light", "1024-dark", "390-light"]],
    ["audit-log-proxy", "/audit-log", null, ["1440-light"]],
    ["jobs-hover", "/jobs", page => hover(page, firstRow(page)), ["1440-light"]],
    ["job-pages", job, null, ["1024-dark", "390-light"]],
    ["proxies-hover", "/proxies", page => hover(page, firstRow(page)), ["1440-light"]]
];

(async () => {
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH });

    const setup = await browser.newPage();
    await go(setup, "/proxies");
    if (!await setup.getByText("Gateway socks").count()) {
        await setup.getByRole("button", { name: "Add proxy" }).click();
        const dialog = setup.locator("dialog[open]");
        await dialog.getByLabel("Name").fill("Gateway socks");
        await dialog.getByRole("combobox", { name: "Type" }).click();
        await setup.getByRole("option", { name: "SOCKS5" }).click();
        await dialog.getByLabel("Host").fill("socks.proxy.example");
        await dialog.getByLabel("Port").fill("1080");
        await dialog.getByRole("button", { name: /^(Add|Save)/ }).click();
        await setup.getByText("Gateway socks").first().waitFor();
    }
    await setup.close();

    for (const theme of ["light", "dark"]) {
        for (const [width, height] of Object.entries(heights)) {
            const context = await browser.newContext(
                { viewport: { width: +width, height }, colorScheme: theme, reducedMotion: "reduce" });
            const page = await context.newPage();
            page.on("console", m => m.type() === "error" && found.push(`${theme} ${width}: console ${m.text()}`));
            for (const [name, path, act, keep] of states) {
                if (width === "390" && !["job-pages", "activity-populated", "api-keys-revoke"].includes(name)) continue;
                try {
                    await go(page, path);
                    if (act) await act(page);
                    await check(page, `${name}-${width}-${theme}`, keep.includes(`${width}-${theme}`));
                } catch (error) {
                    found.push(`${name}-${width}-${theme}: ${error.message.split("\n")[0]}`);
                }
            }
            await context.close();
        }
    }
    await browser.close();
    console.log(`${shots} screenshots, ${found.length} findings`);
    found.forEach(line => console.log(line));
})().catch(error => { console.error(error); process.exit(1); });
