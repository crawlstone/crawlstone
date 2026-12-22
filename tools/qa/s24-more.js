// The playground states s24.js leaves out, at both widths and themes with axe, then keyboard and tablet probes.
//   NODE_PATH=$(npm root -g) AXE_PATH=axe.min.js node tools/qa/s24-more.js <baseUrl> <siteUrl> <outageBaseUrl> <out>
// The third address is an app whose SearXng BaseUrl points at nothing.
const { chromium } = require("playwright");
const [base, site, outage, out] = process.argv.slice(2);

const at = query => `${base}/playground${query}`;
const json = value => encodeURIComponent(JSON.stringify(value));
const scrape = (path, more = "") => at(`?url=${encodeURIComponent(site + path)}&fresh=true${more}`);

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

async function add(page, kind) {
    await page.getByRole("button", { name: "Add action" }).click();
    await page.getByRole("menuitem", { name: kind, exact: true }).click();
    await page.waitForTimeout(300);
}

const states = {
    "actions-menu": async page => {
        await open(page, scrape("/links"));
        await page.getByRole("button", { name: "Add action" }).click();
        await page.waitForTimeout(400);
    },
    "actions-invalid": async page => {
        await open(page, scrape("/links"));
        for (const kind of ["Click", "Type text", "Run a script"]) await add(page, kind);
        await run(page, "Scrape", ".form-field-error");
    },
    "action-failed": async page => {
        await open(page, scrape("/links", `&timeout=6000&actions=${json([{ type: "click", selector: "#consent" }])}`));
        await run(page);
    },
    "actions-result": async page => {
        await open(page, scrape("/links", `&actions=${json([{ type: "screenshot" }, { type: "pdf" }, { type: "scrape" }])}`));
        await run(page);
        await page.getByRole("tab", { name: "Actions" }).click();
        await page.waitForTimeout(700);
    },
    "hidden-invalid": async page => {
        await open(page, scrape("/links"));
        const more = page.getByRole("button", { name: /More options/ });
        await more.click();
        await page.getByLabel("Headers", { exact: true }).fill("nonsense");
        await page.getByLabel("Address", { exact: true }).focus();
        await more.click();
        await run(page, "Scrape", null);
    },
    "scrape-source": async page => {
        await open(page, scrape("/links"));
        await run(page);
        await page.getByRole("button", { name: "Show source" }).click();
        await page.getByRole("button", { name: "Copy request" }).click();
        await page.getByRole("menuitem", { name: /cURL/ }).click();
        await page.waitForTimeout(600);
    },
    "scrape-cancelled": async page => {
        await open(page, scrape("/slow"));
        await page.getByRole("button", { name: "Scrape", exact: true }).click();
        await page.waitForTimeout(1200);
        await page.getByRole("button", { name: "Cancel" }).click();
        await page.waitForTimeout(700);
    },
    "search-invalid": async page => {
        await open(page, at("?tab=search&q=x"));
        await page.getByRole("checkbox", { name: "Web" }).click();
        await run(page, "Search", null);
    },
    "search-outage": async page => {
        await open(page, `${outage}/playground?tab=search&q=dachstein`);
        await run(page, "Search");
    },
};

async function shoot(browser, name) {
    for (const theme of ["light", "dark"]) {
        for (const width of [1440, 1024]) {
            const context = await browser.newContext(
                { viewport: { width, height: 900 }, colorScheme: theme, reducedMotion: "reduce" });
            await context.grantPermissions(["clipboard-read", "clipboard-write"]);
            const page = await context.newPage();
            const file = `${name}-${width}-${theme}`;
            try {
                await states[name](page);
                await page.screenshot({ path: `${out}/${file}.png` });
                await page.addScriptTag({ path: process.env.AXE_PATH });
                const found = await page.evaluate(async () => (await window.axe.run()).violations
                    .map(v => `${v.impact} ${v.id}: ${v.nodes.map(n => n.target.join(" ")).slice(0, 3).join(", ")}`));
                console.log(found.length ? "FAIL" : "ok  ", `axe ${file}`, found.join(" | "));
            } catch (error) {
                console.log("FAIL", file, error.message.split("\n")[0]);
            }
            await context.close();
        }
    }
}

async function probes(browser) {
    const context = await browser.newContext({ viewport: { width: 768, height: 1024 } });
    const page = await context.newPage();
    await open(page, scrape("/links", "&formats=markdown,html,rawHtml,links,images,screenshot"));
    await run(page);
    await page.screenshot({ path: `${out}/scrape-result-768-light.png` });
    console.log("tablet scroll width", await page.evaluate(() => [document.documentElement.scrollWidth, innerWidth]));

    const focus = () => page.evaluate(() => document.activeElement.getAttribute("aria-label")
        || document.activeElement.textContent.trim().slice(0, 30) || document.activeElement.tagName);
    await open(page, scrape("/links"));
    for (const kind of ["Wait", "Scroll"]) await add(page, kind);
    for (let n = 0; n < 2; n++) {
        await page.getByRole("button", { name: /^Remove.*step 1$/ }).focus();
        await page.keyboard.press("Enter");
        await page.waitForTimeout(400);
        console.log("focus after removing a step:", await focus());
    }
    await page.getByRole("button", { name: "Use example.com" }).focus();
    await page.keyboard.press("Enter");
    await page.waitForTimeout(600);
    console.log("focus after the empty state's action:", await focus());
    await context.close();
}

(async () => {
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH || "/opt/pw-browsers/chromium" });
    await Promise.all([0, 1, 2].map(async turn => {
        for (const name of Object.keys(states).filter((_, index) => index % 3 === turn)) await shoot(browser, name);
    }));
    await probes(browser);
    await browser.close();
})();
