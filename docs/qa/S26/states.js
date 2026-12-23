// Empty, long content, loading and error states of the proxies page, with axe on each.
//   NODE_PATH=$(npm root -g) AXE_PATH=axe.min.js PGPASSWORD=crawlstone node docs/qa/S26/states.js <db> [baseUrl]
// The database holds no proxy at the start. A table lock brings up the loading and error states.
const { chromium } = require("playwright");
const { spawn } = require("node:child_process");

const database = process.argv[2];
const base = process.argv[3] || "http://127.0.0.1:5110";
const out = "docs/qa/S26";

async function shoot(context, name, ready) {
    for (const theme of ["light", "dark"]) {
        for (const width of [1440, 1024]) {
            const page = await context.newPage();
            await page.emulateMedia({ colorScheme: theme, reducedMotion: "reduce" });
            await page.setViewportSize({ width, height: 900 });
            await page.goto(`${base}/proxies`);
            await ready(page);
            await page.waitForTimeout(600);
            await page.screenshot({ path: `${out}/${name}-${width}-${theme}.png` });
            await page.addScriptTag({ path: process.env.AXE_PATH });
            const found = await page.evaluate(async () => (await window.axe.run()).violations
                .map(v => `${v.impact} ${v.id}: ${v.nodes.map(n => n.target.join(" ")).slice(0, 3).join(", ")}`));
            console.log(`${name} ${width} ${theme}`, found.join(" | ") || "axe clean");
            await page.close();
        }
    }
}

// Holds every read of the proxies until it is ended
function lock() {
    const psql = spawn("psql", ["-h", "127.0.0.1", "-U", "crawlstone", "-d", database, "-q"], {
        stdio: ["pipe", "ignore", "inherit"] });
    psql.stdin.write("begin; lock table mt_doc_proxyendpoint in access exclusive mode;\n");
    return () => psql.stdin.end("rollback;\n");
}

async function run() {
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH || "/opt/pw-browsers/chromium" });
    const context = await browser.newContext();

    await shoot(context, "empty", page => page.waitForSelector(".empty-state"));

    const page = await context.newPage();
    await page.goto(`${base}/proxies`);
    await page.getByRole("button", { name: "Add proxy" }).first().click();
    await page.getByLabel("Host").fill(`${"very-long-proxy-host-name.".repeat(8)}example`);
    await page.getByLabel("Port").fill("8080");
    await page.getByLabel("Name", { exact: true }).fill("Ein sehr langer Name eines Proxys ".repeat(3).slice(0, 100));
    await page.getByLabel("Country").fill("AT");
    await page.locator("dialog[open] button[type=submit]").click();
    await page.waitForSelector(".proxy-open");
    await page.close();

    await shoot(context, "long", p => p.waitForSelector(".proxy-open"));

    let unlock = lock();
    await new Promise(done => setTimeout(done, 1000));
    await shoot(context, "loading", p => p.waitForSelector("table[aria-busy=true]"));
    // A page gives up once the database's command timeout passed
    await shoot(context, "error", p => p.getByText("The proxies couldn't be loaded.").waitFor({ timeout: 60000 }));
    unlock();

    await browser.close();
}

run().catch(error => { console.error(error.message); process.exit(1); });
