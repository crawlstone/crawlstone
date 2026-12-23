// UX pass over the proxies page: import, test, switch off, remove, keyboard, screenshots and axe.
//   NODE_PATH=$(npm root -g) AXE_PATH=axe.min.js node docs/qa/S26/qa.js [baseUrl]
// Needs a running Crawlstone with demo data, whose test page a proxy on 127.0.0.1:5117 (HTTP) and
// :5118 (SOCKS5) reaches.
const { chromium } = require("playwright");

const base = process.argv[2] || "http://127.0.0.1:5110";
const out = "docs/qa/S26";
let failed = 0;

function expect(name, ok, seen) {
    if (!ok) failed++;
    console.log(`${ok ? "ok  " : "FAIL"} ${name}${ok ? "" : `: ${seen}`}`);
}

async function axe(page, name) {
    await page.addScriptTag({ path: process.env.AXE_PATH });
    const found = await page.evaluate(async () => (await window.axe.run()).violations
        .map(v => `${v.impact} ${v.id}: ${v.nodes.map(n => n.target.join(" ")).slice(0, 3).join(", ")}`));
    expect(`axe ${name}`, found.length === 0, found.join(" | "));
}

// Every width and theme of what the page shows now
async function shoot(page, name) {
    for (const theme of ["light", "dark"]) {
        await page.emulateMedia({ colorScheme: theme, reducedMotion: "reduce" });
        for (const width of [1440, 1024]) {
            await page.setViewportSize({ width, height: 900 });
            await page.waitForTimeout(400);
            await page.screenshot({ path: `${out}/${name}-${width}-${theme}.png` });
        }
        await axe(page, `${name} ${theme}`);
    }
    await page.setViewportSize({ width: 1440, height: 900 });
}

const focused = page => page.evaluate(() => {
    const e = document.activeElement;
    return `${e.tagName} ${e.getAttribute("aria-label") || e.textContent.trim().slice(0, 40)}`;
});

const rows = page => page.locator(".proxy-open");

async function choose(page, name, action) {
    await page.getByRole("button", { name: `Actions for ${name}`, exact: true }).click();
    await page.getByRole("menuitem", { name: action, exact: true }).click();
}

async function open(page, path) {
    await page.goto(base + path);
    await page.waitForSelector(".proxy-open, .empty-state");
    await page.waitForTimeout(800);
}

async function run() {
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH || "/opt/pw-browsers/chromium" });
    const context = await browser.newContext({ viewport: { width: 1440, height: 900 }, deviceScaleFactor: 1 });
    const page = await context.newPage();
    const errors = [];
    const frames = [];
    page.on("console", m => m.type() === "error" && errors.push(m.text()));
    page.on("websocket", socket => socket.on("framereceived", f => frames.push(f.payload.toString())));

    await open(page, "/proxies");
    await shoot(page, "populated");

    // Add by keyboard alone
    await page.getByRole("button", { name: "Add proxy" }).focus();
    await page.keyboard.press("Enter");
    await page.getByLabel("Host").fill("127.0.0.1");
    await page.getByLabel("Port").fill("5116");
    await page.getByLabel("User").fill("puser");
    await page.getByLabel("Password").fill("ppass-of-the-test");
    await page.getByLabel("Name", { exact: true }).fill("Local gost");
    await shoot(page, "add");
    await page.getByLabel("Name", { exact: true }).press("Enter");
    await page.getByRole("button", { name: "Local gost", exact: true }).waitFor();
    await page.waitForTimeout(2500);
    expect("added proxy is available", (await page.locator("tr", { hasText: "Local gost" }).innerText()).includes("Available"),
        await page.locator("tr", { hasText: "Local gost" }).innerText());
    expect("password not sent back", !frames.some(f => f.includes("ppass-of-the-test")), "found in a frame");

    // Wrong fields
    await page.getByRole("button", { name: "Add proxy" }).click();
    await page.locator("dialog[open] button[type=submit]").click();
    await page.waitForTimeout(500);
    await shoot(page, "add-errors");
    await page.keyboard.press("Escape");

    // A list of thousands with broken lines among them
    const lines = Array.from({ length: 3000 }, (_, i) =>
        i % 10 === 9 ? "not a proxy secret-word" : `dead${i}.proxy.invalid:8080:anna:secret-word`);
    lines.unshift("127.0.0.1:5117", "socks5://127.0.0.1:5118");
    await page.getByRole("button", { name: "Import" }).click();
    await page.getByLabel("Proxies, one per line").fill(lines.join("\n"));
    await shoot(page, "import");
    frames.length = 0;
    await page.getByRole("button", { name: "Preview" }).click();
    await page.getByText("will be added").waitFor({ timeout: 20000 });
    await shoot(page, "import-preview");
    expect("preview counts", (await page.locator(".proxy-preview").innerText()).includes("2,702 proxies will be added"),
        (await page.locator(".proxy-preview p").first().innerText()));
    expect("preview sends no password", !frames.some(f => f.includes("secret-word")), "found in a frame");
    const started = Date.now();
    await page.getByRole("button", { name: "Import 2,702 proxies" }).click();
    await page.getByText("2,702 proxies imported").waitFor({ timeout: 60000 });
    console.log(`     imported in ${Date.now() - started} ms`);
    await page.waitForTimeout(3000);
    await shoot(page, "testing");

    await open(page, "/proxies?state=available");
    await page.waitForTimeout(1000);
    const available = await rows(page).allInnerTexts();
    expect("the two local ones pass", ["127.0.0.1:5117", "127.0.0.1:5118"].every(a => available.includes(a)), available.join());
    await shoot(page, "filtered");

    await open(page, "/proxies?q=nowhere");
    await shoot(page, "filtered-empty");

    // Keyboard: rows, sheet, menu
    await open(page, "/proxies");
    const second = (await rows(page).nth(1).innerText()).trim();
    await rows(page).first().focus();
    await page.keyboard.press("ArrowDown");
    expect("arrow moves to the next row", (await focused(page)).includes(second), await focused(page));
    await page.keyboard.press("Enter");
    await page.locator("dialog[open]").waitFor();
    await page.waitForTimeout(500);
    await shoot(page, "edit");
    await page.keyboard.press("Escape");
    await page.waitForTimeout(500);
    expect("focus returns to the row", (await focused(page)).includes(second), await focused(page));

    await open(page, "/proxies?q=local");
    await page.getByRole("button", { name: "Actions for Local gost" }).focus();
    await page.keyboard.press("Enter");
    await page.waitForTimeout(300);
    await shoot(page, "menu");
    await page.keyboard.press("Escape");

    await choose(page, "Local gost", "Test");
    await page.getByText("The proxy passed its test").waitFor({ timeout: 20000 });
    await shoot(page, "tested");
    await choose(page, "Local gost", "Disable");
    await page.waitForTimeout(800);
    expect("disabled", (await page.locator("tr", { hasText: "Local gost" }).innerText()).includes("Disabled"), "not disabled");
    await choose(page, "Local gost", "Remove");
    await page.locator("dialog[open]").waitFor();
    await shoot(page, "remove");
    await page.getByRole("button", { name: "Remove proxy" }).click();
    await page.waitForTimeout(1500);
    expect("removed", await page.getByRole("button", { name: "Local gost", exact: true }).count() === 0, "still there");

    await page.setViewportSize({ width: 390, height: 844 });
    await page.screenshot({ path: `${out}/populated-390-light.png` });
    expect("no console errors", errors.length === 0, errors.join(" | "));
    await browser.close();
    console.log(`${failed} failed`);
    process.exit(failed ? 1 : 0);
}

run().catch(error => { console.error(error.message); process.exit(1); });
