// A click anywhere on a row does what its control does, on the job list, a job's pages, the request log and the
// proxies, and nothing for a second click, a modifier key, another button or a selection of text. Against a running
// app with the demo data; about half a minute.
//   NODE_PATH=$(npm root -g) CHROME_PATH=... node tools/qa/row-click.js [appPort]
const { chromium } = require("playwright");

const base = `http://127.0.0.1:${process.argv[2] || 5120}`;
const job = "/jobs/0000003a-0521-4001-8000-000000000001";
const pause = ms => new Promise(done => setTimeout(done, ms));
setTimeout(() => { console.log("FAIL took more than 90 seconds"); process.exit(1); }, 90000).unref();

let failed = false;
const say = (name, ok, detail = "") => {
    failed ||= !ok;
    console.log(ok ? "ok  " : "FAIL", name, detail);
};

const rows = "tbody > tr.data-table-row:has([data-row-action])";

async function open(page, path) {
    await page.goto(base + path);
    await page.locator(rows).first().waitFor({ timeout: 15000 });
    await pause(500);
    return page.locator(rows).first();
}

// A point of the row where nothing but the cell's own content is: its right end, and the last column's left otherwise
async function freeSpot(row) {
    return row.evaluate(element => {
        const rect = element.getBoundingClientRect();
        const y = rect.y + rect.height / 2;
        for (let x = rect.right - 4; x > rect.x; x -= 8) {
            const hit = document.elementFromPoint(x, y);
            const control = hit.closest("a, button, [tabindex]");
            if (element.contains(hit) && !element.contains(control)) return { x, y };
        }
        return null;
    });
}

async function clickWith(page, key, spot) {
    await page.keyboard.down(key);
    await page.mouse.click(spot.x, spot.y);
    await page.keyboard.up(key);
}

const sheets = page => page.locator("dialog[open]").count();

async function check(page, path, name) {
    const row = await open(page, path);
    const cursor = await row.evaluate(element => getComputedStyle(element).cursor);
    say(`${name}: the row looks clickable`, cursor === "pointer", cursor);

    const spot = await freeSpot(row);
    const before = page.url();
    const opened = async () => await sheets(page) > 0 || page.url() !== before;
    const quiet = async (what, act) => {
        await act();
        await pause(700);
        say(`${name}: ${what} does nothing`, !await opened());
        await page.evaluate(() => getSelection().removeAllRanges());
    };

    await quiet("a click with Control", () => clickWith(page, "Control", spot));
    await quiet("a click with Shift", () => clickWith(page, "Shift", spot));
    await quiet("the right button", () => page.mouse.click(spot.x, spot.y, { button: "right" }));
    await page.keyboard.press("Escape");
    await quiet("a drag that selects text", async () => {
        const cell = await row.locator("td").nth(1).boundingBox();
        await page.mouse.move(cell.x + 6, cell.y + cell.height / 2);
        await page.mouse.down();
        await page.mouse.move(cell.x + cell.width - 6, cell.y + cell.height / 2, { steps: 5 });
        await page.mouse.up();
    });
    await quiet("the second click of a double click", () => row.evaluate((element, at) =>
        document.elementFromPoint(at.x, at.y).dispatchEvent(
            new MouseEvent("click", { bubbles: true, detail: 2, clientX: at.x, clientY: at.y })), spot));

    await page.mouse.click(spot.x, spot.y);
    await pause(1200);
    const isOpen = await opened();
    say(`${name}: a click on free space opens`, isOpen, `${await sheets(page)} dialogs, ${page.url()}`);
    if (page.url() !== before || !isOpen) return;

    await page.keyboard.press("Escape");
    await pause(1000);
    const back = await page.evaluate(() => document.activeElement.hasAttribute("data-row-action"));
    say(`${name}: closing gives the focus back to the row's control`, back && await sheets(page) === 0);
}

// A row's own menu keeps its click
async function menu(page) {
    const row = await open(page, "/proxies");
    await row.locator("button:not([data-row-action])").last().click();
    await pause(700);
    const state = await page.evaluate(() => ({
        dialogs: document.querySelectorAll("dialog[open]").length,
        menus: document.querySelectorAll("[popover]:popover-open").length
    }));
    say("proxies: a row's menu opens alone", state.menus > 0 && state.dialogs === 0, JSON.stringify(state));
}

(async () => {
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH || "/opt/pw-browsers/chromium" });
    try {
        const page = await browser.newPage({ viewport: { width: 1440, height: 900 } });
        await check(page, "/jobs", "job list");
        await check(page, job, "a job's pages");
        await check(page, "/request-log", "request log");
        await check(page, "/proxies", "proxies");
        await menu(page);
    } finally {
        await browser.close();
    }
    process.exit(failed ? 1 : 0);
})();
