// UX pass over the activity and request log pages: screenshots and axe.
//   NODE_PATH=$(npm root -g) AXE_PATH=axe.min.js node tools/qa/s21.js <part> [baseUrl]
// Parts: populated (the demo data), single (one state, named by STATE, of both pages).
const { chromium } = require("playwright");

const part = process.argv[2] || "populated";
const base = process.argv[3] || "http://127.0.0.1:5120";
const out = ".context/qa/S21";
const state = process.env.STATE;
const found = new Map();

async function ready(page, path, settle = 900) {
    await page.goto(base + path);
    await page.waitForLoadState("networkidle");
    await page.waitForSelector("h1");
    await page.evaluate(() => document.fonts.ready);
    await page.waitForTimeout(settle);
}

async function check(page, name) {
    const layout = await page.evaluate(() => {
        const content = document.querySelector(".shell-content");
        const clipped = [...document.querySelectorAll("td, th")]
            .filter(e => e.checkVisibility() && e.scrollWidth > e.clientWidth + 1)
            .map(e => e.textContent.trim().slice(0, 30));
        return { wide: content && content.scrollWidth > content.clientWidth + 1, clipped: [...new Set(clipped)].slice(0, 5) };
    });
    if (layout.wide) console.log(`${name}: scrolls sideways`);
    if (layout.clipped.length) console.log(`${name}: overflowing cells: ${layout.clipped.join(" / ")}`);

    await page.addScriptTag({ path: process.env.AXE_PATH });
    const violations = await page.evaluate(async () => (await window.axe.run()).violations
        .map(v => `${v.impact} ${v.id}: ${v.nodes.map(n => n.target.join(" ")).slice(0, 3).join(", ")}`));
    violations.forEach(v => found.set(v, [...(found.get(v) || []), name]));
}

async function shot(page, name, axe = true) {
    await page.waitForTimeout(300);
    await page.screenshot({ path: `${out}/${name}.png` });
    if (axe) await check(page, name);
}

async function run() {
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH || "/opt/pw-browsers/chromium" });
    const errors = [];
    const widths = part === "populated" ? [1440, 1024, 390] : [1440, 1024];
    for (const theme of ["light", "dark"]) {
        for (const width of widths) {
            const context = await browser.newContext(
                { viewport: { width, height: width === 390 ? 844 : 900 }, colorScheme: theme, reducedMotion: "reduce" });
            const page = await context.newPage();
            page.on("console", m => m.type() === "error" && errors.push(`${m.text().slice(0, 160)} ${m.location().url}`));
            const suffix = `${width}-${theme}`;
            const name = state || "populated";

            await ready(page, "/");
            await shot(page, `activity-${name}-${suffix}`);
            if (part === "populated") {
                await page.getByText("Show as a table").click();
                await shot(page, `activity-table-${suffix}`);
            }

            await ready(page, "/request-log");
            await shot(page, `request-log-${name}-${suffix}`);
            if (part === "populated") {
                await page.locator(".request-open").first().click();
                await page.locator("dialog[open]").waitFor();
                await shot(page, `request-log-sheet-${suffix}`);
                await page.keyboard.press("Escape");
                await ready(page, "/request-log?q=zzzz&outcome=failed");
                await shot(page, `request-log-filtered-empty-${suffix}`);
                await ready(page, "/request-log?outcome=failed&range=24h&error=timeout&host=blog.example");
                await shot(page, `request-log-filtered-${suffix}`);
            }
            await context.close();
        }
    }
    await browser.close();
    for (const [v, pages] of found) console.log(`AXE ${v}\n   on ${pages.length}: ${pages.slice(0, 4).join(", ")}`);
    console.log(found.size ? "" : "axe clean", "console errors:", [...new Set(errors)].slice(0, 5));
}

run().catch(error => { console.error(error.message); process.exit(1); });
