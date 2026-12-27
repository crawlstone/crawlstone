// A click anywhere on a row that lights up opens it, on the job list, a job's pages, the request log and the proxies, and the first
// filter of the request log leaves its table where it was. Against a running app with the demo data, under a minute.
//   NODE_PATH=$(npm root -g) CHROME_PATH=... node scripts/qa/rows.js [appPort]
const { chromium } = require("playwright");

const base = `http://127.0.0.1:${process.argv[2] || 5120}`;
const manyPages = "/jobs/0000003a-0521-4001-8000-000000000001";
let failed = false;
const say = (name, ok, detail = "") => {
    failed ||= !ok;
    console.log(ok ? "ok  " : "FAIL", name, detail);
};

const row = page => page.locator("main tbody tr.data-table-row:not([aria-hidden])").first();
const sheet = page => page.locator("dialog[open]").count();

const cursor = page => row(page).evaluate(e => getComputedStyle(e).cursor);

async function open(page, path) {
    await page.goto(base + path);
    await row(page).waitFor({ timeout: 15000 });
    await page.waitForTimeout(800);
}

// Near the row's right end, where no control is
async function clickRow(page, options = {}) {
    const box = await row(page).boundingBox();
    await page.mouse.click(box.x + box.width - 6, box.y + box.height / 2, options);
    await page.waitForTimeout(700);
}

async function sheetRow(page, name, path) {
    await open(page, path);
    say(`${name}: the pointer promises the click`, await cursor(page) === "pointer");
    await clickRow(page);
    say(`${name}: a click on the row opens its sheet`, await sheet(page) === 1);
    await page.keyboard.press("Escape");
    await page.waitForTimeout(500);
    const back = await page.evaluate(() => document.activeElement.matches("[data-row-action]"));
    say(`${name}: closed, the focus is on the row`, back && await sheet(page) === 0);
    await clickRow(page, { clickCount: 2 });
    say(`${name}: a double click opens it once`, await sheet(page) === 1);
    await page.keyboard.press("Escape");
    await page.waitForTimeout(500);
    const again = await page.evaluate(() => document.activeElement.matches("[data-row-action]"));
    say(`${name}: closed after it, the focus is on the row`, again);
}

async function proxies(page) {
    await open(page, "/proxies");
    const editor = () => page.evaluate(() => document.querySelector("dialog[open]")?.innerText.split("\n")[0] ?? "");
    await row(page).locator("button[aria-haspopup=menu]").click();
    await page.getByRole("menuitem", { name: "Remove" }).click();
    await page.waitForTimeout(700);
    say("proxies: a choice from the row's menu opens its dialog alone",
        await sheet(page) === 1 && /Remove/.test(await editor()), `"${await editor()}"`);
    await page.keyboard.press("Escape");
    await page.waitForTimeout(500);
    const box = await row(page).locator("td").nth(1).boundingBox();
    await page.mouse.click(box.x + box.width - 4, box.y + box.height / 2);
    await page.waitForTimeout(700);
    say("proxies: a click on the row opens its editor", await sheet(page) === 1, `"${await editor()}"`);
}

async function marksText(page) {
    await open(page, "/request-log");
    const box = await row(page).boundingBox();
    const y = box.y + box.height / 2;
    await page.mouse.move(box.x + 8, y);
    await page.mouse.down();
    await page.mouse.move(box.x + 70, y, { steps: 5 });
    await page.mouse.up();
    await page.waitForTimeout(700);
    const marked = await page.evaluate(() => getSelection().toString().trim());
    say("request log: marking text opens nothing", marked !== "" && await sheet(page) === 0, `"${marked}"`);
}

async function list(page) {
    await open(page, "/jobs");
    await clickRow(page);
    say("jobs: a click on the row opens the job", /\/jobs\/[0-9a-f-]{36}$/.test(page.url()));

    await open(page, "/jobs");
    const [tab] = await Promise.all([
        page.context().waitForEvent("page", { timeout: 4000 }).catch(() => null),
        page.keyboard.down("Control").then(() => clickRow(page)),
    ]);
    await page.keyboard.up("Control");
    say("jobs: with Ctrl it opens a tab of its own", !!tab && page.url().endsWith("/jobs"));
    await tab?.close();
}

async function filter(page, width) {
    await page.setViewportSize({ width, height: 900 });
    await open(page, "/request-log");
    const top = () => page.locator("main .data-table").first().evaluate(e => Math.round(e.getBoundingClientRect().top));
    const before = await top();
    await page.locator("input[aria-label=Host]").fill("example");
    await page.getByRole("button", { name: "Clear filters" }).first().waitFor();
    await page.waitForTimeout(500);
    const after = await top();
    say(`request log at ${width}: the first filter moves nothing`, before === after, `${before} -> ${after}`);
}

(async () => {
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH });
    const page = await (await browser.newContext({ viewport: { width: 1440, height: 900 } })).newPage();
    await sheetRow(page, "a job's pages", manyPages);
    await sheetRow(page, "request log", "/request-log");
    await proxies(page);
    await marksText(page);
    await list(page);
    for (const width of [1440, 1366, 1280, 1024]) await filter(page, width);
    await browser.close();
    process.exit(failed ? 1 : 0);
})().catch(error => { console.error(error); process.exit(1); });
