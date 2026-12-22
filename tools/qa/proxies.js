// The proxies page while somebody else changes it: where the focus goes when its row moves or leaves, End in a row's
// menu, a proxy changed under the open sheet over a slow line, and no password of an import in what the server sends.
//   NODE_PATH=$(npm root -g) node tools/qa/proxies.js [appPort] [oneWayDelayMs]
// The first person's browser goes through a TCP proxy on appPort + 1 that delays each way. It imports 60 made-up
// proxies, whose names no other run has, and leaves them there. Until D125 is done, the check "leaves the row where it is (D125)" fails.
const net = require("net");
const { chromium } = require("playwright");

const port = Number(process.argv[2] || 5080);
const delay = Number(process.argv[3] || 150);
const run = `q${Date.now().toString(36)}`;
const secret = `fake-word-${run}`;
const nameOf = number => `${run}-${String(number).padStart(2, "0")}.example:8080`;
let failed = 0;
const say = (name, ok, detail = "") => {
    failed += ok ? 0 : 1;
    console.log(ok ? "ok  " : "FAIL", name, detail);
};

const forward = (from, to) => {
    from.on("data", chunk => setTimeout(() => to.writable && to.write(chunk), delay));
    from.on("end", () => setTimeout(() => to.end(), delay));
    from.on("error", () => to.destroy());
};
const line = net.createServer(client => {
    const server = net.connect(port, "127.0.0.1");
    forward(client, server);
    forward(server, client);
});

const dialog = page => page.locator("dialog[open]");
const within = (page, name) => dialog(page).getByRole("button", { name, exact: true });
const rowOf = (page, name) => page.locator("tbody tr", { has: page.getByRole("button", { name, exact: true }) });
const nameButton = (page, name) => page.locator("button.proxy-open").filter({ hasText: new RegExp(`^\\s*${name}\\s*$`) });
const gone = page => dialog(page).waitFor({ state: "detached", timeout: 8000 }).then(() => true, () => false);
const focused = page => page.evaluate(() => ({
    text: document.activeElement?.textContent.trim().slice(0, 60),
    isBody: document.activeElement === document.body,
    isSeen: (box => box && box.top >= 0 && box.bottom <= innerHeight)(document.activeElement?.getBoundingClientRect()),
}));

async function open(browser, at, watched) {
    const page = await (await browser.newContext({ viewport: { width: 1280, height: 800 } })).newPage();
    page.setDefaultTimeout(8000);
    page.on("console", message => message.type() === "error" && watched.errors.push(message.text()));
    page.on("pageerror", error => watched.errors.push(error.message));
    page.on("websocket", socket => socket.on("framereceived", frame => watched.frames.push(String(frame.payload))));
    await page.goto(`http://127.0.0.1:${at}/proxies?q=${run}`);
    await page.waitForSelector(".proxy-filters, .empty-state");
    return page;
}

async function importAll(page) {
    const lines = Array.from({ length: 60 }, (_, number) => `${nameOf(number + 1)}:anna:${secret}`);
    await page.getByRole("button", { name: "Import", exact: true }).click();
    await page.locator("#proxy-list").fill(lines.join("\n"));
    await within(page, "Preview").click();
    await within(page, "Import 60 proxies").click();
    await gone(page);
}

async function edit(page, name, field, value) {
    await nameButton(page, name).click();
    await dialog(page).getByLabel(field, { exact: true }).fill(value);
    await within(page, "Save").click();
    return gone(page);
}

async function remove(page, name) {
    await rowOf(page, name).getByRole("button", { name: `Actions for ${name}` }).click();
    await page.locator("[role=menuitem]:visible", { hasText: "Remove" }).click();
    await within(page, "Remove proxy").click();
    return gone(page);
}

async function closedPreview(page) {
    await page.getByRole("button", { name: "Import", exact: true }).click();
    await page.locator("#proxy-list").fill(`${nameOf(99)}:anna:${secret}`);
    await within(page, "Preview").click({ noWaitAfter: true });
    await page.keyboard.press("Escape");
    await gone(page);
    await page.getByRole("button", { name: "Import", exact: true }).click();
    await page.locator("#proxy-list").waitFor();
    await page.waitForTimeout(6 * delay);
    say("a closed import leaves nothing to the next one",
        await page.locator(".proxy-preview").count() === 0 && await page.locator("#proxy-list").inputValue() === "");
    await page.keyboard.press("Escape");
    await gone(page);
}

async function rows(slow, fast) {
    await nameButton(slow, nameOf(5)).focus();
    await edit(fast, nameOf(5), "Name", `${run}-07-moved`);
    await nameButton(slow, `${run}-07-moved`).waitFor();
    await slow.waitForTimeout(4 * delay);
    const moved = await focused(slow);
    say("a moved row takes the focus along", moved.text === `${run}-07-moved` && moved.isSeen, JSON.stringify(moved));

    await nameButton(slow, nameOf(10)).focus();
    await remove(fast, nameOf(10));
    await nameButton(slow, nameOf(10)).waitFor({ state: "detached" });
    await slow.waitForTimeout(4 * delay);
    const left = await focused(slow);
    say("a removed row leaves it in the table", !left.isBody && left.isSeen, JSON.stringify(left));
}

async function menu(slow, errors) {
    const box = slow.locator(".proxy-table .data-table-scroll, .proxy-table [data-scroll], .proxy-table > *").first();
    const trigger = rowOf(slow, nameOf(12)).getByRole("button", { name: `Actions for ${nameOf(12)}` });
    await trigger.click();
    // Every script a menu loads has to be here first; what a key does before that is the last check
    await slow.waitForTimeout(16 * delay);
    const top = await box.evaluate(element => element.scrollTop);
    await slow.keyboard.press("End");
    await slow.waitForTimeout(4 * delay);
    const last = await focused(slow);
    say("End in a row's menu goes to its last entry", last.text === "Remove", JSON.stringify(last));
    say("and leaves the table where it is", await box.evaluate(element => element.scrollTop) === top);
    await slow.keyboard.press("Escape");
    await slow.waitForTimeout(4 * delay);

    // D125, a matter of DropdownMenu: the table scrolls the row away under the key, and its entry gets the focus
    const before = errors.length;
    await trigger.focus();
    await slow.keyboard.press("Enter");
    await slow.keyboard.press("End");
    await slow.waitForTimeout(10 * delay);
    const news = errors.splice(before);
    say("End right after Enter focuses nothing that is gone (D125)", news.length === 0, news[0]?.split("\n")[0]);
    say("and leaves the row where it is (D125)", await trigger.count() === 1);
}

async function conflict(slow, fast) {
    const name = nameOf(3);
    const host = () => dialog(slow).getByLabel(/^Host/);
    await nameButton(slow, name).click();
    await dialog(slow).getByLabel("Note", { exact: true }).fill("Mine");
    await slow.waitForTimeout(4 * delay);
    await edit(fast, name, "Country", "AT");
    // Clicked twice as the news is on its way to this browser
    await within(slow, "Save").dblclick({ noWaitAfter: true });
    await slow.waitForTimeout(8 * delay);
    const notice = slow.locator(".proxy-notice");
    say("a save that crossed a change says what changed", /Country: AT/.test(await notice.innerText()));
    say("with the focus on it", await notice.evaluate(element => element === document.activeElement));
    say("and keeps the input", await dialog(slow).getByLabel("Note", { exact: true }).inputValue() === "Mine"
        && (await host().inputValue()).startsWith(`${run}-03`));
    say("and a field nobody touched follows", await dialog(slow).getByLabel("Country", { exact: true }).inputValue() === "AT");
    await within(slow, "Save over it").click();
    say("saving over it on purpose works", await gone(slow));
}

(async () => {
    await new Promise(done => line.listen(port + 1, "127.0.0.1", done));
    const browser = await chromium.launch();
    const watched = { errors: [], frames: [] };
    const fast = await open(browser, port, watched);
    await importAll(fast);
    const slow = await open(browser, port + 1, watched);
    await nameButton(slow, nameOf(1)).waitFor();
    await slow.waitForTimeout(6 * delay);

    await closedPreview(slow);
    await rows(slow, fast);
    await conflict(slow, fast);
    await menu(slow, watched.errors);

    say("no password in what the server sent", watched.frames.every(frame => !frame.includes(secret)),
        `${watched.frames.length} messages`);
    say("nothing in the console", watched.errors.length === 0, watched.errors.slice(0, 2).join(" | "));
    await browser.close();
    line.close();
    process.exit(failed ? 1 : 0);
})().catch(error => { console.error("FAIL", error.message.split("\n").slice(0, 4).join(" ")); process.exit(1); });
