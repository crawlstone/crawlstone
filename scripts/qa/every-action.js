// Presses the actions of every page the ways that go wrong: a double click, two clicks within one round trip, a held
// Enter, Escape while the action runs, and leaving by a link or the way back while it runs. What really happened is
// counted from outside: rows and events in the database, requests at a site and a proxy the script serves, copies in
// the browser. Fails when an action ran twice or not at all, when something else on the page took the second press,
// when somebody who left is led back, when a new secret didn't show, and when an error was logged or a circuit ended.
//   FETCH_ALLOWED_PRIVATE_HOSTS_0=127.0.0.1:<appPort+2>
//   PROXIES_ALLOWED_PRIVATE_HOSTS_0=127.0.0.1:<appPort+2>
//     [HTTPS_PROXY= https_proxy= in the cloud VM] scripts/qa/serve.sh <appPort> <database>
//   NODE_PATH=$(npm root -g) [APP_LOG=<the app's log>] node scripts/qa/every-action.js [appPort] [database] [oneWayDelayMs] [words]
// Without a delay it runs 0 and 300 ms, through a TCP proxy on appPort + 1. With words it runs only the actions whose
// page and name have them ("Proxies: Remove"). It reads the database with psql as serve.sh reaches it, works on
// proxies, keys and jobs it made, and leaves them there. A new page or action is one entry of `actions`.
const http = require("http");
const { execFile } = require("child_process");
const { promisify } = require("util");
const { chromium } = require("playwright");
const {
    slowLine, checks, watchedPage, settle, doubleClick, clickTogether, holdEnter, appLog
} = require("./presses.js");

const port = Number(process.argv[2] || 5080);
const database = process.argv[3] || "crawlstone";
const delays = process.argv[4] ? [Number(process.argv[4])] : [0, 300];
const words = process.argv[5] || "";
const base = `http://127.0.0.1:${port}`;
const site = `127.0.0.1:${port + 2}`;
const run = `ea${Date.now().toString(36)}`;
const all = checks();
let line;

const button = (scope, name) => scope.getByRole("button", { name, exact: true });
const dialog = page => page.locator("dialog[open]");
const within = (page, name) => button(dialog(page), name);
const setting = (page, name) => page.locator(`[data-section='${name}']`);

async function sql(query) {
    const { stdout } = await promisify(execFile)(
        "psql", ["-h", "127.0.0.1", "-U", "crawlstone", "-d", database, "-Atc", query],
        { env: { ...process.env, PGPASSWORD: "crawlstone" } });
    return stdout.trim();
}
const rows = async (table, where) => Number(await sql(`select count(*) from ${table} where ${where}`));
const audited = action => rows("mt_doc_auditentry", `data->>'Action' = '${action}'`);
const events = (type, stream) => rows("mt_events", `type = '${type}' and stream_id = '${stream}'`);
const lastFour = name => sql(`select data->>'LastFour' from mt_doc_apikey where data->>'Name' = '${name}'`);

// The site that is scraped and crawled, and the proxy that is tested
const asked = {};
const note = key => asked[key] = (asked[key] ?? 0) + 1;
const server = http.createServer((request, response) => {
    if (request.url === "/robots.txt") return response.writeHead(404).end();

    note(request.url);
    setTimeout(() => response.writeHead(200, { "content-type": "text/html" }).end(
        `<!doctype html><title>Wood</title><main><h1>Wood</h1><p>${"Holz aus dem Pinzgau, in Brettern. ".repeat(20)}</p>
         <a href="${request.url}/1">One</a> <a href="${request.url}/2">Two</a></main>`),
    request.url.includes("cancel-a-scrape") ? 8000 : 1000);
});
server.on("connect", (request, socket) => {
    const [user] = Buffer.from((request.headers["proxy-authorization"] ?? "").split(" ")[1] ?? "", "base64")
        .toString().split(":");
    note(user);
    socket.on("error", () => {});
    setTimeout(() => socket.end("HTTP/1.1 502 Bad Gateway\r\nContent-Length: 0\r\n\r\n"), 300);
});

// What the actions work on, by the name of the case
const jobs = {};
const keys = {};

const entry = (page, name) => page.getByRole("menuitem", { name, exact: true });
// Somebody else's change can move the row under a menu, which closes it
async function openMenu(page, name) {
    for (let tries = 0; tries < 5; tries++) {
        await button(page, `Actions for ${name}`).click();
        const isOpen = await page.getByRole("menuitem").first().waitFor({ timeout: 3000 }).then(() => true, () => false);
        if (isOpen) return;
    }
    throw new Error(`The menu of ${name} didn't open.`);
}
async function choose(page, name, item) {
    for (let tries = 0; tries < 3; tries++) {
        await openMenu(page, name);
        if (await entry(page, item).click({ timeout: 3000 }).then(() => true, () => false)) return;
    }
    throw new Error(`"${item}" of ${name} couldn't be chosen.`);
}
const proxyMenu = item => ({
    page: "Proxies", needs: "proxy", path: name => `/proxies?q=${name}`,
    open: (page, name) => openMenu(page, `${name}.example:8080`), press: page => entry(page, item)
});
// A change under way keeps the page, so nobody loses what it brings
const keyDialog = (item, fill = () => {}) => ({
    page: "API keys", needs: "key", path: () => "/api-keys", dismiss: "Cancel", holds: true,
    open: async (page, name) => {
        await choose(page, name, item);
        await fill(page, name);
    },
    press: page => within(page, item)
});
const oneOf = pathname => ({ ways: ["double", "together", "held"], count: (name, page) => isAt(page, pathname(name)) });
const isAt = (page, pathname) => Number(new URL(page.url()).pathname === pathname);
const opens = { shows: true, count: (name, page) => dialog(page).count() };

// Each action: where its control is, what has to be done before the press, the control, and how often the action has
// happened. `needs` something of its own per press; `shows` leaves a dialog open on purpose; `secret` is seen once.
const actions = [
    {
        page: "Activity", action: "Open a failure", path: () => "/", ...oneOf(() => "/request-log"),
        press: page => page.locator("main a[href*='outcome=failed']").first()
    },
    {
        page: "Requests", action: "Open one", path: () => "/request-log?range=all", ...opens,
        press: page => page.locator("main [data-row-action]").nth(1)
    },
    {
        page: "Requests", action: "Copy its ID", path: () => "/request-log?range=all", keepsDialog: true,
        open: async page => {
            await page.locator("main [data-row-action]").nth(1).click();
            await within(page, "More actions").click();
        },
        press: page => entry(page, "Copy request ID"), count: (name, page) => page.evaluate(() => window.copies)
    },
    {
        page: "Requests", action: "Clear filters", path: () => "/request-log?outcome=failed", ...oneOf(() => "/request-log"),
        press: page => button(page, "Clear filters").first(),
        count: (name, page) => Number(!page.url().includes("outcome="))
    },
    {
        page: "Jobs", action: "Open one", path: () => "/jobs?status=completed", ways: ["double", "together", "held"],
        press: page => page.locator("main [data-row-action]").first(),
        count: (name, page) => Number(/^\/jobs\/[-0-9a-f]{36}$/.test(new URL(page.url()).pathname))
    },
    {
        page: "A job", action: "Ask to cancel", needs: "job", path: name => `/jobs/${jobs[name]}`, ...opens,
        press: page => button(page, "Cancel job")
    },
    {
        page: "A job", action: "Cancel", needs: "job", path: name => `/jobs/${jobs[name]}`,
        open: page => button(page, "Cancel job").click(), press: page => within(page, "Cancel job"), dismiss: "Keep running",
        count: name => events("job_cancelled", jobs[name])
    },
    {
        page: "A job", action: "Run again", needs: "batch", path: name => `/jobs/${jobs[name]}`,
        open: page => button(page, "Run again").click(), press: page => within(page, "Run again"), dismiss: "Not now",
        // The first one is the script's own
        count: async name => Number(await sql(`select count(distinct data->>'JobId') - 1 from mt_doc_jobpage
            where data->>'Url' = 'http://${site}/${name}'`))
    },
    {
        page: "A job", action: "Open a page", path: () => "/jobs/00000039-0521-4001-8000-000000000001", ...opens,
        press: page => page.locator("main [data-row-action]").first()
    },
    {
        page: "Playground", action: "Scrape", path: name => `/playground?url=${encodeURIComponent(`http://${site}/${name}`)}&fresh=true`,
        press: page => button(page, "Scrape"), count: name => asked[`/${name}`] ?? 0
    },
    {
        page: "Playground", action: "Start a crawl",
        path: name => `/playground?tab=crawl&limit=1&url=${encodeURIComponent(`http://${site}/${name}`)}`,
        press: page => button(page, "Start crawl"),
        count: name => rows("mt_doc_job", `data->>'Url' = 'http://${site}/${name}'`)
    },
    {
        page: "Playground", action: "Search", path: name => `/playground?tab=search&q=${name}`,
        press: page => button(page, "Search"), count: name => rows("mt_doc_requestrecord", `data->>'Target' = '${name}'`)
    },
    {
        page: "Playground", action: "Cancel a scrape", ways: ["double", "together", "held"],
        path: name => `/playground?url=${encodeURIComponent(`http://${site}/${name}`)}&fresh=true`,
        open: page => button(page, "Scrape").click(), press: page => button(page, "Cancel"),
        // One run, cancelled, and no other one that a second press started
        count: async (name, page) => await page.locator(".outcome-cancelled").count() * (asked[`/${name}`] ?? 1)
    },
    {
        page: "Proxies", action: "Add", path: () => "/proxies",
        open: async (page, name) => {
            await button(page, "Add proxy").click();
            await dialog(page).getByLabel(/^Host/).fill(`${name}.example`);
            await dialog(page).getByLabel(/^Port/).fill("8080");
        },
        press: page => within(page, "Add proxy"), count: name => audited(`added the proxy ${name}.example:8080`)
    },
    {
        page: "Proxies", action: "Import", path: () => "/proxies",
        open: async (page, name) => {
            await button(page, "Import").click();
            await page.locator("#proxy-list").fill(`${name}.example:8080`);
            await within(page, "Preview").click();
        },
        press: page => within(page, "Import 1 proxy"), count: name => audited(`added the proxy ${name}.example:8080`)
    },
    {
        page: "Proxies", action: "Save", needs: "proxy", path: name => `/proxies?q=${name}`,
        open: async (page, name) => {
            await button(page, `${name}.example:8080`).click();
            await dialog(page).getByLabel("Note", { exact: true }).fill("Mine");
        },
        press: page => within(page, "Save"), count: name => audited(`changed the proxy ${name}.example:8080`)
    },
    {
        // What somebody else changed is shown first, and only a press after that goes over it
        page: "Proxies", action: "Save over a change", needs: "proxy", path: name => `/proxies?q=${name}`,
        ways: ["double", "together", "held"], times: [0], keepsDialog: true, shared: true,
        open: async (page, name) => {
            await button(page, `${name}.example:8080`).click();
            await dialog(page).getByLabel("Note", { exact: true }).fill("Mine");
            await goTo(elsewhere, `/proxies?q=${name}`);
            await button(elsewhere, `${name}.example:8080`).click();
            await dialog(elsewhere).getByLabel("Country", { exact: true }).fill("AT");
            await within(elsewhere, "Save").click();
            await dialog(elsewhere).waitFor({ state: "detached" });
            await dialog(page).getByText("Country: AT").waitFor();
        },
        press: page => within(page, "Save"), count: name => audited(`changed the proxy ${name}.example:8080`),
        after: async (page, name, count) => {
            await within(page, "Save over it").click();
            await dialog(page).waitFor({ state: "detached" });
            return await count() === 1;
        }
    },
    {
        ...proxyMenu("Disable"), action: "Disable",
        // Enabled again by the second press would count as two
        count: async name => await audited(`disabled the proxy ${name}.example:8080`)
            + await audited(`enabled the proxy ${name}.example:8080`)
    },
    {
        // One for all ways, since only one address of a proxy is there to be asked
        ...proxyMenu("Test"), action: "Test", needs: null, shared: true, path: () => `/proxies?q=${run}-tested`,
        open: page => openMenu(page, `${run}-tested`), count: () => asked[run] ?? 0
    },
    { ...proxyMenu("Remove"), action: "Ask to remove", ...opens },
    {
        ...proxyMenu("Remove"), action: "Remove",
        open: (page, name) => choose(page, `${name}.example:8080`, "Remove"), dismiss: "Cancel",
        press: page => within(page, "Remove proxy"), count: name => audited(`removed the proxy ${name}.example:8080`)
    },
    {
        page: "Audit", action: "Show older", path: () => "/audit-log", ways: ["double", "together", "held", "escape"],
        press: page => button(page, "Show older"),
        count: async (name, page) => Math.ceil(await page.locator("main ol > li").count() / 50) - 1
    },
    {
        page: "API keys", action: "Issue", path: () => "/api-keys", secret: lastFour, dismiss: "Cancel", holds: true,
        open: async (page, name) => {
            await button(page, "Issue key").click();
            await dialog(page).getByRole("textbox").first().fill(name);
        },
        press: page => within(page, "Issue key"), count: name => audited(`issued the key ${name}`)
    },
    {
        ...keyDialog("Rename", (page, name) => dialog(page).getByRole("textbox").fill(`${name} new`)), action: "Rename",
        press: page => within(page, "Rename key"), count: name => events("api_key_renamed", keys[name])
    },
    {
        ...keyDialog("Change limit", page => dialog(page).getByRole("textbox").fill("77")), action: "Change limit",
        count: name => events("api_key_limit_changed", keys[name])
    },
    { ...keyDialog("Rotate key"), action: "Rotate", secret: lastFour, count: name => events("api_key_rotated", keys[name]) },
    { ...keyDialog("Revoke key"), action: "Revoke", count: name => events("api_key_revoked", keys[name]) },
    {
        page: "Settings", shared: true, action: "Save", path: () => "/settings/language-model",
        open: page => setting(page, "Llm").getByLabel("Model").fill(`model-${++values}`),
        press: page => button(setting(page, "Llm"), "Save"),
        count: () => audited("changed Language model › Model")
    },
    {
        page: "Settings", shared: true, action: "Reset", path: () => "/settings/language-model", dismiss: "Cancel",
        open: async page => {
            const form = setting(page, "Llm");
            await form.getByLabel("Model").fill(`model-${++values}`);
            await button(form, "Save").click();
            await button(form, "Use the configuration").click();
        },
        press: page => within(page, "Use the configuration"), count: () => audited("reset Language model › Model")
    },
    {
        page: "Settings", shared: true, action: "Rotate the signing secret", path: () => "/settings/webhooks", dismiss: "Cancel", holds: true,
        // Its end isn't kept anywhere, so the dialog showing one has to do
        secret: () => "",
        open: page => page.locator(".secret-line").getByRole("button", { name: "Rotate secret" }).click(),
        press: page => within(page, "Rotate secret"), count: () => audited("changed Webhooks › Signing secret")
    }
];
let values = 0;
// Somebody else's browser, on a fast line
let elsewhere;

const once = [1];
const atMostOnce = [0, 1];
const ways = {
    double: { title: "a double click", times: once, act: doubleClick },
    together: { title: "two clicks within a round trip", times: once, act: (page, press) => clickTogether(page, press, press) },
    held: {
        title: "a held Enter", times: once,
        act: async (page, press) => {
            await focusOn(page, press);
            await holdEnter(page, 600);
        }
    },
    escape: {
        title: "Escape while it runs", times: once,
        act: async (page, press) => {
            await clickTogether(page, press);
            await page.waitForTimeout(line.delay + 20);
            await page.keyboard.press("Escape");
            await page.keyboard.press("Escape");
        }
    },
    answered: {
        title: "the other button right before", times: [0], needsDismiss: true,
        act: (page, press, dismiss) => clickTogether(page, dismiss, press)
    },
    dismissed: {
        title: "the other button right after", times: once, needsDismiss: true,
        act: (page, press, dismiss) => clickTogether(page, press, dismiss)
    },
    // By a script, since a dialog keeps the mouse from the sidebar; the browser follows the link at once
    leave: {
        title: "a link while it runs", times: atMostOnce, leads: page => linkOf(page),
        act: (page, press) => clickTogether(page, press, page.locator(`a[href$='${linkOf(page)}']`).first())
    },
    back: {
        title: "the way back while it runs", times: atMostOnce, leads: () => "/",
        act: async (page, press) => page.evaluate(element => {
            element.click();
            history.back();
        }, await press.elementHandle())
    }
};
// The server knows the entry of a menu that has the keyboard, so the arrows go there
async function focusOn(page, press) {
    if (await press.getAttribute("role") !== "menuitem") return press.focus();

    for (let tries = 0; tries < 8; tries++) {
        if (await press.evaluate(element => element === document.activeElement)) return;
        await page.keyboard.press("ArrowDown");
        await page.waitForTimeout(2 * line.delay + 80);
    }
}
const linkOf = page => page.url().includes("/audit-log") ? "/jobs" : "/audit-log";
const waysOf = action => action.ways ?? Object.keys(ways).filter(way => action.dismiss || !ways[way].needsDismiss);
const slugOf = ({ page, action }) => `${page}-${action}`.toLowerCase().replace(/\W+/g, "-");
const nameOf = (action, way, delay) => `${run}-${slugOf(action)}-${way}-${delay}`;

// By way of the start page, so that nothing of the last way is left and the way back leads there
async function goTo(page, path) {
    const start = page.getByRole("heading", { name: "Activity", level: 1 });
    await page.evaluate(() => Blazor.navigateTo("/"));
    await start.waitFor();
    if (path === "/") return;

    await page.evaluate(path => Blazor.navigateTo(path), path);
    await start.waitFor({ state: "detached" });
}

async function eventually(page, holds) {
    const end = performance.now() + 10000;
    while (!await holds() && performance.now() < end) await page.waitForTimeout(100);
}

async function store(page) {
    await within(page, "Copy").click();
    await within(page, "I have stored it").click();
    await dialog(page).waitFor({ state: "detached" });
}

// A dialog that was only opened is gone with the page, and Escape may have closed it
function timesOf(action, key) {
    if (action.times) return action.times;
    if (!action.shows) return ways[key].times;
    if (ways[key].leads) return [0];
    return key === "escape" ? atMostOnce : once;
}

async function tryWay(page, action, key) {
    const way = ways[key];
    const name = nameOf(action, key, line.delay);
    const title = `${line.delay} ms, ${action.page}: ${action.action}, ${way.title}`;
    const { problems } = page;
    problems.length = 0;

    await goTo(page, action.path(name));
    if (action.open) await action.open(page, name);
    const press = action.press(page, name);
    await press.waitFor();
    // What the page still has on its way: its scripts, its focus and the list's first look at what is new
    await page.waitForTimeout(2 * line.delay + 100);
    const before = await action.count(name, page);
    const target = way.leads?.(page);
    const dismiss = way.needsDismiss
        && (typeof action.dismiss === "string" ? within(page, action.dismiss) : action.dismiss(page));

    await way.act(page, press, dismiss);
    // The first use of a control loads its scripts, which takes some round trips; a second run comes right after the first
    const happened = async () => await action.count(name, page) - before > 0;
    if (Math.min(...timesOf(action, key)) > 0) await eventually(page, happened);
    await settle(page, line);

    const times = await action.count(name, page) - before;
    all.check(title, timesOf(action, key).includes(times), `ran ${times} times`);

    if (action.secret && times > 0) {
        const shown = await dialog(page).getByText(/^\S{24,}$/).first().textContent({ timeout: 5000 }).catch(() => "");
        const inForce = await action.secret(name);
        all.check(`${title}: its secret is on screen`, shown.trim() !== "" && shown.trim().endsWith(inForce), `in force …${inForce}`);
        await store(page);
    } else if (target) {
        const { pathname } = new URL(page.url());
        const isHeld = action.holds && pathname === action.path(name);
        all.check(`${title}: ends there`, pathname === target || isHeld, `at ${pathname}`);
    } else if (!action.shows && !action.keepsDialog) {
        const open = await dialog(page).count();
        all.check(`${title}: leaves no dialog`, open === 0, `${open} open`);
    }

    if (action.after)
        all.check(`${title}: then a press on purpose`, await action.after(page, name, async () => await action.count(name, page) - before));

    const ended = await page.locator("#blazor-error-ui").isVisible();
    all.check(`${title}: no error and the circuit lives`, !ended && problems.length === 0, problems.join(" | "));
}

async function openPage(browser, url) {
    const page = await watchedPage(await browser.newContext());
    page.setDefaultTimeout(30000);
    // Counted, and never refused, whatever has the focus of the machine
    await page.addInitScript(() => {
        window.copies = 0;
        navigator.clipboard.writeText = () => Promise.resolve(window.copies++);
    });
    await page.goto(url);
    await page.locator("h1").first().waitFor();
    await settle(page, line);
    return page;
}

// The ways of an action in turn, each half in a browser of its own; what all of them share stays in one
const tasksOf = action => {
    const own = waysOf(action);
    const half = action.shared ? own.length : Math.ceil(own.length / 2);
    return [own.slice(0, half), own.slice(half)].filter(ways => ways.length).map(ways => ({ action, ways }));
};

async function tryAction(browser, { action, ways: turns }) {
    let page;
    for (const way of turns) {
        try {
            page ??= await openPage(browser, line.url);
            await tryWay(page, action, way);
        } catch (error) {
            const [reason] = error.message.split("\n");
            all.check(`${line.delay} ms, ${action.page}: ${action.action}, ${ways[way].title}`, false, reason);
            await page?.context().close();
            page = null;
        }
    }
    await page?.context().close();
}

async function issueKey(page, name) {
    await goTo(page, "/api-keys");
    await button(page, "Issue key").click();
    await dialog(page).getByRole("textbox").first().fill(name);
    await within(page, "Issue key").click();
    const secret = await page.locator(".key-secret-value").textContent();
    await store(page);
    keys[name] = await sql(`select id from mt_doc_apikey where data->>'Name' = '${name}'`);
    if (!keys[name]) throw new Error(`The app works on another database than ${database}.`);
    return secret.trim();
}

async function importProxies(page, lines) {
    if (!lines.length) return;
    await goTo(page, "/proxies");
    await button(page, "Import").click();
    await page.locator("#proxy-list").fill(lines.join("\n"));
    await within(page, "Preview").click();
    await dialog(page).getByRole("button", { name: /^Import \d/ }).click();
    await dialog(page).waitFor({ state: "detached" });
}

// By hand, for a name of its own; its first test comes by itself
async function addTestedProxy(page) {
    await goTo(page, "/proxies");
    await button(page, "Add proxy").click();
    const [host, own] = site.split(":");
    const fields = { "Host": host, "Port": own, "User": run, "Password": "made-up", "Name": `${run}-tested` };
    for (const [label, text] of Object.entries(fields)) await dialog(page).getByLabel(new RegExp(`^${label}`)).fill(text);
    await within(page, "Add proxy").click();
    await dialog(page).waitFor({ state: "detached" });
    for (let tries = 0; tries < 40 && !asked[run]; tries++) await page.waitForTimeout(250);
    await page.waitForTimeout(1500);
}

async function removeTestedProxy(page) {
    await goTo(page, `/proxies?q=${run}-tested`);
    await choose(page, `${run}-tested`, "Remove");
    await within(page, "Remove proxy").click();
    await dialog(page).waitFor({ state: "detached" });
}

async function startJob(secret, path, body) {
    const answer = await fetch(`${base}/api/v1/${path}`, {
        method: "POST",
        headers: { authorization: `Bearer ${secret}`, "content-type": "application/json" },
        body: JSON.stringify(body)
    });
    if (!answer.ok) throw new Error(`${path}: ${answer.status} ${await answer.text()}`);
    return (await answer.json()).id;
}

// What the presses need, made on a fast line
async function prepare(browser, chosen) {
    const needed = kind => delays.flatMap(delay => chosen
        .filter(action => action.needs === kind)
        .flatMap(action => waysOf(action).map(way => nameOf(action, way, delay))));
    const pages = await Promise.all([1, 2, 3, 4, 5].map(() => openPage(browser, base)));
    const names = needed("key");
    const secret = await issueKey(pages[0], run);
    await Promise.all(pages.map(async page => {
        while (names.length) await issueKey(page, names.shift());
    }));

    // Its pages wait a minute each, so it still runs when its turn comes
    for (const name of needed("job"))
        jobs[name] = await startJob(secret, "crawls", { url: `http://${site}/${name}`, delayMs: 60000, concurrency: 1 });
    for (const name of needed("batch"))
        jobs[name] = await startJob(secret, "batches", { urls: [`http://${site}/${name}`] });

    await importProxies(pages[0], needed("proxy").map(name => `${name}.example:8080`));
    if (chosen.some(action => action.action === "Test")) await addTestedProxy(pages[0]);
    const isOver = async () => await rows("mt_doc_job", `id in (${needed("batch").map(name => `'${jobs[name]}'`)}) and data->>'Status' = '0'`) === 0;
    for (let tries = 0; needed("batch").length && tries < 60 && !await isOver(); tries++) await pages[0].waitForTimeout(500);
    [elsewhere] = pages;
    await Promise.all(pages.slice(1).map(page => page.context().close()));

    return async () => {
        if (chosen.some(action => action.action === "Test")) await removeTestedProxy(elsewhere);
        for (const name of needed("job"))
            await fetch(`${base}/api/v1/jobs/${jobs[name]}`, { method: "DELETE", headers: { authorization: `Bearer ${secret}` } });
    };
}

async function main() {
    const log = appLog();
    const chosen = actions.filter(action => `${action.page}: ${action.action}`.includes(words));
    await new Promise(resolve => server.listen(port + 2, "127.0.0.1", resolve));
    line = await slowLine(port);
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH || "/opt/pw-browsers/chromium" });
    const tidyUp = await prepare(browser, chosen);

    // One delay after the other, so that no two of them turn the same setting. Over a slow line a page mostly waits
    for (line.delay of delays) {
        const left = chosen.flatMap(tasksOf).sort((one, other) => other.ways.length - one.ways.length);
        const work = async () => {
            while (left.length) await tryAction(browser, left.shift());
        };
        await Promise.all(Array.from({ length: line.delay ? 16 : 6 }, work));
    }

    await tidyUp();
    await browser.close();
    line.stop();
    server.close();
    const logged = log.problems();
    if (log.isRead) all.check("the app logged no error", logged.length === 0, logged.slice(0, 3).join(" | "));
    console.log(all.failed ? `${all.failed} failed` : "every action ran once, and nothing broke");
    process.exit(all.failed ? 1 : 0);
}

main().catch(error => { console.error(error); process.exit(1); });
