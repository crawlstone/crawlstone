// Focus stays on the page when what had it is taken out: on the job list, a job and the request log, against a
// running app with the demo data. Cancels one of the demo's running jobs. About a minute.
//   NODE_PATH=$(npm root -g) CHROME_PATH=... node scripts/qa/focus.js [appPort]
const { chromium } = require("playwright");

const base = `http://127.0.0.1:${process.argv[2] || 5120}`;
const id = n => `${n.toString(16).padStart(8, "0")}-0521-4001-8000-000000000001`;
const none = "key=00000000-0000-0000-0000-000000000001";
const wait = ms => new Promise(done => setTimeout(done, ms));

let failed = false;
const say = (name, ok, detail) => {
    failed ||= !ok;
    console.log(ok ? "ok  " : "FAIL", name, detail);
};

async function open(page, path) {
    await page.goto(base + path);
    await page.waitForSelector("h1");
    await page.waitForFunction(() => !document.querySelector(".job-loading, table[aria-busy]"), null,
        { timeout: 10000 }).catch(() => say(path, false, "still loading"));
    await wait(1000);
}

const focused = page => page.evaluate(() => {
    const e = document.activeElement;
    return e === document.body ? "body" : e.matches(".data-table") ? "table" : e.id === "main" ? "main"
        : `${e.tagName.toLowerCase()} "${(e.innerText || "").trim().slice(0, 30)}"`;
});

const scrollTo = (page, top) => page.locator("main .data-table").first().evaluate((e, to) => e.scrollTop = to, top);

// A row is virtualized away under its focus. Blazor may hand the row's element to another row, which keeps focus on it
async function row(page, name, path, control) {
    await open(page, path);
    const first = page.locator(`main .data-table tbody tr.data-table-row :is(${control})`).first();
    await first.focus();
    await scrollTo(page, 1e7);
    await wait(1500);
    const at = await focused(page);
    let ok = at !== "body";
    let detail = `focus on ${at}`;
    if (at === "table") {
        await page.keyboard.press("Home");
        await wait(1000);
        const top = await page.locator("main .data-table").first().evaluate(e => Math.round(e.scrollTop));
        ok = top === 0;
        detail += `, Home to ${top}`;
    }
    say(`${name}: focused row scrolled away`, ok, detail);
}

async function button(page, name, path, label) {
    await open(page, path);
    const it = page.locator("main").getByRole("button", { name: label }).last();
    await it.focus();
    await page.keyboard.press("Enter");
    await wait(1500);
    const at = await focused(page);
    say(`${name}: "${label}"`, at !== "body" && new URL(page.url()).search === "", `focus on ${at}`);
}

async function leftOnPurpose(page) {
    await open(page, "/jobs");
    await page.locator("main tbody tr.data-table-row a, main tbody tr.data-table-row button").first().focus();
    await page.locator(".shell-topbar").click({ position: { x: 5, y: 5 } });
    await scrollTo(page, 1e7);
    await wait(1500);
    const at = await focused(page);
    say("list: focus left on purpose stays away", at === "body", `focus on ${at}`);
}

async function cancel(page) {
    for (const n of [60, 61]) {
        await open(page, `/jobs/${id(n)}`);
        const trigger = page.getByRole("button", { name: "Cancel job" });
        if (!await trigger.count()) continue;

        await trigger.focus();
        await page.keyboard.press("Enter");
        await page.locator("dialog[open]").getByRole("button", { name: "Cancel job" }).click();
        await wait(2000);
        const at = await focused(page);
        return say("job: after the cancel", at === 'button "Run again"', `focus on ${at}`);
    }
    console.log("skip job: after the cancel, no demo job is running any more");
}

(async () => {
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH || "/opt/pw-browsers/chromium" });
    const page = await browser.newPage({ viewport: { width: 1440, height: 900 } });
    await row(page, "list", "/jobs", "a, button");
    await row(page, "job", `/jobs/${id(58)}`, "button");
    await row(page, "request log", "/request-log", "a, button");
    await button(page, "list", `/jobs?status=Failed&kind=Crawl&${none}`, "Clear filters");
    await button(page, "request log", `/request-log?${none}`, "Clear filters");
    await button(page, "job", `/jobs/${id(58)}?state=dispatched`, "Show all pages");
    await leftOnPurpose(page);
    await cancel(page);
    await browser.close();
    process.exitCode = failed ? 1 : 0;
})();
