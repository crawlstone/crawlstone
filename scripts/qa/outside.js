// Clicks outside each popup and dialog, and checks that every control answers the pointer in both themes, against a
// running Crawlstone.
//   NODE_PATH=$(npm root -g) node scripts/qa/outside.js [baseUrl]
const { chromium } = require("playwright");

const base = process.argv[2] || "http://127.0.0.1:5080";
let failed = 0;

function expect(name, ok, seen) {
    if (!ok) failed++;
    console.log(`${ok ? "ok  " : "FAIL"} ${name}${ok ? "" : `: ${seen}`}`);
}

async function open(browser, theme) {
    const page = await browser.newPage({ viewport: { width: 1440, height: 900 }, colorScheme: theme });
    await page.goto(`${base}/dev/ui`);
    await page.waitForLoadState("networkidle");
    await page.waitForTimeout(800);
    return page;
}

async function dismissals(page) {
    const outside = () => page.mouse.click(5, 450);
    const dialog = page.getByRole("dialog", { name: "Revoke this key?" });
    const press = label => page.getByRole("button", { name: label, exact: true }).click();

    for (const [label, title] of [["Open dialog", "Revoke this key?"], ["Open sheet", "Request details"]]) {
        const modal = page.getByRole("dialog", { name: title });
        for (const time of ["first", "second"]) {
            await press(label);
            await modal.waitFor();
            await page.waitForTimeout(600);
            await modal.getByRole("heading").click();
            await page.waitForTimeout(200);
            expect(`${label}, a click inside keeps it, ${time} time`, await modal.isVisible(), "closed");
            await outside();
            await page.waitForTimeout(500);
            expect(`${label}, a click outside closes it, ${time} time`, !await modal.isVisible(), "open");
        }
    }

    await page.getByRole("button", { name: "Open dialog", exact: true }).dblclick({ delay: 60 });
    await page.waitForTimeout(700);
    expect("a double click on its opener leaves the dialog open", await dialog.isVisible(), "closed");
    await dialog.getByRole("combobox").click();
    await page.getByRole("option", { name: "Leaked" }).waitFor();
    await outside();
    await page.waitForTimeout(400);
    expect("a click outside an open list closes the list alone", await dialog.isVisible()
        && !await page.getByRole("option", { name: "Leaked" }).isVisible(), "not so");
    await dialog.evaluate(element => element.dataset.dismissible = "false");
    await outside();
    await page.waitForTimeout(400);
    expect("a click outside keeps a dialog whose action runs", await dialog.isVisible(), "closed");
    await dialog.evaluate(element => delete element.dataset.dismissible);
    const box = await dialog.getByRole("heading").boundingBox();
    await page.mouse.move(box.x + 10, box.y + 10);
    await page.mouse.down();
    await page.mouse.move(5, 450, { steps: 5 });
    await page.mouse.up();
    await page.waitForTimeout(300);
    expect(`a drag from inside to outside keeps the dialog`, await dialog.isVisible(), "closed");
    await outside();
    await page.waitForTimeout(400);

    for (const [label, popup] of [["Open popover", ".popover-content"], ["Key actions", ".dropdown-menu-content"]]) {
        await press(label);
        const shown = page.locator(`${popup}:popover-open`);
        await shown.waitFor();
        await outside();
        await page.waitForTimeout(400);
        expect(`${label}, a click outside closes it`, await shown.count() === 0, "open");
    }
}

// What was typed stays through a click outside, and an emptied sheet that opens again closes as before
async function typed(page) {
    await page.goto(`${base}/proxies`);
    await page.waitForTimeout(1500);
    const add = page.getByRole("button", { name: "Add proxy" }).first();
    const sheet = page.getByRole("dialog", { name: "Add proxy" });
    await add.click();
    await page.waitForTimeout(700);
    await sheet.getByRole("textbox").first().fill("mine");
    await page.mouse.click(300, 450);
    await page.waitForTimeout(400);
    expect("a click outside keeps what was typed", await sheet.isVisible(), "closed");
    await page.keyboard.press("Escape");
    await page.waitForTimeout(400);
    expect("Escape still closes it", !await sheet.isVisible(), "open");
    await add.click();
    await page.waitForTimeout(700);
    await page.mouse.click(300, 450);
    await page.waitForTimeout(400);
    expect("opened again with nothing typed, a click outside closes it", !await sheet.isVisible(), "open");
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

    const clicked = await open(browser, "dark");
    await dismissals(clicked);
    await typed(clicked);
    await clicked.close();

    for (const theme of ["light", "dark"]) {
        const page = await open(browser, theme);
        await hovers(page, theme);
        await highlight(page, theme);
        await page.close();
    }

    await browser.close();
    process.exit(failed ? 1 : 0);
}

run().catch(error => { console.error(error.message); process.exit(1); });
