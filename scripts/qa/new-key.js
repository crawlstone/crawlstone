// Issues and rotates keys over a slow line and does what loses a key: double clicks, Cancel, Escape twice, reloading,
// going back and a line that breaks off. Fails when a key was made that nobody saw. It adds keys to the database.
//   NODE_PATH=$(npm root -g) node scripts/qa/new-key.js [appPort] [oneWayDelayMs]
// It delays each way through a TCP proxy on appPort + 1.
const net = require("net");
const { chromium } = require("playwright");

const port = Number(process.argv[2] || 5080);
const delay = Number(process.argv[3] || 150);
const base = `http://127.0.0.1:${port + 1}`;
const run = Date.now().toString(36);
const sockets = new Set();
let failed = 0;

// Whether what a browser sends is lost, as when it is gone
let lost = false;

const forward = (from, to, fromBrowser) => {
    from.on("data", chunk => {
        if (!(lost && fromBrowser)) setTimeout(() => to.writable && to.write(chunk), delay);
    });
    from.on("end", () => setTimeout(() => to.end(), delay));
    from.on("error", () => to.destroy());
};
const proxy = net.createServer(client => {
    const server = net.connect(port, "127.0.0.1");
    sockets.add(client).add(server);
    forward(client, server, true);
    forward(server, client, false);
});

function check(name, holds, detail = "") {
    if (!holds) failed++;
    console.log(`${holds ? "ok  " : "FAIL"} ${name}${holds ? "" : ` ${detail}`}`);
}

const settle = page => page.waitForTimeout(6 * delay + 600);
const secret = page => page.locator(".key-secret-value").textContent({ timeout: 8000 }).catch(() => null);
const button = (page, name) => page.locator("dialog").getByRole("button", { name, exact: true });
// By a script, as a person clicks on what the screen still shows, without Playwright's checks between
const quickly = (page, names) => page.evaluate(names => {
    const all = [...document.querySelectorAll("dialog button")];
    names.forEach(name => all.find(button => button.textContent.trim() === name).click());
}, names);

async function open(browser) {
    const page = await browser.newPage({ viewport: { width: 1440, height: 900 } });
    page.asked = 0;
    page.errors = [];
    page.on("pageerror", error => page.errors.push(error.message));
    page.on("dialog", dialog => { page.asked++; dialog.dismiss(); });
    await page.goto(`${base}/jobs`);
    await settle(page);
    // By the link, so that going back stays in the page
    await page.locator("a[href$='api-keys']").first().click();
    await page.getByRole("button", { name: "Issue key", exact: true }).waitFor();
    await settle(page);
    return page;
}

async function openIssue(page, name) {
    await page.getByRole("button", { name: "Issue key", exact: true }).click();
    await page.locator("dialog[open] input").first().waitFor();
    await page.locator("dialog[open] input").first().fill(name);
    await settle(page);
}

async function openRotate(page, name) {
    await page.getByRole("button", { name: `Actions for ${name}`, exact: true }).click();
    await page.getByRole("menuitem", { name: "Rotate key" }).click();
    await page.locator("dialog[open] #rotate-key").waitFor();
    await settle(page);
}

const ending = (page, name) =>
    page.locator("tbody tr", { has: page.getByText(name, { exact: true }) }).locator("code").textContent();

// The key on screen is the one that counts
async function expectSeen(page, title, name) {
    const shown = await secret(page);
    await settle(page);
    const last = await ending(page, name).catch(() => null);
    check(title, shown && last && last.endsWith(shown.slice(-4)), `shown ${shown?.slice(-4)}, in force ${last}`);
}

async function store(page) {
    await button(page, "Copy").click();
    await button(page, "I have stored it").click();
    await page.locator(".key-dialogs dialog").waitFor({ state: "detached" });
    await settle(page);
}

const tricks = {
    "a double click": page => quickly(page, ["ACTION", "ACTION"]),
    "a second click as the first comes through": async page => {
        await quickly(page, ["ACTION"]);
        const box = await page.evaluate(() => {
            const last = [...document.querySelectorAll("dialog .dialog-footer button")].at(-1).getBoundingClientRect();
            return { x: last.x + last.width / 2, y: last.y + last.height / 2 };
        });
        for (let i = 0; i < 25; i++) {
            await page.mouse.click(box.x, box.y);
            await page.waitForTimeout(50);
        }
    },
    "Cancel right after": page => quickly(page, ["ACTION", "Cancel"]),
    "Escape twice right after": async page => {
        await quickly(page, ["ACTION"]);
        await page.keyboard.press("Escape");
        await page.keyboard.press("Escape");
    },
    "Escape twice while it runs": async page => {
        await quickly(page, ["ACTION"]);
        await page.waitForTimeout(2 * delay + 20);
        await page.keyboard.press("Escape");
        await page.keyboard.press("Escape");
    },
    "a reload right after": async page => {
        await quickly(page, ["ACTION"]);
        await page.evaluate(() => location.reload());
    },
    "going back right after": async page => {
        await quickly(page, ["ACTION"]);
        await page.evaluate(() => history.back());
    }
};

async function trick(browser, action, title, act, at) {
    const page = await open(browser);
    const name = `${run} ${action} ${at}`;
    const real = action === "Issue" ? "Issue key" : "Rotate key";
    await openIssue(page, name);
    if (action === "Rotate") {
        await quickly(page, ["Issue key"]);
        await secret(page);
        await store(page);
        await openRotate(page, name);
    }

    // The tricks name the action of either dialog the same
    const evaluate = page.evaluate.bind(page);
    page.evaluate = (body, names) =>
        Array.isArray(names) ? evaluate(body, names.map(name => name === "ACTION" ? real : name)) : evaluate(body, names);
    await act(page);
    await expectSeen(page, `${action}: ${title}`, name);
    if (page.errors.length) check(`${action}: ${title}, no error`, false, page.errors[0]);
    await page.close();
}

async function leaving(browser) {
    const page = await open(browser);
    const name = `${run} leaving`;
    await openIssue(page, name);
    await quickly(page, ["Issue key"]);
    const shown = await secret(page);
    await settle(page);
    check("not stored before a copy", await button(page, "I have stored it").isDisabled());

    // By hand: nothing selected is no copy, and focus selects the whole key
    const key = page.locator(".key-secret-value");
    await key.focus();
    await page.evaluate(() => getSelection().removeAllRanges());
    await page.keyboard.press("Control+c");
    await settle(page);
    check("a copy of nothing is none", await button(page, "I have stored it").isDisabled());
    await button(page, "Copy").focus();
    await key.focus();
    const selected = await page.evaluate(() => getSelection().toString());
    check("focus selects the key", selected.trim() === shown);

    await page.mouse.click(5, 5);
    page.asked = 0;
    await page.evaluate(() => location.reload());
    await settle(page);
    check("a reload with the key on screen asks", page.asked === 1 && await secret(page) === shown, `${page.asked}`);

    await page.evaluate(() => history.back());
    await settle(page);
    const held = await page.locator(".key-secret-held[role=alert]").count();
    check("going back with the key on screen is held", held === 1 && await secret(page) === shown);

    await button(page, "Copy").focus();
    await key.focus();
    await page.keyboard.press("Control+c");
    await settle(page);
    check("a copy by hand counts", await button(page, "I have stored it").isEnabled());

    await store(page);
    page.asked = 0;
    await page.reload();
    check("a reload after it was stored doesn't ask", page.asked === 0);
    await page.close();
}

// The browser is gone before the server could show it that the change runs
async function gone(browser) {
    const page = await open(browser);
    const name = `${run} gone`;
    await openIssue(page, name);
    await quickly(page, ["Issue key"]);
    await page.waitForTimeout(delay / 2);
    lost = true;
    await page.waitForTimeout(6 * delay);
    await page.close();
    lost = false;

    const after = await open(browser);
    const rows = await after.getByText(name, { exact: true }).count();
    check("no key is made for a page that is gone", rows === 0);
    await after.close();
}

async function brokenLine(browser) {
    const page = await open(browser);
    const name = `${run} line`;
    await openIssue(page, name);
    await quickly(page, ["Issue key"]);
    await page.waitForTimeout(delay + 30);
    sockets.forEach(socket => socket.destroy());

    // Either the key shows or none was made and the dialog says so
    const told = page.locator(".key-secret-value, dialog .key-failure");
    await told.waitFor({ timeout: 25000 });
    const shown = await page.locator(".key-secret-value").count();
    await settle(page);
    const made = await page.locator("tbody").getByText(name, { exact: true }).count();
    check(`a line that breaks off and comes back, ${shown ? "the key shows" : "no key was made"}`, shown === made);
    await page.close();
}

async function main() {
    await new Promise(resolve => proxy.listen(port + 1, "127.0.0.1", resolve));
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH || "/opt/pw-browsers/chromium" });

    // Side by side, as each has a key and a page of its own
    const all = ["Issue", "Rotate"].flatMap(action =>
        Object.entries(tricks).map(([title, act], at) => () => trick(browser, action, title, act, at)));
    all.push(() => leaving(browser));
    const work = async () => {
        while (all.length) {
            const next = all.shift();
            await next().catch(error => check("a step", false, error.message.split("\n")[0]));
        }
    };
    await Promise.all([1, 2, 3, 4, 5].map(work));

    // Last and alone, since they cut every line
    await gone(browser);
    await brokenLine(browser);

    await browser.close();
    proxy.close();
    console.log(failed ? `${failed} failed` : "no key was lost");
    process.exit(failed ? 1 : 0);
}

main().catch(error => { console.error(error.message); process.exit(1); });
