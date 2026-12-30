// Clicks outside each popup and dialog of the gallery, with and without the browser's own closedby, and checks that
// every control answers the pointer in both themes, against a running Crawlstone.
//   NODE_PATH=$(npm root -g) node scripts/qa/outside.js [baseUrl]
const { chromium } = require("playwright");

const base = process.argv[2] || "http://127.0.0.1:5080";
let failed = 0;

function expect(name, ok, seen) {
    if (!ok) failed++;
    console.log(`${ok ? "ok  " : "FAIL"} ${name}${ok ? "" : `: ${seen}`}`);
}

async function open(browser, theme, withoutClosedBy) {
    const page = await browser.newPage({ viewport: { width: 1440, height: 900 }, colorScheme: theme });
    if (withoutClosedBy) {
        await page.addInitScript(() => {
            delete HTMLDialogElement.prototype.closedBy;
            const set = Element.prototype.setAttribute;
            // The browser never sees the attribute it knows; the module's own check still does
            const get = Element.prototype.getAttribute;
            Element.prototype.setAttribute = function (name, value) {
                set.call(this, name === "closedby" ? "data-closedby" : name, value);
            };
            Element.prototype.getAttribute = function (name) {
                return get.call(this, name === "closedby" ? "data-closedby" : name);
            };
        });
    }
    await page.goto(`${base}/dev/ui`);
    await page.waitForLoadState("networkidle");
    await page.waitForTimeout(800);
    return page;
}

async function dismissals(page, name) {
    const outside = () => page.mouse.click(5, 450);
    const dialog = page.getByRole("dialog", { name: "Revoke this key?" });
    const press = label => page.getByRole("button", { name: label, exact: true }).click();

    for (const [label, title] of [["Open dialog", "Revoke this key?"], ["Open sheet", "Request details"]]) {
        const modal = page.getByRole("dialog", { name: title });
        for (const time of ["first", "second"]) {
            await press(label);
            await modal.waitFor();
            await page.waitForTimeout(400);
            await modal.getByRole("heading").click();
            await page.waitForTimeout(200);
            expect(`${name}: ${label}, a click inside keeps it, ${time} time`, await modal.isVisible(), "closed");
            await outside();
            await page.waitForTimeout(500);
            expect(`${name}: ${label}, a click outside closes it, ${time} time`, !await modal.isVisible(), "open");
        }
    }

    await press("Open dialog");
    await page.waitForTimeout(400);
    const box = await dialog.getByRole("heading").boundingBox();
    await page.mouse.move(box.x + 10, box.y + 10);
    await page.mouse.down();
    await page.mouse.move(5, 450, { steps: 5 });
    await page.mouse.up();
    await page.waitForTimeout(300);
    expect(`${name}: a drag from inside to outside keeps the dialog`, await dialog.isVisible(), "closed");
    await outside();
    await page.waitForTimeout(400);

    for (const [label, popup] of [["Open popover", ".popover-content"], ["Key actions", ".dropdown-menu-content"]]) {
        await press(label);
        const shown = page.locator(`${popup}:popover-open`);
        await shown.waitFor();
        await outside();
        await page.waitForTimeout(400);
        expect(`${name}: ${label}, a click outside closes it`, await shown.count() === 0, "open");
    }
}

const lookOf = element => {
    const style = getComputedStyle(element);
    return [style.backgroundColor, style.borderColor, style.color, style.textDecorationLine].join(" ");
};

async function hovers(page, theme) {
    const kinds = [".select-control", ".input", ".textarea", ".combobox-input", ".checkbox-control", ".switch-control",
        ".radio-item-control", ".tabs-trigger[aria-selected=false]", ".data-table-row",
        ".button[data-variant=default]", ".button[data-variant=secondary]", ".button[data-variant=outline]",
        ".button[data-variant=ghost]", ".button[data-variant=destructive]"];
    for (const kind of kinds) {
        const control = page.locator(`${kind}:visible:not(:disabled):not([aria-disabled=true])`).first();
        if (await control.count() === 0) {
            expect(`${theme}: ${kind} is in the gallery`, false, "missing");
            continue;
        }
        await control.scrollIntoViewIfNeeded();
        await page.mouse.move(1, 1);
        await page.waitForTimeout(300);
        const rest = await control.evaluate(lookOf);
        await control.hover();
        await page.waitForTimeout(300);
        const hovered = await control.evaluate(lookOf);
        expect(`${theme}: ${kind} answers the pointer`, rest !== hovered, rest);
    }
}

async function highlight(page, theme) {
    const country = page.getByRole("combobox", { name: "Country" });
    await country.scrollIntoViewIfNeeded();
    await country.click();
    const option = page.getByRole("listbox", { name: "Country" }).getByRole("option").nth(2);
    await option.hover();
    await page.waitForTimeout(500);
    const colors = await option.evaluate(element => {
        // What is on screen: the veil of the option over its popup
        const canvas = document.createElement("canvas").getContext("2d", { willReadFrequently: true });
        const paint = color => { canvas.fillStyle = color; canvas.fillRect(0, 0, 1, 1); };
        const read = () => [...canvas.getImageData(0, 0, 1, 1).data].slice(0, 3);
        paint(getComputedStyle(element.closest("[popover]")).backgroundColor);
        const under = read();
        paint(getComputedStyle(element).backgroundColor);
        return [under, read()];
    });
    const apart = Math.max(...colors[0].map((value, index) => Math.abs(value - colors[1][index])));
    expect(`${theme}: the option under the pointer stands out from its list`, apart >= 12, JSON.stringify(colors));
    await page.keyboard.press("Escape");
}

async function run() {
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH || "/opt/pw-browsers/chromium" });

    for (const withoutClosedBy of [false, true]) {
        const page = await open(browser, "dark", withoutClosedBy);
        await dismissals(page, withoutClosedBy ? "without closedby" : "native");
        await page.close();
    }

    for (const theme of ["light", "dark"]) {
        const page = await open(browser, theme, false);
        await hovers(page, theme);
        await highlight(page, theme);
        await page.close();
    }

    await browser.close();
    process.exit(failed ? 1 : 0);
}

run().catch(error => { console.error(error.message); process.exit(1); });
