// A keyboard pass over the shell and the gallery, and the reconnect banner, against a running Crawlstone.
//   NODE_PATH=$(npm root -g) node scripts/qa/keys.js [baseUrl] [outDir] [serverPid]
// With the server's process id it stops the server at the end and shoots the lost-connection banner.
const { chromium } = require("playwright");

const base = process.argv[2] || "http://127.0.0.1:5080";
const out = process.argv[3] || ".context/qa";
const pid = Number(process.argv[4] || 0);
let failed = 0;

const active = page => page.evaluate(() => {
    const e = document.activeElement;
    return `${e.tagName} ${e.getAttribute("role") || ""} ${e.getAttribute("aria-label") || e.textContent.trim().slice(0, 40)}`;
});

function expect(name, ok, seen) {
    if (!ok) failed++;
    console.log(`${ok ? "ok  " : "FAIL"} ${name}${ok ? "" : `: ${seen}`}`);
}

async function open(page, path) {
    await page.goto(base + path);
    await page.waitForLoadState("networkidle");
    await page.waitForSelector("h1");
    await page.waitForTimeout(600);
}

async function press(page, ...keys) {
    for (const key of keys) {
        await page.keyboard.press(key);
        await page.waitForTimeout(600);
    }
}

async function run() {
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH || "/opt/pw-browsers/chromium" });
    const page = await browser.newPage({ viewport: { width: 1440, height: 900 } });
    const path = () => new URL(page.url()).pathname;

    await open(page, "/");
    await press(page, "g", "j");
    expect("g then j opens Jobs", path() === "/jobs", path());

    await page.getByRole("button", { name: "Account" }).focus();
    await press(page, "Control+k");
    expect("Ctrl+K opens the palette with focus in its field",
        (await active(page)).includes("combobox"), await active(page));
    await press(page, "Escape");
    expect("Escape returns focus to the opener", (await active(page)).includes("Account"), await active(page));

    await press(page, "Control+k");
    await page.keyboard.type("api k");
    await page.waitForTimeout(600);
    await press(page, "Enter");
    await page.waitForURL("**/api-keys", { timeout: 5000 }).catch(() => {});
    expect("Enter runs the found command", path() === "/api-keys", path());

    await press(page, "?");
    expect("? opens the shortcut sheet", await page.locator(".shortcuts").isVisible(), "no sheet");
    expect("the sheet opens on its close button", (await active(page)).includes("Close"), await active(page));
    await press(page, "Escape");

    await page.getByRole("button", { name: "Account" }).focus();
    await press(page, "Enter");
    expect("the account menu takes focus", (await active(page)).includes("Sign out"), await active(page));
    await press(page, "Escape");
    expect("and returns it", (await active(page)).includes("Account"), await active(page));

    await open(page, "/dev/ui");
    await page.getByLabel("Key name").focus();
    await page.keyboard.type("g?j");
    await page.waitForTimeout(400);
    expect("keys typed in a field stay there",
        path() === "/dev/ui" && !(await page.locator(".shortcuts").isVisible()), path());

    await page.getByRole("button", { name: "Key actions" }).focus();
    await press(page, "Enter");
    expect("a menu opens on its first item", (await active(page)).includes("menuitem Rename"), await active(page));
    await press(page, "ArrowDown");
    expect("arrows move in a menu", (await active(page)).includes("Rotate key"), await active(page));
    await press(page, "Escape");
    expect("a menu returns focus", (await active(page)).includes("Key actions"), await active(page));

    await page.getByRole("tab", { name: "Markdown" }).focus();
    await press(page, "ArrowRight");
    expect("arrows move between tabs", (await active(page)).includes("tab HTML"), await active(page));

    await page.getByRole("radio", { name: "Automatically" }).focus();
    await press(page, "ArrowDown");
    expect("arrows move between radios",
        await page.getByRole("radio", { name: "Directly only" }).isChecked(), await active(page));

    const select = page.getByRole("combobox", { name: "Country" });
    const chosen = async () => (await select.textContent()).trim();
    const pointedAt = () => select.evaluate(e =>
        document.getElementById(e.getAttribute("aria-activedescendant") || "")?.textContent.trim() || "");
    const expanded = () => select.getAttribute("aria-expanded");
    await select.focus();
    await press(page, "Enter");
    expect("a select opens on its first item", await pointedAt() === "Austria", await pointedAt());
    await press(page, "End");
    expect("End goes to the last item", await pointedAt() === "United States", await pointedAt());
    await press(page, "Home", "ArrowDown", "Enter");
    expect("a select picks by keyboard", await chosen() === "Germany" && await expanded() === "false",
        await chosen());
    await press(page, " ", "ArrowDown", "Escape");
    expect("Escape keeps the value", await chosen() === "Germany" && await expanded() === "false", await chosen());
    await page.keyboard.type("sw", { delay: 50 });
    await page.waitForTimeout(600);
    expect("typed letters find an item", await pointedAt() === "Switzerland", await pointedAt());
    await press(page, "Tab");
    expect("Tab picks and moves on", await chosen() === "Switzerland" && !(await active(page)).includes("Switz"),
        await chosen());
    await select.focus();
    await page.keyboard.press("g");
    await page.keyboard.press("j");
    await page.waitForTimeout(600);
    expect("letters on a select jump nowhere", path() === "/dev/ui", path());
    await press(page, "Escape");

    await page.getByRole("combobox", { name: "Host" }).focus();
    await page.keyboard.type("docs");
    await press(page, "ArrowDown", "Enter");
    const host = await page.getByRole("combobox", { name: "Host" }).inputValue();
    expect("a combobox picks by keyboard", host === "docs.example.net", host);

    await page.getByRole("button", { name: "Open dialog" }).focus();
    await press(page, "Enter", "Tab", "Tab", "Tab", "Tab", "Tab");
    expect("focus stays in a dialog",
        await page.evaluate(() => !!document.activeElement.closest("dialog") || document.activeElement === document.body),
        await active(page));
    await press(page, "Escape");
    expect("a dialog returns focus", (await active(page)).includes("Open dialog"), await active(page));

    await press(page, "Enter");
    const reason = page.getByRole("combobox", { name: "Reason" });
    await reason.focus();
    await press(page, "Enter", "ArrowDown");
    expect("a select opens inside a dialog",
        await page.locator(".dialog[open] .select-content:popover-open").count() === 1, await active(page));
    await press(page, "Escape");
    expect("Escape closes the list and not the dialog",
        await reason.getAttribute("aria-expanded") === "false" && await page.locator(".dialog[open]").count() === 1,
        await active(page));
    await press(page, "Enter", "ArrowDown", "Enter");
    expect("a select picks inside a dialog", (await reason.textContent()).trim() === "No longer used",
        await reason.textContent());
    await press(page, "Escape");
    expect("the next Escape closes the dialog", await page.locator(".dialog[open]").count() === 0, await active(page));

    await page.getByRole("button", { name: "Open sheet" }).focus();
    await press(page, "Enter", "Escape");
    expect("a sheet returns focus", (await active(page)).includes("Open sheet"), await active(page));

    if (pid) {
        await open(page, "/jobs");
        process.kill(pid);
        await page.waitForSelector(".reconnect.components-reconnect-show, .reconnect.components-reconnect-retrying",
            { state: "visible", timeout: 30000 });
        await page.screenshot({ path: `${out}/reconnect-1440-light.png` });
        expect("a lost connection is said", true);
    }
    await browser.close();
    process.exit(failed ? 1 : 0);
}

run().catch(error => { console.error(error.message); process.exit(1); });
