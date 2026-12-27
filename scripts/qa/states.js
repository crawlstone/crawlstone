// Open overlays, palette states, phone width and focus order of the shell and gallery, with axe on each.
//   NODE_PATH=$(npm root -g) AXE_PATH=axe.min.js node scripts/qa/states.js [baseUrl] [outDir]
const { chromium } = require("playwright");

const base = process.argv[2] || "http://127.0.0.1:5080";
const out = process.argv[3] || ".context/qa";
const axe = process.env.AXE_PATH;

async function ready(page, path) {
    await page.goto(base + path);
    await page.waitForLoadState("networkidle");
    await page.waitForSelector("h1, .document");
    await page.evaluate(() => document.fonts.ready);
    await page.waitForTimeout(800);
}

async function shot(page, name) {
    await page.waitForTimeout(600);
    await page.screenshot({ path: `${out}/${name}.png` });
    if (!axe) return;

    await page.addScriptTag({ path: axe });
    const found = await page.evaluate(async () => (await window.axe.run()).violations
        .map(v => `${v.impact} ${v.id}: ${v.nodes.map(n => n.target.join(" ")).slice(0, 4).join(", ")}`));
    console.log(`${name}: ${found.length ? found.join(" | ") : "axe clean"}`);
}

const focused = page => page.evaluate(() => {
    const e = document.activeElement;
    const s = getComputedStyle(e);
    const ring = s.outlineStyle !== "none" && s.outlineWidth !== "0px" || s.boxShadow !== "none";
    const name = (e.getAttribute("aria-label") || e.textContent || e.value || "").trim().replace(/\s+/g, " ");
    return `${e.tagName.toLowerCase()} ${e.getAttribute("role") || ""} "${name.slice(0, 30)}" ${ring ? "" : "NO RING"}`;
});

async function tabs(page, label, count) {
    const seen = [];
    for (let i = 0; i < count; i++) {
        await page.keyboard.press("Tab");
        await page.waitForTimeout(150);
        seen.push(await focused(page));
    }
    console.log(`${label}:\n  ${seen.join("\n  ")}`);
}

async function press(page, ...keys) {
    for (const key of keys) {
        await page.keyboard.press(key);
        await page.waitForTimeout(600);
    }
}

async function run() {
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH || "/opt/pw-browsers/chromium" });
    for (const theme of ["light", "dark"]) {
        for (const [size, width, height] of [["1440", 1440, 900], ["1024", 1024, 768], ["phone", 390, 844]]) {
            const context = await browser.newContext(
                { viewport: { width, height }, colorScheme: theme, reducedMotion: "reduce" });
            const page = await context.newPage();
            const name = part => `${part}-${size}-${theme}`;

            await ready(page, "/jobs");
            await press(page, "Control+k");
            await page.keyboard.type("zzzz");
            await shot(page, name("palette-empty"));
            await press(page, "Escape");
            if (size === "phone") {
                await press(page, "Control+k");
                await shot(page, name("palette"));
                await press(page, "Escape", "?");
                await shot(page, name("shortcuts"));
                await press(page, "Escape");
                await page.getByRole("button", { name: "Account" }).click();
                await shot(page, name("account"));
            } else {
                await ready(page, "/dev/ui");
                const open = async (part, locator, keys = []) => {
                    await locator.scrollIntoViewIfNeeded();
                    await locator.focus();
                    await press(page, "Enter", ...keys);
                    await shot(page, name(part));
                    await press(page, "Escape");
                };
                await open("dialog", page.getByRole("button", { name: "Open dialog" }));
                await open("sheet", page.getByRole("button", { name: "Open sheet" }));
                await open("popover", page.getByRole("button", { name: "Open popover" }));
                await open("menu", page.getByRole("button", { name: "Key actions" }));
                await open("select", page.getByRole("combobox", { name: "Country" }));
                await page.getByRole("combobox", { name: "Host" }).scrollIntoViewIfNeeded();
                await page.getByRole("combobox", { name: "Host" }).focus();
                await press(page, "ArrowDown");
                await shot(page, name("combobox"));
                await press(page, "Escape");
                await page.getByRole("button", { name: "Show toast" }).click();
                await shot(page, name("toast"));
            }
            await context.close();
        }
    }

    const page = await browser.newPage({ viewport: { width: 1440, height: 900 } });
    await ready(page, "/jobs");
    await tabs(page, "shell tab order", 14);

    await press(page, "Control+k", "ArrowDown", "ArrowDown", "ArrowUp");
    console.log("palette after down down up:",
        await page.locator(".command-palette [aria-selected=true]").textContent());
    await tabs(page, "palette tab", 3);
    await press(page, "Escape");
    console.log("palette open after Tab, Escape:", await page.locator(".command-palette[open]").count());

    await press(page, "?");
    console.log("sheet initial focus:", await focused(page));
    await tabs(page, "sheet tab", 4);
    await page.getByRole("switch").focus();
    await press(page, "Space", "Escape", "g", "a");
    console.log("single keys off, after g a:", new URL(page.url()).pathname);
    await press(page, "?");
    console.log("single keys off, ? opens sheet:", await page.locator(".shortcuts").isVisible());
    await press(page, "Control+k");
    await page.keyboard.type("shortcuts");
    await press(page, "Enter");
    console.log("sheet through palette:", await page.locator(".shortcuts").isVisible(), await focused(page));
    await page.getByRole("switch").click();
    await press(page, "Escape");

    for (const [command, path] of [["issue", "/api-keys"], ["new scrape", "/playground"]]) {
        await press(page, "Control+k");
        await page.keyboard.type(command);
        await press(page, "Enter");
        console.log(command, "->", page.url(), await page.locator("h1").textContent(),
            (await page.locator("[aria-current=page]").allTextContents()).join(","));
    }

    await page.getByRole("button", { name: /sidebar/i }).click();
    await shot(page, "collapsed-1440-light");
    await tabs(page, "collapsed tab order", 5);
    await page.getByRole("button", { name: /sidebar/i }).click();

    const theme = page.getByRole("button", { name: /theme/i });
    console.log("theme label:", await theme.getAttribute("aria-label"));
    await theme.click();
    await page.waitForTimeout(500);
    console.log("theme after:", await theme.getAttribute("aria-label"), await focused(page));

    const phone = await browser.newPage({ viewport: { width: 390, height: 844 } });
    await ready(phone, "/jobs");
    await phone.getByRole("button", { name: "Open navigation" }).focus();
    await press(phone, "Enter");
    await tabs(phone, "phone nav tab", 11);
    await shot(phone, "navigation-focus-phone-light");
    await press(phone, "Escape");
    console.log("phone nav returns focus:", await focused(phone));
    await press(phone, "Enter");
    await phone.getByRole("link", { name: "Proxies" }).click();
    await phone.waitForTimeout(800);
    console.log("after link: path", new URL(phone.url()).pathname, "open dialogs",
        await phone.locator("dialog[open]").count());

    await browser.close();
}

run().catch(error => { console.error(error.message); process.exit(1); });
