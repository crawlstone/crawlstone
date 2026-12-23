// A running batch on the job list and on its own page: rows move where they stand, with no scroll jump, lost focus or
// replaced element, and what the circuit carries for it is counted. It issues a key and runs two batches.
//   Crawlstone__Fetching__AllowedPrivateHosts__0=127.0.0.1:<sitePort> tools/qa/serve.sh <appPort> <database>
//   (In the cloud VM start it with `env -u HTTPS_PROXY -u https_proxy`, or its proxy answers 502 for the site.)
//   NODE_PATH=$(npm root -g) CHROME_PATH=... node tools/qa/jobs-live.js [appPort] [sitePort]
// It serves the site itself on loopback, a small page every answer of which takes a moment.
const http = require("http");
const { chromium } = require("playwright");

const base = `http://127.0.0.1:${process.argv[2] || 5110}`;
const sitePort = Number(process.argv[3] || 5119);
const site = `http://127.0.0.1:${sitePort}`;
const run = Date.now().toString(36);
const pages = 40;

let failed = false;
const say = (name, ok, detail = "") => {
    failed ||= !ok;
    console.log(ok ? "ok  " : "FAIL", name, detail);
};

const server = http.createServer((request, response) => {
    if (request.url === "/robots.txt") { response.statusCode = 404; return response.end(); }
    setTimeout(() => {
        response.setHeader("Content-Type", "text/html; charset=utf-8");
        response.end(`<!doctype html><title>${request.url}</title><main><h1>${request.url}</h1>
            <p>${"Holz aus dem Pinzgau, gesägt und getrocknet. ".repeat(10)}</p></main>`);
    }, 300);
});

async function issueKey(page) {
    await page.goto(`${base}/api-keys`);
    const issue = page.getByRole("button", { name: "Issue key", exact: true });
    const field = page.locator("dialog[open] input").first();
    // A click before the circuit is up does nothing
    for (let tries = 0; tries < 20 && !await field.count(); tries++) {
        await issue.click();
        await page.waitForTimeout(500);
    }
    await field.fill(`jobs-live ${run}`);
    await page.waitForTimeout(500);
    await page.locator("dialog[open]").getByRole("button", { name: "Issue key", exact: true }).click();
    return (await page.locator(".key-secret-value").textContent({ timeout: 10000 })).trim();
}

async function startBatch(key, name) {
    const urls = Array.from({ length: pages }, (_, n) => `${site}/${run}/${name}/${n}`);
    const answer = await fetch(`${base}/api/v1/batches`, {
        method: "POST",
        headers: { authorization: `Bearer ${key}`, "content-type": "application/json" },
        body: JSON.stringify({ urls }),
    });
    const body = await answer.json();
    if (!answer.ok) throw new Error(`The batch didn't start: ${answer.status} ${JSON.stringify(body)}`);
    return body.id;
}

// Counts the frames of the circuit, both ways
function countFrames(page) {
    const frames = { received: 0, sent: 0, bytes: 0 };
    page.on("websocket", socket => {
        socket.on("framereceived", frame => { frames.received++; frames.bytes += frame.payload.length; });
        socket.on("framesent", () => frames.sent++);
    });
    return frames;
}

// Scrolls a little, focuses the control of the row, and from then on counts what is taken away or shown as a skeleton
const mark = row => row.evaluate(element => {
    let box = element.parentElement;
    while (box && !(box.scrollHeight > box.clientHeight && /auto|scroll/.test(getComputedStyle(box).overflowY))) {
        box = box.parentElement;
    }
    box ||= document.scrollingElement;
    box.scrollTop = 40;
    const control = element.querySelector("a, button");
    control.focus({ preventScroll: true });
    const body = element.closest("tbody");
    const seen = { row: element, control, box, top: box.scrollTop, removed: 0, skeletons: 0, rows: new Set() };
    body.querySelectorAll("tr.data-table-row").forEach(tr => seen.rows.add(tr));
    new MutationObserver(changes => changes.forEach(change => {
        change.removedNodes.forEach(node => { if (seen.rows.has(node)) seen.removed++; });
        change.addedNodes.forEach(node => {
            if (node.nodeName === "TR" && node.matches(".data-table-row[aria-hidden]")) seen.skeletons++;
        });
    })).observe(body, { childList: true });
    window.seen = seen;
    return { top: seen.top, rows: seen.rows.size };
});

const look = page => page.evaluate(() => ({
    sameRow: window.seen.row.isConnected,
    focused: document.activeElement === window.seen.control,
    top: window.seen.box.scrollTop,
    before: window.seen.top,
    removed: window.seen.removed,
    skeletons: window.seen.skeletons,
}));

// Watches until `done` holds of the texts, and says how many different texts it saw on the way
async function follow(page, texts, done) {
    const seen = new Set();
    const end = Date.now() + 60000;
    while (Date.now() < end) {
        const now = await texts();
        seen.add(now);
        if (done(now)) return { seen: seen.size, ended: true };
        await page.waitForTimeout(200);
    }
    return { seen: seen.size, ended: false };
}

async function watch(page, frames, name, row, texts, done) {
    const marked = await mark(row);
    const from = { ...frames };
    const started = Date.now();
    const moved = await follow(page, texts, done);
    const seconds = (Date.now() - started) / 1000;
    const after = await look(page);
    const rate = count => (count / seconds).toFixed(1);

    say(`${name}: the job ends on screen`, moved.ended);
    say(`${name}: the rows move while it runs`, moved.seen >= 4, `${moved.seen} states seen, ${marked.rows} rows`);
    say(`${name}: the same element`, after.sameRow && after.removed === 0, `${after.removed} rows removed`);
    say(`${name}: no skeleton`, after.skeletons === 0, `${after.skeletons}`);
    say(`${name}: the focus stays`, after.focused);
    say(`${name}: no scroll jump`, after.top === after.before, `${after.before} -> ${after.top}`);
    console.log("    ", `circuit: ${rate(frames.received - from.received)} messages/s to the browser,`,
        `${rate(frames.sent - from.sent)} from it, ${rate((frames.bytes - from.bytes) / 1024)} KiB/s,`,
        `over ${seconds.toFixed(1)} s`);
}

async function open(browser, errors) {
    const page = await browser.newPage({ viewport: { width: 1280, height: 640 } });
    page.on("pageerror", error => errors.push(error.message));
    page.on("console", message => { if (message.type() === "error") errors.push(message.text()); });
    return page;
}

async function main() {
    await new Promise(done => server.listen(sitePort, "127.0.0.1", done));
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH });
    const errors = [];
    try {
        const keys = await open(browser, errors);
        const key = await issueKey(keys);
        await keys.close();

        const list = await open(browser, errors);
        const listFrames = countFrames(list);
        const first = await startBatch(key, "list");
        await list.goto(`${base}/jobs`);
        const job = list.locator("tbody tr.data-table-row", { has: list.locator(`a[href$='${first}']`) });
        await job.waitFor();
        await watch(list, listFrames, "list", job, () => job.innerText(), text => text.includes("Completed"));
        await list.close();

        const detail = await open(browser, errors);
        const detailFrames = countFrames(detail);
        const second = await startBatch(key, "detail");
        await detail.goto(`${base}/jobs/${second}`);
        const rows = detail.locator(".job-pages-table tbody tr.data-table-row:not([aria-hidden])");
        // The batch's rows are written before the job answers, so the first part is there
        await rows.nth(5).waitFor();
        const states = async () => (await rows.allInnerTexts()).join("\n");
        await watch(detail, detailFrames, "detail", rows.nth(3), states,
            text => !/Waiting|Fetching|Pending|Dispatched/i.test(text));
        await detail.close();

        say("no error in the browser", errors.length === 0, errors.slice(0, 3).join(" | "));
    } finally {
        await browser.close();
        server.close();
    }
    process.exit(failed ? 1 : 0);
}

main().catch(error => { console.error(error); process.exit(1); });
