// Screenshots of the gallery, the shell and the access documents for a UX pass, against a running Crawlstone.
//   NODE_PATH=$(npm root -g) node scripts/qa/shots.js [baseUrl] [outDir]
// ERROR_PATH is a page that throws, for the error document with "Try again"; /error alone offers none.
// Set AXE_PATH to axe.min.js to run axe-core on every shot; serious and critical violations are listed.
const { chromium } = require("playwright");
const fs = require("fs");

const base = process.argv[2] || "http://127.0.0.1:5080";
const out = process.argv[3] || ".context/qa";
const axe = process.env.AXE_PATH;
const failing = process.env.ERROR_PATH || "/error";
const sizes = { 1440: [1440, 900], 1024: [1024, 768], phone: [390, 844] };
const problems = [];

async function ready(page) {
    await page.waitForLoadState("networkidle");
    await page.waitForSelector("h1, .document");
    await page.evaluate(() => document.fonts.ready);
    await page.waitForTimeout(600);
}

async function check(page, name) {
    const small = await page.evaluate(() => [...document.querySelectorAll("body *")]
        .filter(e => e.checkVisibility() && [...e.childNodes].some(n => n.nodeType === 3 && n.textContent.trim()))
        .filter(e => parseFloat(getComputedStyle(e).fontSize) < 12).map(e => e.className));
    const wide = await page.evaluate(() => [document.documentElement, document.querySelector(".shell-content")]
        .some(e => e && e.scrollWidth > e.clientWidth + 1));
    if (small.length) problems.push(`${name}: text under 12 px: ${small}`);
    if (wide) problems.push(`${name}: scrolls sideways`);
    if (!axe) return;

    await page.addScriptTag({ path: axe });
    const found = await page.evaluate(async () => (await window.axe.run()).violations
        .filter(v => v.impact === "serious" || v.impact === "critical")
        .map(v => `${v.id}: ${v.nodes.map(n => n.target.join(" ")).slice(0, 4).join(", ")}`));
    found.forEach(v => problems.push(`${name}: axe ${v}`));
}

async function shot(page, name) {
    await page.waitForTimeout(400);
    await page.screenshot({ path: `${out}/${name}.png` });
    await check(page, name);
}

// The shell scrolls inside itself, so a long page is shot in a viewport as tall as its content
async function tall(page, width, name) {
    const height = await page.evaluate(() => document.querySelector(".shell-content").scrollHeight + 49);
    await page.setViewportSize({ width, height });
    await shot(page, name);
}

async function documents(page, open, name) {
    for (const [document, path] of [["access-denied", "/access-denied"], ["sign-in-failed", "/sign-in-failed"],
        ["error", failing]]) {
        await open(path);
        await shot(page, name(document));
    }
}

async function run() {
    fs.mkdirSync(out, { recursive: true });
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH || "/opt/pw-browsers/chromium" });
    for (const theme of ["light", "dark"]) {
        for (const [size, [width, height]] of Object.entries(sizes)) {
            const context = await browser.newContext(
                { viewport: { width, height }, colorScheme: theme, reducedMotion: "reduce" });
            const page = await context.newPage();
            page.on("console", m => m.type() === "error" && problems.push(`${theme} ${size}: console ${m.text()}`));
            const name = part => `${part}-${size}-${theme}`;
            const open = async path => { await page.goto(base + path); await ready(page); };

            await open("/jobs");
            await shot(page, name("shell"));
            if (size === "phone") {
                await page.getByRole("button", { name: "Open navigation" }).click();
                await shot(page, name("navigation"));
                await page.keyboard.press("Escape");
                await documents(page, open, name);
            } else {
                await page.keyboard.press("Control+k");
                await page.waitForSelector(".command-palette[open]");
                await shot(page, name("palette"));
                await page.keyboard.press("Escape");
                await page.waitForSelector(".command-palette[open]", { state: "detached" }).catch(() => {});
                await page.waitForTimeout(300);
                await page.keyboard.press("?");
                await page.waitForSelector(".shortcuts");
                await shot(page, name("shortcuts"));
                await page.keyboard.press("Escape");
                await page.getByRole("button", { name: "Account" }).click();
                await shot(page, name("account"));
                await page.keyboard.press("Escape");
                await documents(page, open, name);
                await open("/dev/ui");
                await tall(page, width, name("gallery"));
            }
            await context.close();
        }
    }
    await browser.close();
    console.log(problems.length ? problems.join("\n") : "no problems found");
}

run().catch(error => { console.error(error.message); process.exit(1); });
