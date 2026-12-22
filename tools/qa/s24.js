// The playground in its states at both widths and themes, with axe on each, then what a list doesn't show: a huge page
// keeps the circuit alive, a hostile one runs nothing, cancel stops a run, and the keyboard does all of it.
//   NODE_PATH=$(npm root -g) AXE_PATH=axe.min.js node tools/qa/s24.js <baseUrl> <siteUrl> <outputFolder> [shots|use]
// The site is tools/qa/s24-site.js; the search asks the app's own provider.
const { chromium } = require("playwright");
const { mkdirSync } = require("fs");

const [base, site, out, part] = process.argv.slice(2);
mkdirSync(out, { recursive: true });

let failed = false;
const say = (name, ok, detail = "") => {
    failed ||= !ok;
    console.log(ok ? "ok  " : "FAIL", name, detail);
};

const at = query => `${base}/playground${query}`;
const scrape = (path, more = "") => at(`?url=${encodeURIComponent(site + path)}&fresh=true${more}`);
const actions = encodeURIComponent(JSON.stringify([
    { type: "click", selector: "#consent" }, { type: "scroll", direction: "down" }, { type: "screenshot", fullPage: true }]));

async function open(page, url) {
    await page.goto(url);
    await page.waitForSelector(".bar");
    await page.waitForTimeout(200);
}

async function run(page, verb = "Scrape") {
    await page.getByRole("button", { name: verb, exact: true }).click();
    await page.waitForSelector(".scraped, .found, .problem", { timeout: 60000 });
    await page.waitForTimeout(500);
}

const states = {
    "scrape-empty": page => open(page, at("")),
    "scrape-running": async page => {
        await open(page, scrape("/slow"));
        await page.getByRole("button", { name: "Scrape", exact: true }).click();
        await page.waitForTimeout(1200);
    },
    "scrape-result": async page => { await open(page, scrape("/links", "&formats=markdown,html,links,screenshot")); await run(page); },
    "scrape-links": async page => {
        await open(page, scrape("/links", "&formats=markdown,links"));
        await run(page);
        await page.getByRole("tab", { name: "Links" }).click();
        await page.waitForTimeout(500);
    },
    "scrape-long": async page => { await open(page, scrape("/big", "&formats=markdown,rawHtml")); await run(page); },
    "scrape-arabic": async page => { await open(page, scrape("/arabic")); await run(page); },
    "scrape-nothing": async page => { await open(page, scrape("/empty")); await run(page); },
    "scrape-refused": async page => { await open(page, scrape("/refused")); await run(page); },
    "scrape-error": async page => { await open(page, at("?url=no-such-host.example&fresh=true")); await run(page); },
    "scrape-invalid": async page => {
        await open(page, at(`?country=zz9&timeout=5&actions=${actions}`));
        await page.getByRole("button", { name: "Scrape", exact: true }).click();
        await page.waitForTimeout(500);
    },
    "scrape-options": page => open(page, scrape("/", `&timeout=30000&actions=${actions}`)),
    "scrape-json": async page => { await open(page, scrape("/", "&formats=markdown,json,summary&prompt=Name%20and%20price")); await run(page);
        await page.locator(".scraped").getByRole("tab", { name: "JSON", exact: true }).click(); await page.waitForTimeout(300); },
    "scrape-summary": async page => { await open(page, scrape("/", "&formats=summary")); await run(page); },
    "search-empty": page => open(page, at("?tab=search")),
    "search-result": async page => { await open(page, at("?tab=search&q=dachstein%20wandern&sources=web,news,images&limit=5")); await run(page, "Search"); },
    "search-sheet": async page => {
        await open(page, at("?tab=search&q=postgres%20full%20text%20search&limit=3&pages=true"));
        await run(page, "Search");
        await page.getByRole("button", { name: /^Show page/ }).first().click({ timeout: 5000 });
        await page.waitForTimeout(700);
    },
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

async function use(browser) {
    const context = await browser.newContext({ viewport: { width: 1440, height: 900 }, acceptDownloads: true });
    await context.grantPermissions(["clipboard-read", "clipboard-write"]);
    const page = await context.newPage();
    const problems = [];
    page.on("console", message => message.type() === "error" && problems.push(message.text()));
    page.on("pageerror", error => problems.push(error.message));

    // Huge: a click elsewhere is answered while the page is read, and right after
    await open(page, scrape("/big", "&formats=markdown,html,rawHtml,links"));
    await page.getByRole("button", { name: "Scrape", exact: true }).click();
    let slowest = 0;
    const phone = page.getByRole("checkbox", { name: "As a phone" });
    for (let n = 0; n < 60; n++) {
        const start = Date.now();
        const want = (await phone.getAttribute("aria-checked")) === "true" ? "false" : "true";
        await phone.click();
        await page.waitForFunction(value => [...document.querySelectorAll(".checkbox")]
            .find(box => box.textContent.includes("As a phone")).querySelector("button").ariaChecked === value, want, { timeout: 20000 });
        slowest = Math.max(slowest, Date.now() - start);
        if (await page.locator(".result-text").count()) break;
        await page.waitForTimeout(100);
    }
    say("huge: every click answered", slowest < 1000, `slowest ${slowest} ms`);
    await page.waitForSelector(".result-text", { timeout: 60000 });
    const raw = Date.now();
    await page.getByRole("tab", { name: "Raw HTML" }).click();
    await page.waitForSelector("pre");
    say("huge: raw html shown", Date.now() - raw < 2000, `${Date.now() - raw} ms, ${(await page.locator("pre").textContent()).length} characters`);
    const [download] = await Promise.all([page.waitForEvent("download"), page.getByRole("button", { name: "Download" }).click()]);
    const size = require("fs").statSync(await download.path()).size;
    say("huge: download is whole", size > 3000000, `${download.suggestedFilename()} ${size} bytes`);

    // Hostile
    await open(page, scrape("/hostile", "&formats=markdown,html,rawHtml,links,images"));
    await run(page);
    for (const tab of ["Markdown", "HTML", "Raw HTML", "Links", "Images"]) {
        await page.locator(".scraped").getByRole("tab", { name: tab, exact: true }).click();
        await page.waitForTimeout(200);
    }
    const harm = await page.evaluate(() => ({
        ran: window.pwned, images: document.querySelectorAll(".scraped img").length,
        links: document.querySelectorAll("a[href^='javascript']").length }));
    say("hostile: nothing runs", !harm.ran && !harm.images && !harm.links, JSON.stringify(harm));

    // Keyboard alone: run, cancel, add a step, move it, copy
    await open(page, scrape("/slow"));
    await page.getByLabel("Address", { exact: true }).focus();
    await page.keyboard.press("Enter");
    await page.waitForSelector(".bar-cancel");
    await page.keyboard.press("Tab");
    await page.keyboard.press("Tab");
    say("keyboard: cancel is next to run", await page.evaluate(() => document.activeElement.textContent.trim() === "Cancel"));
    await page.keyboard.press("Enter");
    await page.waitForSelector(".outcome-cancelled", { timeout: 1500 });
    await page.waitForTimeout(200);
    say("keyboard: focus is back on run", await page.evaluate(() => document.activeElement.textContent.trim() === "Scrape"));

    for (const kind of ["Click", "Scroll"]) {
        await page.getByRole("button", { name: "Add action" }).focus();
        await page.keyboard.press("ArrowDown");
        await page.waitForTimeout(200);
        await page.keyboard.press(kind === "Click" ? "c" : "s");
        await page.waitForTimeout(150);
        await page.keyboard.press("Enter");
        await page.waitForTimeout(300);
    }
    await page.getByRole("button", { name: "Move up: Scroll, step 2" }).focus();
    await page.keyboard.press("Enter");
    await page.waitForTimeout(300);
    const steps = await page.locator(".actions h3").allTextContents();
    const focused = await page.evaluate(() => document.activeElement.getAttribute("aria-label"));
    say("keyboard: a step moves", steps.join() === "1. Scroll,2. Click", steps.join());
    say("keyboard: focus follows the step", focused === "Move down: Scroll, step 1", focused);

    await page.getByRole("button", { name: "Copy request" }).focus();
    await page.keyboard.press("ArrowDown");
    await page.waitForTimeout(200);
    await page.keyboard.press("Enter");
    await page.waitForTimeout(400);
    say("a step without a selector is refused before copying", await page.locator(".actions .form-field-error").count() === 1);
    await page.getByLabel("CSS selector", { exact: true }).fill("#consent");
    await page.getByRole("button", { name: "Copy request" }).focus();
    await page.keyboard.press("ArrowDown");
    await page.waitForTimeout(200);
    await page.keyboard.press("Enter");
    await page.waitForTimeout(400);
    const copied = await page.evaluate(() => navigator.clipboard.readText());
    say("copied as cURL", copied.startsWith("curl -X POST") && copied.includes("YOUR_API_KEY"), `\n${copied}`);

    await page.waitForTimeout(600);
    say("the address holds the steps", decodeURIComponent(page.url()).includes("#consent"));
    await page.reload();
    await page.waitForSelector(".actions h3");
    say("a reload brings them back", (await page.locator(".actions h3").count()) === 2);
    // A wrong option far down is found
    await open(page, scrape("/"));
    await page.getByRole("button", { name: "More options" }).click();
    await page.getByLabel("Headers").fill("nonsense");
    await page.getByRole("button", { name: /More options/ }).click();
    await page.getByRole("button", { name: "Scrape", exact: true }).click();
    await page.waitForTimeout(500);
    const wrong = await page.evaluate(() => {
        const { tagName, value } = document.activeElement;
        const { top, bottom } = document.activeElement.getBoundingClientRect();
        return `${tagName} ${value} ${top > 0 && bottom < innerHeight}`;
    });
    say("a wrong header gets the focus, in view", wrong === "TEXTAREA nonsense true", wrong);

    // A failed step is named as in the list
    const missing = encodeURIComponent(JSON.stringify([{ type: "press", key: "Tab" }, { type: "click", selector: "#none" }]));
    await open(page, scrape("/", `&timeout=9000&actions=${missing}`));
    await run(page);
    const told = await page.locator(".problem").innerText();
    say("a failed step is named", /[Ss]tep 2, Click/.test(told) && !/[`[]/.test(told), told.replace(/\s+/g, " "));

    // From a hit to its scrape and back
    await open(page, at("?tab=search&q=dachstein&limit=3"));
    await run(page, "Search");
    await page.getByRole("button", { name: /^Scrape this page/ }).first().click();
    await page.waitForTimeout(600);
    say("the hit's address has the focus", await page.evaluate(() => document.activeElement.matches(".bar input")));
    await page.goBack();
    await page.waitForTimeout(600);
    say("back leads to the hits", await page.locator(".found-hits li").count() > 0);

    say("nothing in the console", problems.length === 0, problems.slice(0, 3).join(" | "));
    await context.close();
}

(async () => {
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH || "/opt/pw-browsers/chromium" });
    if (part !== "shots") await use(browser);
    // Three at once: each state is a page of its own
    const names = part === "use" ? [] : Object.keys(states);
    await Promise.all([0, 1, 2].map(async turn => {
        for (const name of names.filter((_, index) => index % 3 === turn)) await shoot(browser, name);
    }));
    await browser.close();
    process.exit(failed ? 1 : 0);
})();
