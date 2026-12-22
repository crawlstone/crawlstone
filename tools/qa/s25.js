// The job list and job detail (S25) in their states, with axe, against a running app with the demo data.
//   NODE_PATH=$(npm root -g) AXE_PATH=axe.min.js node tools/qa/s25.js <baseUrl> <outDir> shots
// "use" instead of "shots" repeats the measured findings: titles under the actions, the sheet's gap, focus after End
// and after "Clear filters". The other checks of the review, on live jobs, are told in docs/qa/S25/README.md.
const { chromium } = require("playwright");

const base = process.argv[2] || "http://127.0.0.1:5120";
const out = process.argv[3] || "docs/qa/S25";
const axe = process.env.AXE_PATH;
const id = n => `${n.toString(16).padStart(8, "0")}-0521-4001-8000-000000000001`;
const job = n => `/jobs/${id(n)}`;
const problems = [];
const wait = ms => new Promise(done => setTimeout(done, ms));

async function open(page, path) {
    await page.goto(base + path);
    await page.waitForSelector("h1");
    await page.waitForFunction(() => !document.querySelector(".job-loading, tr.data-table-skeleton"), null,
        { timeout: 10000 }).catch(() => problems.push(`${path}: still loading`));
    await page.evaluate(() => document.fonts.ready);
    await wait(900);
}

async function check(page, name) {
    const found = await page.evaluate(() => {
        const text = document.body.innerText;
        const wide = [document.documentElement, document.querySelector(".shell-content")]
            .some(e => e && e.scrollWidth > e.clientWidth + 1);
        const codes = text.match(/[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}|\b[A-Z][a-z]+[A-Z][A-Za-z]+\b|\b[a-z]+_[a-z_]+\b/g);
        return { wide, codes: [...new Set(codes || [])].slice(0, 8), title: document.title };
    });
    if (found.wide) problems.push(`${name}: scrolls sideways`);
    if (found.codes.length) problems.push(`${name}: code-like words ${found.codes}`);
    if (!axe) return;
    await page.addScriptTag({ path: axe });
    const bad = await page.evaluate(async () => (await window.axe.run()).violations
        .map(v => `${v.impact} ${v.id} x${v.nodes.length}: ${v.nodes.map(n => n.target.join(" ")).slice(0, 3)}`));
    bad.forEach(v => problems.push(`${name}: axe ${v}`));
}

const click = async (page, selector) => { await page.locator(selector).first().click(); await wait(800); };
const rowOf = state => `.job-pages-table tr.data-table-row:has-text("${state}") button.job-page-open`;

// name, path, what to do before the shot, whether the phone width is shot too
const states = [
    ["list-populated", "/jobs"],
    ["list-filtered", "/jobs?status=Failed"],
    ["list-filtered-empty", "/jobs?status=Failed&kind=Crawl&key=00000000-0000-0000-0000-000000000001"],
    ["detail-expired", job(1), null, true],
    ["detail-failed", job(54), null, true],
    ["detail-cancelled", job(55), null, true],
    ["detail-failedpages", job(56), null, true],
    ["detail-long", job(57), null, true],
    ["detail-many", job(58), null, true],
    ["detail-webhook", job(59), null, true],
    ["detail-running", job(60), null, true],
    ["detail-running2", job(61), null, true],
    ["detail-unknown", job(999), null, true],
    ["detail-badid", "/jobs/nope", null, true],
    ["sheet-ok", job(57), p => click(p, ".job-pages-table button.job-page-open"), true],
    ["sheet-failed", job(56) + "?state=Failed", p => click(p, ".job-pages-table button.job-page-open"), true],
    ["pages-failed", job(56) + "?state=Failed", null, true],
    ["pages-skipped", job(56) + "?state=Skipped", null, true],
    ["cancel-dialog", job(60), p => click(p, "button:has-text('Cancel job')"), true],
    ["again-dialog", job(59), p => click(p, "button:has-text('Run again')"), true],
    ["overflow-menu", job(59), p => click(p, "button[aria-label='More actions']"), true],
];

async function shots(browser) {
    const only = process.env.ONLY;
    for (const theme of ["light", "dark"]) {
        for (const [width, height] of [[1440, 900], [1024, 768], [390, 844]]) {
            if (width === 390 && theme === "dark" && !process.env.PHONE_DARK) continue;
            const context = await browser.newContext(
                { viewport: { width, height }, colorScheme: theme, reducedMotion: "reduce" });
            const page = await context.newPage();
            for (const [name, path, act, phone] of states) {
                if (only && !name.match(only) || width === 390 && !phone) continue;
                const file = `${name}-${width}-${theme}`;
                try {
                    await open(page, path);
                    if (act) await act(page);
                    await page.screenshot({ path: `${out}/${file}.png` });
                    await check(page, file);
                } catch (error) {
                    problems.push(`${file}: ${error.message.split("\n")[0]}`);
                }
            }
            await context.close();
        }
    }
}

async function use(browser) {
    const page = await browser.newPage({ viewport: { width: 1440, height: 900 } });
    for (const [width, height] of [[1440, 900], [1024, 768], [390, 844]]) {
        await page.setViewportSize({ width, height });
        for (const n of [54, 57]) {
            await open(page, job(n));
            const covered = await page.evaluate(() => {
                const title = document.querySelector("h1");
                const range = document.createRange();
                range.selectNodeContents(title);
                const actions = document.querySelector(".page-header button").getBoundingClientRect();
                return [...range.getClientRects()].some(line => line.right > actions.left + 1
                    && line.bottom > actions.top && line.top < actions.bottom);
            });
            console.log(`title of job ${n} at ${width}: ${covered ? "FAIL, under the actions" : "ok"}`);
        }
    }
    await open(page, `${job(56)}?state=Failed`);
    await click(page, rowOf("Failed"));
    const gap = await page.evaluate(() => document.querySelector(".job-facts-problem").getBoundingClientRect().top
        - document.querySelector(".job-facts").getBoundingClientRect().bottom);
    console.log(`sheet, above the problem: ${gap < 8 ? "FAIL, " : "ok, "}${Math.round(gap)} px`);
    await open(page, "/jobs");
    const wide = await page.evaluate(() => document.querySelector(".shell-content").scrollWidth - innerWidth);
    console.log(`list at 390: ${wide > 1 ? `FAIL, ${wide} px too wide` : "ok"}`);
    await page.setViewportSize({ width: 1440, height: 900 });
    const focused = () => page.evaluate(() => document.activeElement === document.body ? "BODY, FAIL"
        : (document.activeElement.innerText || document.activeElement.tagName).slice(0, 30));
    await open(page, job(58));
    await page.locator(".job-pages-table button.job-page-open").first().focus();
    for (const key of ["End", "Home"]) {
        await page.keyboard.press(key);
        await wait(1500);
        const top = await page.locator(".job-pages-table .data-table").evaluate(e => Math.round(e.scrollTop));
        console.log(`${key} from a row of 3,000 pages: scrolled to ${top}, focus on ${await focused()}`);
    }
    await open(page, "/jobs?status=Failed");
    await page.getByRole("button", { name: "Clear filters" }).first().focus();
    await page.keyboard.press("Enter");
    await wait(1200);
    console.log(`focus after "Clear filters": ${await focused()}`);
}

(async () => {
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH || "/opt/pw-browsers/chromium" });
    if (process.argv[4] === "use") {
        await use(browser);
        return browser.close();
    }
    await shots(browser);
    await browser.close();
    // The same finding on many shots is told once with its shots
    const told = new Map();
    for (const problem of problems) {
        const [name, ...rest] = problem.split(": ");
        const what = rest.join(": ");
        told.set(what, [...(told.get(what) || []), name]);
    }
    for (const [what, names] of told) console.log(`${what} [${names.length}: ${names.slice(0, 3).join(" ")}]`);
    console.log("done", told.size, "distinct findings");
})();
