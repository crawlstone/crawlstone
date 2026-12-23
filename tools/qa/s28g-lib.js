// Shared by s28g-*.js: a delaying proxy before the app on appPort + 1, pages in either theme, axe and psql.
const net = require("net");
const { execFileSync, spawn } = require("child_process");
const { chromium } = require("playwright");

const port = 5110;
const base = `http://127.0.0.1:${port + 1}`;
const state = { delay: 0 };
const forward = (from, to) => {
    from.on("data", chunk => setTimeout(() => to.writable && to.write(chunk), state.delay));
    from.on("end", () => setTimeout(() => to.end(), state.delay));
    from.on("error", () => to.destroy());
};
const proxy = net.createServer(client => {
    const server = net.connect(port, "127.0.0.1");
    forward(client, server);
    forward(server, client);
});

const errors = [];
const start = async () => {
    await new Promise(done => proxy.listen(port + 1, "127.0.0.1", done));
    return chromium.launch({ executablePath: "/opt/pw-browsers/chromium" });
};
const stop = async browser => {
    await browser.close();
    proxy.close();
    console.log("page errors:", errors.length, errors.slice(0, 3).join(" | "));
    process.exit(0);
};
const ready = page => page.waitForTimeout(20 * state.delay + 1800);
const open = async (browser, path, width = 1440, theme = "light") => {
    const context = await browser.newContext({ viewport: { width, height: width === 390 ? 844 : 900 }, colorScheme: theme,
        permissions: ["clipboard-read", "clipboard-write"] });
    const page = await context.newPage();
    page.on("pageerror", error => errors.push(error.message));
    await page.goto(base + path);
    await page.waitForLoadState("networkidle");
    await ready(page);
    return page;
};
const axe = async (page, name) => {
    await page.addScriptTag({ path: process.env.AXE });
    const found = await page.evaluate(async () => (await window.axe.run()).violations
        .map(v => `${v.impact} ${v.id} x${v.nodes.length} ${v.nodes[0].target.join(" ")}`));
    console.log("axe", name, found.length ? found.join("; ") : "clean");
};
const sql = text => execFileSync("psql", ["-h", "127.0.0.1", "-U", "crawlstone", "-d", "crawlstone_s1", "-Atc", text],
    { env: { ...process.env, PGPASSWORD: "crawlstone" } }).toString().trim();
const lock = (table, seconds) => spawn("psql", ["-h", "127.0.0.1", "-U", "crawlstone", "-d", "crawlstone_s1", "-c",
    `begin; lock table ${table} in exclusive mode; select pg_sleep(${seconds}); commit;`],
    { env: { ...process.env, PGPASSWORD: "crawlstone" }, stdio: "ignore" });
const focused = page => page.evaluate(() => {
    const e = document.activeElement;
    return `${e.tagName} "${(e.getAttribute("aria-label") || e.innerText || e.value || "").slice(0, 60)}"`;
});
module.exports = { state, start, stop, open, ready, axe, sql, lock, focused, base };
