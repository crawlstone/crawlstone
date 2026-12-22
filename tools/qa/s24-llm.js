// The model's formats in the playground and the Test buttons of the settings, at both widths and themes with axe.
//   NODE_PATH=$(npm root -g) AXE_PATH=axe.min.js node tools/qa/s24-llm.js <baseUrl> <siteUrl> <out> <part>
// Parts: play, nomodel (an app without Llm settings), tests, brave (an app that reaches Brave through the proxy),
// slow (keyboard and typing with 75 ms each way, through a proxy on the app's port + 1),
// after (a setting changed after a test, an unreachable search), secret (the webhooks' signing secret, rotated).
// The stored Llm:BaseUrl is changed by "tests" and reset at its end.
const { chromium } = require("playwright");
const http = require("http");
const { mkdirSync } = require("fs");

const [base, site, out, part] = process.argv.slice(2);
mkdirSync(out, { recursive: true });
const say = (name, detail = "") => console.log(name, detail);
const q = o => new URLSearchParams(o).toString();
const scrape = more => `${base}/playground?${q({ url: `${site}/`, fresh: "true", ...more })}`;
const schema = '{"type":"object","properties":{"products":{"type":"array"}}}';

async function open(page, url, ready = ".bar") {
    await page.goto(url);
    await page.waitForSelector(ready);
    await page.waitForTimeout(500);
}
async function run(page, selector = ".scraped, .problem") {
    await page.getByRole("button", { name: "Scrape", exact: true }).click();
    if (selector) await page.waitForSelector(selector, { timeout: 60000 });
    await page.waitForTimeout(700);
}
async function tab(page, name) {
    await page.locator(".scraped").getByRole("tab", { name, exact: true }).click();
    await page.waitForTimeout(400);
}
const focused = page => page.evaluate(() => {
    const e = document.activeElement;
    return `${e.tagName} ${e.getAttribute("aria-label") || e.textContent.trim().slice(0, 40) || e.id}`;
});
async function read(page, name, selector) {
    const text = await page.locator(selector).allInnerTexts().catch(() => []);
    say(`  ${name}:`, text.join(" / ").replace(/\s+/g, " ").slice(0, 260));
}

const row = path => `[data-path='${path}']`;
const test = (page, path) => page.locator(row(path)).getByRole("button", { name: /^Test / });
async function settings(page, section) { await open(page, `${base}/settings/${section}`, ".setting-row"); }
async function result(page, path) {
    await page.locator(`${row(path)} .setting-test-result`).filter({ hasText: /\./ }).waitFor({ timeout: 90000 });
    await read(page, path, `${row(path)} .setting-test-result`);
}
async function press(page, path) {
    await test(page, path).click();
    await result(page, path);
}
async function save(page, path, value) {
    await page.locator(`${row(path)} input`).fill(value);
    await page.locator(row(path)).getByRole("button", { name: "Save", exact: true }).click();
    await page.locator(row(path)).getByText("Saved", { exact: true }).waitFor();
}
async function reset(page, path) {
    const button = page.locator(row(path)).getByRole("button", { name: /^(Reset to default|Remove)/ });
    if (!await button.count()) return;
    await button.click();
    await page.waitForTimeout(700);
    // Only some rows ask first
    const confirm = page.locator("dialog[open] .setting-confirm");
    if (await confirm.count()) await confirm.click();
    await page.waitForTimeout(700);
}

const states = {
    play: {
        "json-words": async page => { await open(page, scrape({ formats: "markdown,json", prompt: "Name and price" })); await run(page); await tab(page, "JSON"); },
        "json-schema": async page => { await open(page, scrape({ formats: "json", schema })); await run(page); },
        "json-both": async page => { await open(page, scrape({ formats: "json", prompt: "Name and price", schema })); await run(page); },
        "json-neither": async page => { await open(page, scrape({ formats: "json" })); await run(page, null); },
        "json-broken": async page => { await open(page, scrape({ formats: "json", schema: '{"type":' })); await run(page, null); },
        "json-refused": async page => { await open(page, scrape({ formats: "json", schema: '{"type":"nonsense"}' })); await run(page, null); await page.waitForTimeout(3000); },
        "summary": async page => { await open(page, scrape({ formats: "markdown,summary" })); await run(page); await tab(page, "Summary"); },
        "model-running": async page => {
            await open(page, scrape({ formats: "summary" }));
            await run(page, null);
            await page.getByText("The language model reads the page").first().waitFor({ timeout: 10000 });
        },
    },
    nomodel: {
        "no-model": async page => { await open(page, scrape({ formats: "markdown,json,summary", prompt: "Name" })); },
        "no-model-run": async page => { await open(page, scrape({ formats: "markdown,summary" })); await run(page); },
        "tests-none": async page => { await settings(page, "llm"); say("  test buttons:", await page.locator(".setting-test").count()); },
    },
    tests: {
        "search-ready": page => settings(page, "search"),
        "search-works": async page => { await settings(page, "search"); await press(page, "Search:SearXng:BaseUrl"); },
        "search-unreachable": async page => { await settings(page, "search"); await press(page, "Search:Brave:ApiKey"); },
        "llm-running": async page => {
            await settings(page, "llm");
            await test(page, "Llm:Model").focus();
            await page.keyboard.press("Enter");
            await page.waitForTimeout(500);
            say("  focus while running:", await focused(page));
        },
        "llm-works": async page => {
            await settings(page, "llm");
            await test(page, "Llm:Model").focus();
            await page.keyboard.press("Enter");
            await result(page, "Llm:Model");
            say("  focus after the answer:", await focused(page));
        },
        "llm-unsaved-same": async page => {
            await settings(page, "llm");
            await press(page, "Llm:Model");
            await page.locator(`${row("Llm:Model")} input`).fill("other");
            await page.waitForTimeout(500);
            await read(page, "same row", `${row("Llm:Model")} .setting-test-result`);
        },
        "llm-unsaved-other": async page => {
            await settings(page, "llm");
            await page.locator(`${row("Llm:BaseUrl")} input`).fill("http://127.0.0.1:1/v1");
            await page.waitForTimeout(500);
            await read(page, "other row", `${row("Llm:Model")} .setting-test-result`);
        },
    },
    // In order: each step changes what is stored
    brave: { "search-refused": async page => { await settings(page, "search"); await press(page, "Search:Brave:ApiKey"); } },
};

async function shoot(browser, name, act, first) {
    for (const theme of ["light", "dark"]) {
        for (const width of [1440, 1024]) {
            const context = await browser.newContext(
                { viewport: { width, height: 900 }, colorScheme: theme, reducedMotion: "reduce" });
            const page = await context.newPage();
            const file = `${name}-${width}-${theme}`;
            try {
                await act(page);
                const card = page.locator(`${row("Llm:Model")} .setting-test, ${row("Search:Brave:ApiKey")} .setting-test`);
                if (name.startsWith("llm-") || name.startsWith("search-")) await card.first().scrollIntoViewIfNeeded();
                await page.screenshot({ path: `${out}/${file}.png` });
                await page.addScriptTag({ path: process.env.AXE_PATH });
                const found = await page.evaluate(async () => (await window.axe.run()).violations
                    .map(v => `${v.impact} ${v.id}: ${v.nodes.map(n => n.target.join(" ")).slice(0, 3).join(", ")}`));
                say(found.length ? "AXE " : "ok  ", `${file} ${found.join(" | ")}`);
                if (theme === "light" && width === 1440 && first) await first(page);
            } catch (error) {
                say("FAIL", `${file} ${error.message.split("\n").slice(0, 3).join(" ")}`);
            }
            await context.close();
        }
    }
}

(async () => {
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH || "/opt/pw-browsers/chromium" });
    const texts = async page => {
        await read(page, "text", ".problem, .form-field-error, .options-note, .scraped-summary, .scraped [role=tabpanel]:visible, [role=status]:visible");
        say("  focus:", await focused(page));
    };
    for (const [name, act] of Object.entries(states[part] || {})) await shoot(browser, name, act, texts);

    if (part === "slow") {
        const port = Number(new URL(base).port);
        const forward = (from, to) => {
            from.on("data", chunk => setTimeout(() => to.writable && to.write(chunk), 75));
            from.on("end", () => setTimeout(() => to.end(), 75));
            from.on("error", () => to.destroy());
        };
        const proxy = require("net").createServer(client => {
            const server = require("net").connect(port, "127.0.0.1");
            forward(client, server);
            forward(server, client);
        }).listen(port + 1, "127.0.0.1");
        const slow = `http://127.0.0.1:${port + 1}`;
        const page = await (await browser.newContext({ viewport: { width: 1440, height: 900 } })).newPage();
        await page.goto(`${slow}/playground?${q({ url: `${site}/`, fresh: "true" })}`);
        await page.waitForSelector(".bar");
        await page.waitForTimeout(3000);
        await page.getByRole("checkbox", { name: "JSON", exact: true }).focus();
        await page.keyboard.press("Space");
        await page.getByLabel("What to read out").waitFor();
        const prompt = "name and price of each product";
        await page.getByLabel("What to read out").pressSequentially(prompt, { delay: 35 });
        await page.keyboard.press("Tab");
        say("  tab from the prompt:", await focused(page));
        await page.getByLabel("JSON Schema").pressSequentially('{"type":"object"}', { delay: 35 });
        await page.getByRole("checkbox", { name: "Summary" }).click();
        await page.getByRole("button", { name: "Scrape", exact: true }).focus();
        await page.keyboard.press("Enter");
        await page.waitForSelector(".scraped, .problem", { timeout: 60000 });
        await page.waitForTimeout(1000);
        say("  typed text kept:", `${await page.getByLabel("What to read out").inputValue() === prompt} ${await page.getByLabel("JSON Schema").inputValue()}`);
        say("  result tabs:", (await page.locator(".scraped [role=tab]").allInnerTexts()).join(", "));
        await page.locator(".scraped [role=tab]").first().focus();
        await page.keyboard.press("ArrowRight");
        await page.waitForTimeout(600);
        say("  arrow right on the tabs:", await focused(page));

        await page.goto(`${slow}/settings/llm`);
        await page.waitForSelector(".setting-row");
        await page.waitForTimeout(3000);
        const model = page.locator(`${row("Llm:Model")} input`);
        await test(page, "Llm:Model").dblclick();
        await result(page, "Llm:Model");
        await model.press("End");
        await model.pressSequentially("-typed", { delay: 35 });
        await page.waitForTimeout(800);
        say("  typed:", await model.inputValue());
        await read(page, "while unsaved", `${row("Llm:Model")} .setting-test-result`);
        await page.keyboard.press("Tab");
        say("  tab from an unsaved input:", await focused(page));
        await page.locator(row("Llm:Model")).getByRole("button", { name: "Cancel" }).click();
        await page.waitForTimeout(800);
        say("  after cancel:", `${await model.inputValue()}, result "${await page.locator(`${row("Llm:Model")} .setting-test-result`).innerText()}"`);
        await model.focus();
        await page.keyboard.press("Tab");
        say("  tab from the input:", await focused(page));
        proxy.close();
        await page.context().close();
    }

    if (part === "after") {
        const setup = await (await browser.newContext()).newPage();
        await settings(setup, "llm");
        await reset(setup, "Llm:BaseUrl");
        await press(setup, "Llm:Model");
        await save(setup, "Llm:MaxInputTokens", "59999");
        await read(setup, "after saving another row, result", `${row("Llm:Model")} .setting-test-result`);
        await reset(setup, "Llm:MaxInputTokens");

        await settings(setup, "search");
        await save(setup, "Search:SearXng:BaseUrl", "http://127.0.0.1:1");
        await shoot(browser, "search-unreachable", async page => {
            await settings(page, "search");
            await press(page, "Search:SearXng:BaseUrl");
        });
        await settings(setup, "search");
        await press(setup, "Search:SearXng:BaseUrl");
        await reset(setup, "Search:SearXng:BaseUrl");
        await read(setup, "after a reset, result", `${row("Search:SearXng:BaseUrl")} .setting-test-result`);
    }

    if (part === "secret") {
        const secretRow = "Webhooks:SigningSecret";
        const rotate = page => page.locator(row(secretRow)).getByRole("button", { name: "Rotate secret" });
        const confirm = page => page.locator("dialog[open] .setting-confirm").click();
        const stored = async page => {
            await page.locator("dialog[open]").getByRole("button", { name: "Copy" }).click();
            await page.locator("dialog[open]").getByRole("button", { name: "I have stored it" }).click();
            await page.waitForTimeout(500);
        };
        const other = await (await browser.newContext()).newPage();
        const rotateElsewhere = async () => {
            await settings(other, "webhooks");
            await rotate(other).click();
            await confirm(other);
            await other.locator(".new-secret-value").waitFor();
            await stored(other);
        };
        await rotateElsewhere();
        await shoot(browser, "secret-ask", async page => {
            await settings(page, "webhooks");
            await rotate(page).focus();
            await page.keyboard.press("Enter");
            await page.locator("dialog[open] .setting-confirm").waitFor();
            await page.waitForTimeout(500);
            await read(page, "question", "dialog[open]");
            say("  focus:", await focused(page));
        }, async page => {
            await page.keyboard.press("Escape");
            await page.waitForTimeout(500);
            say("  focus after Escape:", await focused(page));
        });
        await shoot(browser, "secret-replaced", async page => {
            await settings(page, "webhooks");
            await rotate(page).click();
            await confirm(page);
            await page.locator(".new-secret-value").waitFor();
            await rotateElsewhere();
            await page.locator(".setting-replaced").waitFor({ timeout: 30000 });
            await page.waitForTimeout(500);
            await read(page, "replaced", "dialog[open]");
            say("  focus:", await focused(page));
        }, async page => {
            for (let n = 0; n < 5; n++) {
                await page.keyboard.press("Tab");
                say("  tab:", await focused(page));
            }
            await page.keyboard.press("Escape");
            await page.waitForTimeout(700);
            say("  focus after Escape:", `${await focused(page)}, dialogs ${await page.locator("dialog[open]").count()}`);
        });
    }

    if (part === "tests") {
        const refusing = http.createServer((request, response) => {
            response.statusCode = 401;
            response.end('{"error":{"message":"bad key"}}');
        }).listen(5299, "127.0.0.1");
        const setup = await (await browser.newContext()).newPage();
        for (const [name, url] of [["llm-refused", "http://127.0.0.1:5299/v1"], ["llm-unreachable", "http://127.0.0.1:1/v1"]]) {
            await settings(setup, "llm");
            await save(setup, "Llm:BaseUrl", url);
            await shoot(browser, name, async page => { await settings(page, "llm"); await press(page, "Llm:Model"); });
        }
        await settings(setup, "llm");
        await press(setup, "Llm:Model");
        await reset(setup, "Llm:BaseUrl");
        await read(setup, "after a reset, result", `${row("Llm:Model")} .setting-test-result`);
        refusing.close();
    }
    await browser.close();
})();
