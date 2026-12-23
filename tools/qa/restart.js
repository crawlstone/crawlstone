// Whether a stop is quick with tabs open, and the tabs come back by themselves. Starts and stops Crawlstone itself:
//
//   dotnet publish src/Crawlstone -c Release -o <folder>
//   NODE_PATH=$(npm root -g) ConnectionStrings__Crawlstone=... node tools/qa/restart.js <folder>/Crawlstone.dll [port]
//
// Stops it twice, once with nothing to do and once in the middle of a scrape, when the port stays open and the tabs try
// to connect again. Leaves an API key in the database. Fails when a stop takes longer than its work, when a tab isn't
// back 30 s after the next start, or when a tab that shows a new key reloads.
const { spawn } = require("node:child_process");
const http = require("node:http");
const path = require("node:path");
const { chromium } = require("playwright");

const [dll, port = "5080"] = process.argv.slice(2);
const root = `http://127.0.0.1:${port}`;
// How long the slow page takes
const work = 8_000;

const sleep = ms => new Promise(resolve => setTimeout(resolve, ms));

function check(isRight, text) {
    console.log(`${isRight ? "ok  " : "FAIL"} ${text}`);
    if (!isRight) process.exitCode = 1;
}

async function start() {
    const env = {
        ASPNETCORE_ENVIRONMENT: "Development",
        ...process.env,
        Crawlstone__Fetching__AllowedPrivateHosts__0: "127.0.0.1",
        HTTPS_PROXY: "",
        https_proxy: ""
    };
    const crawlstone = spawn("dotnet", [path.resolve(dll), "--urls", root], {
        env, cwd: path.dirname(dll), stdio: "ignore"
    });

    for (let tries = 0; tries < 60; tries++) {
        const answer = await fetch(`${root}/health/ready`).catch(() => null);
        if (answer?.ok) return crawlstone;
        await sleep(500);
    }

    crawlstone.kill("SIGKILL");
    throw new Error("Crawlstone did not start");
}

async function stop(crawlstone) {
    const begun = Date.now();
    const ended = new Promise(resolve => crawlstone.once("exit", resolve));
    crawlstone.kill("SIGTERM");
    await ended;

    return (Date.now() - begun) / 1000;
}

async function open(browser, address) {
    const page = await browser.newPage();
    page.loads = 0;
    page.on("load", () => page.loads++);
    await page.goto(root + address);
    await page.waitForSelector("h1");
    await sleep(1_000);

    return page;
}

// A page that takes its time, and a promise of the moment somebody asks for it
function serveSlowPage() {
    let tell;
    const asked = new Promise(resolve => tell = resolve);
    const text = "<p>A page that takes its time and has enough words to count as one.</p>".repeat(20);

    const site = http.createServer((request, response) => {
        if (request.url !== "/") return response.writeHead(404).end();

        tell();
        setTimeout(() => response.writeHead(200, { "content-type": "text/html" }).end(`<main>${text}</main>`), work);
    });

    return new Promise(resolve => site.listen(0, "127.0.0.1", () => resolve({ site, asked })));
}

async function issueKey(page) {
    await page.getByRole("button", { name: "Issue key", exact: true }).first().click();
    await page.locator("dialog[open] input").first().fill(`Restart ${Date.now()}`);
    await page.locator("dialog[open]").getByRole("button", { name: "Issue key", exact: true }).click();

    return await page.locator(".key-secret-value").textContent({ timeout: 8_000 });
}

(async () => {
    const browser = await chromium.launch();
    const { site, asked } = await serveSlowPage();
    let crawlstone = await start();

    try {
        const tab = await open(browser, "/jobs");
        const holder = await open(browser, "/api-keys");
        const key = await issueKey(holder);

        const idle = await stop(crawlstone);
        check(idle < 5, `stopped after ${idle.toFixed(1)} s with two tabs open`);
        await tab.getByText("Connection lost. Reconnecting.").waitFor({ timeout: 5_000 });
        check(true, "the tab says that Crawlstone is away");

        await sleep(5_000);
        crawlstone = await start();
        await sleep(30_000);
        check(tab.loads === 2 && await tab.locator("h1").count() === 1, "the tab is back by itself");
        check(holder.loads === 1 && await holder.locator(".key-secret-value").count() === 1, "the new key is still there");

        const scrape = fetch(`${root}/api/v1/scrape`, {
            method: "POST",
            headers: { authorization: `Bearer ${key}`, "content-type": "application/json" },
            body: JSON.stringify({ url: `http://127.0.0.1:${site.address().port}/` })
        });

        const early = await Promise.race([asked, scrape]);
        if (early) throw new Error(`The scrape was answered ${early.status}: ${await early.text()}`);

        const stopping = stop(crawlstone);
        await sleep(1_000);
        const late = await open(browser, "/jobs");
        check((await late.locator("h1").textContent()).includes("restarting"), "a page asked for meanwhile says so");

        const busy = await stopping;
        const { status } = await scrape;
        check(status === 200, "the scrape under way was answered");
        check(busy < work / 1_000 + 3, `stopped after ${busy.toFixed(1)} s, the scrape took ${work / 1_000} s`);

        crawlstone = await start();
        await sleep(30_000);
        check(tab.loads === 3, "the tab is back again");
        check(await late.locator("h1").textContent() === "Jobs", "the late page has opened");
    } finally {
        if (crawlstone.exitCode === null) await stop(crawlstone);
        site.close();
        await browser.close();
    }
})();
