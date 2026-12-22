// The second look at the playground: what changed since its first review, at both widths and themes with axe.
//   NODE_PATH=$(npm root -g) AXE_PATH=axe.min.js node tools/qa/s24-again.js <baseUrl> <siteUrl> <noHitsBaseUrl> <out>
// The third address is an app whose SearXng BaseUrl is http://127.0.0.1:5299, which this script serves without hits.
const { chromium } = require("playwright");
const http = require("http");
const { mkdirSync } = require("fs");
const [base, site, noHits, out] = process.argv.slice(2);
mkdirSync(out, { recursive: true });

const at = query => `${base}/playground${query}`;
const json = value => encodeURIComponent(JSON.stringify(value));
const scrape = (path, more = "") => at(`?url=${encodeURIComponent(site + path)}&fresh=true${more}`);
const say = (name, ok, detail = "") => console.log(ok ? "ok  " : "FAIL", name, detail);
const failing = json([{ type: "press", key: "Tab" }, { type: "click", selector: "#consent" }]);
const files = json([{ type: "screenshot" }, { type: "pdf" }]);

async function open(page, url) {
    await page.goto(url);
    await page.waitForSelector(".bar");
    await page.waitForTimeout(400);
}

async function run(page, verb = "Scrape", selector = ".scraped, .found, .problem") {
    await page.getByRole("button", { name: verb, exact: true }).click();
    if (selector) await page.waitForSelector(selector, { timeout: 90000 });
    await page.waitForTimeout(900);
}

async function hidden(page) {
    await open(page, scrape("/links"));
    const more = page.getByRole("button", { name: /More options/ });
    await more.click();
    await page.getByLabel("Headers", { exact: true }).fill("nonsense");
    await page.getByLabel("Address", { exact: true }).focus();
    await more.click();
    await run(page, "Scrape", null);
}

const states = {
    "hidden-invalid": hidden,
    "action-failed": async page => { await open(page, scrape("/links", `&timeout=8000&actions=${failing}`)); await run(page); },
    "actions-result": async page => {
        await open(page, scrape("/links", `&actions=${files}`));
        await run(page);
        await page.getByRole("tab", { name: "Actions" }).click();
        await page.waitForTimeout(700);
    },
    "search-nothing": async page => { await open(page, `${noHits}/playground?tab=search&q=dachstein`); await run(page, "Search"); },
};

async function shoot(browser, name) {
    for (const theme of ["light", "dark"]) {
        for (const width of [1440, 1024]) {
            const context = await browser.newContext(
                { viewport: { width, height: 900 }, colorScheme: theme, reducedMotion: "reduce" });
            const page = await context.newPage();
            const file = `${name}-${width}-${theme}`;
            try {
                await states[name](page);
                await page.screenshot({ path: `${out}/${file}.png` });
                await page.addScriptTag({ path: process.env.AXE_PATH });
                const found = await page.evaluate(async () => (await window.axe.run()).violations
                    .map(v => `${v.impact} ${v.id}: ${v.nodes.map(n => n.target.join(" ")).slice(0, 3).join(", ")}`));
                say(`axe ${file}`, found.length === 0, found.join(" | "));
            } catch (error) {
                say(file, false, error.message.split("\n")[0]);
            }
            await context.close();
        }
    }
}

async function probes(browser) {
    const context = await browser.newContext({ viewport: { width: 1440, height: 900 }, acceptDownloads: true });
    const page = await context.newPage();
    const focus = () => page.evaluate(() => {
        const element = document.activeElement;
        const { top, bottom } = element.getBoundingClientRect();
        return `${element.tagName} ${element.value || element.textContent.trim().slice(0, 30)} ${top >= 0 && bottom <= innerHeight}`;
    });
    const download = async locator => {
        const [file] = await Promise.all([page.waitForEvent("download"), locator.click()]);
        return file.suggestedFilename();
    };

    await hidden(page);
    say("a wrong header has the focus, in view", await focus() === "TEXTAREA nonsense true", await focus());

    await states["action-failed"](page);
    const told = (await page.locator(".problem").innerText()).replace(/\s+/g, " ");
    say("a failed step is named", /[Ss]tep 2, Click/.test(told) && !/[`[]/.test(told), told);
    say("retry warns about the actions", told.includes("runs the actions once more"));
    const attempts = await page.getByRole("button", { name: /Attempts/ }).count();
    if (attempts) await page.getByRole("button", { name: /Attempts/ }).click();
    const all = await page.locator("main").innerText();
    say("no code anywhere in the failed run", !/actions\[|`/.test(all), `attempts toggle ${attempts}`);
    await page.getByRole("button", { name: "Try again" }).focus();
    await page.keyboard.press("Enter");
    await page.waitForSelector(".bar-cancel");
    await page.waitForSelector(".problem", { timeout: 90000 });
    await page.waitForTimeout(500);
    say("focus after try again", (await focus()).startsWith("BUTTON Scrape"), await focus());

    await open(page, scrape("/", "&country=DE"));
    await open(page, at("?url=no-such-host.example&fresh=true"));
    await run(page);
    const plain = await page.locator(".problem").innerText();
    say("no warning without actions", !plain.includes("actions once more"), plain.replace(/\s+/g, " "));

    await states["actions-result"](page);
    for (const link of await page.locator("a[download]:visible").all()) {
        say("action file name", true, await download(link));
    }
    await open(page, scrape("/links", "&formats=markdown,screenshot"));
    await run(page);
    await page.getByRole("tab", { name: "Screenshot" }).click();
    await page.waitForTimeout(500);
    say("screenshot file name", true, await download(page.getByRole("link", { name: "Download the screenshot" })));

    // "New scrape" starts empty, with a result, and with a draft no address holds
    for (const [name, prepare] of [
        ["after a result", async () => { await open(page, scrape("/links")); await run(page); }],
        ["with headers typed", async () => {
            await open(page, at(""));
            await page.getByRole("button", { name: /More options/ }).click();
            await page.getByLabel("Headers", { exact: true }).fill("X-A: 1");
            await page.getByLabel("Address", { exact: true }).focus();
            await page.waitForTimeout(600);
        }],
    ]) {
        await prepare();
        await page.keyboard.press("Control+k");
        await page.waitForTimeout(400);
        await page.keyboard.type("New scrape", { delay: 20 });
        await page.waitForTimeout(400);
        await page.keyboard.press("Enter");
        await page.waitForTimeout(900);
        const address = await page.getByLabel("Address", { exact: true }).inputValue();
        const results = await page.locator(".scraped").count();
        const headers = await page.getByLabel("Headers", { exact: true }).evaluateAll(all => all.map(x => x.value).join());
        say(`new scrape ${name} starts empty`, !address && !results && !headers, `"${address}" ${results} "${headers}" focus ${await focus()}`);
        if (name === "after a result") await page.screenshot({ path: `${out}/scrape-new-1440-light.png` });
    }

    // The way back from a hit's scrape still works
    await open(page, at("?tab=search&q=dachstein&limit=3"));
    await run(page, "Search");
    await page.getByRole("button", { name: /^Scrape this page/ }).first().click();
    await page.waitForTimeout(700);
    say("the hit's address has the focus", await page.evaluate(() => document.activeElement.matches(".bar input")));
    await page.goBack();
    await page.waitForTimeout(700);
    say("back leads to the hits", await page.locator(".found-hits li").count() > 0);
    await context.close();
}

(async () => {
    const empty = http.createServer((request, response) => {
        response.setHeader("Content-Type", "application/json");
        response.end(JSON.stringify({ query: "", results: [], unresponsive_engines: [] }));
    }).listen(5299, "127.0.0.1");
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH || "/opt/pw-browsers/chromium" });
    for (const name of Object.keys(states)) await shoot(browser, name);
    await probes(browser);
    await browser.close();
    empty.close();
})();
