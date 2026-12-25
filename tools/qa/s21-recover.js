// Skeletons while a navigation inside the circuit waits, and Retry after an outage. The script locks and closes the
// database it is given, which must be a throwaway one that the app behind baseUrl uses.
//   NODE_PATH=$(npm root -g) AXE_PATH=axe.min.js PGPASSWORD=crawlstone node tools/qa/s21-recover.js <db> <baseUrl>
const { spawn, execFileSync } = require("child_process");
const { chromium } = require("playwright");

const [db, base] = process.argv.slice(2);
const psql = (name, sql) => ["-h", "127.0.0.1", "-U", "crawlstone", "-d", name, "-qc", sql];
const lock = "begin; lock table mt_doc_requestrecord in access exclusive mode; select pg_sleep(6); commit;";

async function run() {
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH || "/opt/pw-browsers/chromium" });
    for (const theme of ["light", "dark"]) {
        for (const width of [1440, 1024]) {
            const page = await browser.newPage({ viewport: { width, height: 900 }, colorScheme: theme });
            for (const [name, link] of [["activity", "Activity"], ["request-log", "Request log"]]) {
                await page.goto(`${base}/jobs`);
                await page.waitForTimeout(1500);
                spawn("psql", psql(db, lock), { stdio: "ignore" });
                await page.waitForTimeout(700);
                await page.getByRole("link", { name: link, exact: true }).click();
                await page.waitForTimeout(1200);
                await page.screenshot({ path: `.context/qa/S21/${name}-loading-${width}-${theme}.png` });
                await page.addScriptTag({ path: process.env.AXE_PATH });
                const found = await page.evaluate(async () => (await window.axe.run()).violations.map(v => v.id));
                console.log(name, "loading", width, theme, found.join(" ") || "axe clean");
                await page.waitForTimeout(5000);
            }
            await page.close();
        }
    }

    const page = await browser.newPage({ viewport: { width: 1440, height: 900 } });
    for (const [name, path, button] of [["activity", "/", "Try again"], ["request-log", "/request-log", "Try again"]]) {
        execFileSync("psql", psql("postgres", `alter database ${db} allow_connections false`));
        execFileSync("psql", psql("postgres",
            `select pg_terminate_backend(pid) from pg_stat_activity where datname = '${db}'`), { stdio: "ignore" });
        await page.waitForTimeout(16000);
        await page.goto(base + path);
        await page.waitForTimeout(3000);
        execFileSync("psql", psql("postgres", `alter database ${db} allow_connections true`));
        await page.getByRole("button", { name: button }).click();
        await page.waitForTimeout(3000);
        const left = await page.getByRole("button", { name: button }).count();
        console.log(name, "after", button, left ? "still failed" : "recovered");
    }
    await browser.close();
}

run().catch(error => { console.error(error.message.slice(0, 300)); process.exit(1); });
