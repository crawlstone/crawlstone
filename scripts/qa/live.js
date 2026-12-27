// The request log under steady traffic: the first page arrives, an empty filter stays still, the button counts right
// and stays away after the click, and a page closed meanwhile leaves no trace in the app's log.
//   NODE_PATH=$(npm root -g) CHROME_PATH=... CRAWLSTONE_KEY=crawlstone_... node scripts/qa/live.js [appPort]
// The key is one of the app's; its calls ask for a loopback address, which Crawlstone refuses and records.
const { chromium } = require("playwright");

const base = `http://127.0.0.1:${process.argv[2] || 5120}`;
const headers = { authorization: `Bearer ${process.env.CRAWLSTONE_KEY}`, "content-type": "application/json" };
const body = JSON.stringify({ url: "http://127.0.0.1/none" });
const call = () => fetch(`${base}/api/v1/scrape`, { method: "POST", headers, body }).then(answer => answer.status);
const pause = ms => new Promise(done => setTimeout(done, ms));

let failed = false;
const say = (name, ok, detail) => {
    failed ||= !ok;
    console.log(ok ? "ok  " : "FAIL", name, detail);
};

// Ten calls a second until the returned function is called
function traffic() {
    let running = true;
    const loop = (async () => { while (running) { call().catch(() => { }); await pause(100); } })();
    return async () => { running = false; await loop; await pause(1500); };
}

const rows = "tbody tr.data-table-row:not([aria-hidden])";
const offer = page => page.locator("[role=status] button", { hasText: "Show" }).allTextContents();

async function run() {
    const status = await call();
    if (status !== 400) throw new Error(`The key's call was answered ${status}`);

    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH || "/opt/pw-browsers/chromium" });
    const page = await browser.newPage({ viewport: { width: 1440, height: 900 } });
    const errors = [];
    page.on("console", message => message.type() === "error" && errors.push(message.text()));

    let stop = traffic();
    await pause(1000);
    const start = Date.now();
    await page.goto(`${base}/request-log`);
    const loaded = await page.waitForSelector(rows, { timeout: 15000 }).then(() => true, () => false);
    say("first page under traffic", loaded, `${Date.now() - start} ms`);

    await page.goto(`${base}/request-log?host=nowhere.example`);
    await page.waitForSelector(".empty-state", { timeout: 15000 }).catch(() => { });
    await page.evaluate(() => {
        window.changes = 0;
        new MutationObserver(found => window.changes += found.length)
            .observe(document.querySelector("table"), { childList: true, subtree: true, attributes: true });
    });
    await pause(5000);
    const changes = await page.evaluate(() => window.changes);
    say("empty filter under traffic", changes === 0, `${changes} changes of the table in 5 s`);
    await stop();

    await page.goto(`${base}/request-log`);
    await page.waitForSelector(rows);
    await pause(1000);
    for (let i = 0; i < 5; i++) await call();
    await pause(4000);
    const offered = (await offer(page)).join().trim();
    say("count of five", offered === "Show 5 new requests", offered);
    await page.locator("[role=status] button").click().catch(() => { });
    await page.waitForSelector(rows);
    await pause(3000);
    const left = await offer(page);
    say("after the click", left.length === 0, left.join().trim() || "no button");

    stop = traffic();
    await page.locator("[role=status] button").waitFor({ timeout: 15000 });
    await page.locator("[role=status] button").click();
    const landed = await page.waitForFunction(selector =>
        document.querySelectorAll(selector).length > 0 && !document.querySelector("table[aria-busy]"), rows);
    say("click under traffic", !!landed, `offers "${(await offer(page)).join().trim()}" as it lands`);

    await page.goto(`${base}/request-log?host=127.0.0.1`);
    await page.waitForSelector(rows);
    await pause(600);
    await page.close();
    await stop();
    say("console", errors.length === 0, errors.join(" | ") || "no errors");
    await browser.close();
    process.exitCode = failed ? 1 : 0;
}

run().catch(error => { console.error(error); process.exit(1); });
