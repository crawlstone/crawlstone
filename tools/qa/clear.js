// Types into the search field of a list and presses "Clear filters" at every moment after it, on a fast line and a
// slow one. Fails when the old text stays in the field or comes back as a filter, and when a text typed after the
// press gets lost. On every page with filters it clears them and sets another one at once, which must not bring the
// cleared ones back, fills two fields within a round trip, which must both filter, and presses a link right after
// typing, which must neither lead back nor take the page it leads to out of the history. The same for a link pressed
// just as a page opens that writes its address by itself.
//   NODE_PATH=$(npm root -g) node tools/qa/clear.js [appPort] [oneWayDelayMs]
// Without a delay it runs 0, 50, 150 and 300 ms. It delays each way through a TCP proxy on appPort + 1.
const { chromium } = require("playwright");
const { slowLine, checks, openPage, settle, expectHealthy } = require("./presses.js");

const port = Number(process.argv[2] || 5080);
const delays = process.argv[3] ? [Number(process.argv[3])] : [0, 50, 150, 300];
// The pause the field waits for is 300 ms, and each answer takes one round trip
const waits = [0, 120, 280, 320, 450, 700, 1000, 1500];
const all = checks();
let line;

// Another filter shows the button before anything is typed
const filtered = "/request-log?outcome=failed";
const search = page => page.getByLabel("URL or host starts with");
const clear = page => page.getByRole("button", { name: "Clear filters", exact: true }).first();

const typeInto = label => page => page.getByLabel(label, { exact: true }).fill("docs");
// All keys at once: the list opens on the server, which has them in order
const choose = label => async page => {
    await page.getByRole("combobox", { name: label, exact: true }).focus();
    for (const key of ["Enter", "ArrowDown", "Enter"]) await page.keyboard.press(key);
};

// Each page with a filter that is set, the next one set right after the clear, and the query that is left
const pages = [
    { path: "/request-log?outcome=failed&range=all", next: typeInto("Host"), left: /^\?range=all&host=docs$/ },
    { path: "/jobs?status=failed", next: choose("Type"), left: /^\?kind=\w+$/ },
    { path: "/proxies?state=failing", next: typeInto("Name, address or country"), left: /^\?q=docs$/ },
    { path: "/audit-log?range=30d", next: choose("Area"), left: /^\?area=\w+/ }
];

async function clearedForNext(browser, { path, next, left }) {
    const page = await openPage(browser, line, path, clear);
    const box = await clear(page).boundingBox();
    await page.mouse.click(box.x + box.width / 2, box.y + box.height / 2);
    await next(page);
    // The first one after the app's start takes its time; what comes last is looked at after it
    await page.waitForURL(url => left.test(url.search), { timeout: 5000 }).catch(() => {});
    await settle(page, line);
    await settle(page, line);
    const { search: query } = new URL(page.url());
    const title = `${line.delay} ms, ${path}, cleared and filtered again at once`;
    all.check(title, left.test(query), `query "${query}"`);
    await expectHealthy(page, all, title);
    await page.close();
}

async function twoFields(browser) {
    const page = await openPage(browser, line, "/request-log", search);
    await page.getByLabel("Host", { exact: true }).pressSequentially("aa");
    await search(page).click();
    await search(page).pressSequentially("bb");
    await settle(page, line);
    await settle(page, line);
    const { search: query } = new URL(page.url());
    const host = await page.getByLabel("Host", { exact: true }).inputValue();
    const title = `${line.delay} ms, two fields filled one after the other`;
    all.check(title, query === "?host=aa&q=bb" && host === "aa", `query "${query}", host "${host}"`);
    await expectHealthy(page, all, title);
    await page.close();
}

// A link of the sidebar, and what is behind the way back once somebody went on
// Filtered once before, since the first change waits for the script
async function typedAndLeft(browser, path, label, link, [first, more], expected) {
    const page = await openPage(browser, line, path, page => page.getByLabel(label, { exact: true }));
    const field = page.getByLabel(label, { exact: true });
    if (first) {
        await field.pressSequentially(first);
        await settle(page, line);
        await settle(page, line);
    }
    await field.pressSequentially(more);
    await page.locator(`a[href$='${link}']`).first().click();
    await settle(page, line);
    await settle(page, line);
    const title = `${line.delay} ms, ${path}, ${link} pressed right after typing "${first}${more}"`;
    const { pathname, search: query } = new URL(page.url());
    all.check(title, expected.test(pathname + query), page.url());
    await page.goBack();
    await settle(page, line);
    all.check(`${title}, then back`, new URL(page.url()).pathname === path, page.url());
    await expectHealthy(page, all, title);
    await page.close();
}

async function typedInPlayground(browser, wait) {
    const field = page => page.getByLabel("Address", { exact: true });
    const page = await openPage(browser, line, "/playground", field);
    await field(page).pressSequentially("shop.example");
    await page.waitForTimeout(wait);
    await page.locator("a[href$='/jobs']").first().click();
    await page.waitForTimeout(500);
    await settle(page, line);
    await settle(page, line);
    const title = `${line.delay} ms, a link ${wait} ms after typing in the playground`;
    all.check(title, new URL(page.url()).pathname === "/jobs", page.url());
    await expectHealthy(page, all, title);
    await page.close();
}

// Settings names its first section, and the API keys take the word away that opened the dialog
async function leftWhileOpening(browser, path, wait) {
    const page = await openPage(browser, line, "/audit-log", page => page.locator("h1"));
    await page.evaluate(path => Blazor.navigateTo(path), path);
    await page.waitForTimeout(wait);
    // By a script, since a dialog that opens meanwhile covers the link
    await page.evaluate(() => document.querySelector("a[href$='/jobs']").click());
    await settle(page, line);
    await settle(page, line);
    const title = `${line.delay} ms, a link ${wait} ms after ${path}`;
    all.check(title, new URL(page.url()).pathname === "/jobs", page.url());
    await page.goBack();
    await settle(page, line);
    all.check(`${title}, then back`, new URL(page.url()).pathname.startsWith(path.split("?")[0]), page.url());
    await expectHealthy(page, all, title);
    await page.close();
}

// What the command palette asks for; closed and left, it is no more in the way back
async function issueOnce(browser) {
    const page = await openPage(browser, line, "/audit-log", page => page.locator("h1"));
    const dialogs = page.locator("dialog[open]");
    await page.evaluate(() => Blazor.navigateTo("/api-keys?action=issue"));
    await dialogs.waitFor({ timeout: 10000 }).catch(() => {});
    await settle(page, line);
    const opened = await dialogs.count();
    await page.keyboard.press("Escape");
    await settle(page, line);
    await page.locator("a[href$='/jobs']").first().click();
    await settle(page, line);
    await page.goBack();
    await settle(page, line);
    const title = `${line.delay} ms, the dialog an address asks for opens once and not on the way back`;
    all.check(title, opened === 1 && await dialogs.count() === 0 && page.url().endsWith("/api-keys"), page.url());
    await expectHealthy(page, all, title);
    await page.close();
}

const settings = page => page.getByLabel("Search all settings", { exact: true });

// The section opens unfiltered, so the field is empty and takes the same words again
async function otherSection(browser) {
    const page = await openPage(browser, line, "/settings/fetching", settings);
    await settings(page).pressSequentially("retry");
    await page.locator(".settings-nav a[href$='/settings/proxies']").click();
    await settle(page, line);
    await settle(page, line);
    const title = `${line.delay} ms, another section right after typing`;
    const { pathname, search: query } = new URL(page.url());
    const field = await settings(page).inputValue();
    all.check(title, pathname + query === "/settings/proxies" && field === "", `${pathname}${query}, field "${field}"`);
    await settings(page).pressSequentially("retry");
    await settle(page, line);
    await settle(page, line);
    all.check(`${title}, then the same words`, new URL(page.url()).search === "?q=retry", page.url());
    await expectHealthy(page, all, title);
    await page.close();
}

// The second while the first is still on its way
async function twoSearches(browser, pause) {
    const page = await openPage(browser, line, "/settings/webhooks", settings);
    await settings(page).fill("e");
    await settle(page, line);
    await settings(page).fill("se");
    await page.waitForTimeout(pause);
    await settings(page).fill("sec");
    await settle(page, line);
    await settle(page, line);
    const title = `${line.delay} ms, two searches ${pause} ms apart`;
    const { search: query } = new URL(page.url());
    all.check(title, query === "?q=sec" && await settings(page).inputValue() === "sec", `query "${query}"`);
    await expectHealthy(page, all, title);
    await page.close();
}

async function cleared(browser, wait, typedAfter) {
    const page = await openPage(browser, line, filtered, clear);
    await search(page).pressSequentially("shop", { delay: 20 });
    await page.waitForTimeout(wait);
    const box = await clear(page).boundingBox();
    await page.mouse.click(box.x + box.width / 2, box.y + box.height / 2);
    if (typedAfter) {
        // The way from the button to the field; on a fast line the field is empty by then, on a slow one not yet
        await page.waitForTimeout(120);
        await search(page).selectText();
        await page.keyboard.type(typedAfter, { delay: 20 });
    }

    // The answers may take a round trip each: what was typed, the clear, and what was typed after it
    await settle(page, line);
    await settle(page, line);
    const field = await search(page).inputValue();
    const { search: query } = new URL(page.url());
    const title = `${line.delay} ms, cleared ${wait} ms after typing${typedAfter ? ", then typed again" : ""}`;
    all.check(title, field === (typedAfter ?? "") && query === (typedAfter ? `?q=${typedAfter}` : ""), `field "${field}", query "${query}"`);
    await expectHealthy(page, all, title);
    await page.close();
}

async function run() {
    line = await slowLine(port);
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH || "/opt/pw-browsers/chromium" });

    for (line.delay of delays) {
        const work = waits.flatMap(wait => [undefined, "docs"].map(typed => () => cleared(browser, wait, typed)));
        work.push(...pages.map(page => () => clearedForNext(browser, page)));
        work.push(() => twoFields(browser));
        const leaving = [
            ["/request-log", "URL or host starts with"],
            ["/proxies", "Name, address or country"],
            ["/settings/fetching", "Search all settings"]
        ];
        // "e" shows the row of the signing secret too, which may hold a link back
        work.push(...leaving.flatMap(([path, label]) => [["", "shop"], ["e", "c"]].flatMap(typed =>
            [["jobs", /^\/jobs$/], ["audit-log", /^\/audit-log$/]].map(([link, expected]) =>
                () => typedAndLeft(browser, path, label, link, typed, expected)))));
        // The playground writes what is typed into its address 400 ms after the last key
        work.push(...[0, 200, 380, 420, 700].map(wait => () => typedInPlayground(browser, wait)));
        work.push(...["/settings", "/api-keys?action=issue"].flatMap(path =>
            [0, 100, 200, 400].map(wait => () => leftWhileOpening(browser, path, wait))));
        work.push(() => issueOnce(browser));
        work.push(() => otherSection(browser));
        work.push(...[320, 450].map(pause => () => twoSearches(browser, pause)));
        const next = async () => {
            while (work.length) await work.shift()().catch(error => all.check("a step", false, error.message.split("\n")[0]));
        };
        await Promise.all([1, 2, 3, 4, 5, 6].map(next));
    }

    await browser.close();
    line.stop();
    console.log(all.failed ? `${all.failed} failed` : "every clear cleared, and nothing typed after it was lost");
    process.exit(all.failed ? 1 : 0);
}

run().catch(error => { console.error(error.message); process.exit(1); });
