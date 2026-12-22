// Whether a stop is quick with tabs open, and the tabs come back by themselves. Starts and stops Flint itself:
//
//   dotnet publish src/Flint -c Release -o <folder>
//   NODE_PATH=$(npm root -g) ConnectionStrings__Flint=... node tools/qa/restart.js <folder>/Flint.dll [port]
//
// Fails when a stop with an open tab and no work takes longer than 5 s, when the tab isn't back 30 s after the next
// start, or when a tab with an open dialog reloads.
const { spawn } = require("node:child_process");
const path = require("node:path");
const { chromium } = require("playwright");

const [dll, port = "5080"] = process.argv.slice(2);
const root = `http://127.0.0.1:${port}`;
const sleep = ms => new Promise(resolve => setTimeout(resolve, ms));

function check(isRight, text) {
    console.log(`${isRight ? "ok  " : "FAIL"} ${text}`);
    if (!isRight) process.exitCode = 1;
}

async function start() {
    const env = { ASPNETCORE_ENVIRONMENT: "Development", ...process.env };
    const flint = spawn("dotnet", [path.resolve(dll), "--urls", root], { env, cwd: path.dirname(dll), stdio: "ignore" });

    for (let tries = 0; tries < 60; tries++) {
        const answer = await fetch(`${root}/health/ready`).catch(() => null);
        if (answer?.ok) return flint;
        await sleep(500);
    }

    flint.kill("SIGKILL");
    throw new Error("Flint did not start");
}

async function stop(flint) {
    const begun = Date.now();
    const ended = new Promise(resolve => flint.once("exit", resolve));
    flint.kill("SIGTERM");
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

(async () => {
    const browser = await chromium.launch();
    let flint = await start();

    try {
        const tab = await open(browser, "/jobs");
        const dialog = await open(browser, "/api-keys");
        await dialog.getByRole("button", { name: /create|new|issue/i }).first().click();
        await dialog.waitForSelector("dialog[open]");

        const seconds = await stop(flint);
        check(seconds < 5, `stopped after ${seconds.toFixed(1)} s with two tabs open`);
        await tab.getByText("Connection lost. Reconnecting.").waitFor({ timeout: 5_000 });
        check(true, "the tab says that Flint is away");

        await sleep(5_000);
        flint = await start();
        await sleep(30_000);
        check(tab.loads === 2 && await tab.locator("h1").count() === 1, "the tab is back by itself");
        check(dialog.loads === 1 && await dialog.locator("dialog[open]").count() === 1, "the dialog is still open");
    } finally {
        if (flint.exitCode === null) await stop(flint);
        await browser.close();
    }
})();
