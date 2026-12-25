// Loading, outage, long content and error states of the activity and request log pages, with axe on each.
//   NODE_PATH=$(npm root -g) AXE_PATH=axe.min.js node tools/qa/s21-states.js <state> [baseUrl]
// The caller brings the database into the state: a table lock, inserted records, or refused connections.
const { chromium } = require("playwright");

const state = process.argv[2];
const base = process.argv[3] || "http://127.0.0.1:5122";

async function run() {
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH || "/opt/pw-browsers/chromium" });
    for (const theme of ["light", "dark"]) {
        for (const width of [1440, 1024]) {
            const context = await browser.newContext(
                { viewport: { width, height: 900 }, colorScheme: theme, reducedMotion: "reduce" });
            const page = await context.newPage();
            for (const [name, path] of [["activity", "/"], ["request-log", "/request-log"]]) {
                await page.goto(base + path);
                await page.waitForTimeout(state === "loading" ? 2000 : 3500);
                const file = `${name}-${state}-${width}-${theme}`;
                await page.screenshot({ path: `.context/qa/S21/${file}.png` });
                await page.addScriptTag({ path: process.env.AXE_PATH });
                const found = await page.evaluate(async () => (await window.axe.run()).violations
                    .map(v => `${v.impact} ${v.id}: ${v.nodes.map(n => n.target.join(" ")).slice(0, 3).join(", ")}`));
                console.log(file, found.join(" | ") || "axe clean");
                if (state === "long" && name === "request-log") {
                    await page.locator(".request-open").first().click();
                    await page.waitForTimeout(800);
                    await page.screenshot({ path: `.context/qa/S21/request-log-long-sheet-${width}-${theme}.png` });
                }
            }
            await context.close();
        }
    }
    await browser.close();
}

run().catch(error => { console.error(error.message); process.exit(1); });
