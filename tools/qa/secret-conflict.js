// Two people at the signing secret over a slow line: whoever confirms, saves or keeps a secret that somebody else has
// just replaced is told, and nothing of the other's is lost. It rotates the secret of the database.
//   NODE_PATH=$(npm root -g) node tools/qa/secret-conflict.js [appPort] [oneWayDelayMs]
// The first person's browser goes through a TCP proxy on appPort + 1 that delays each way.
const net = require("net");
const { chromium } = require("playwright");

const port = Number(process.argv[2] || 5080);
const delay = Number(process.argv[3] || 300);
const row = "[data-path='Webhooks:SigningSecret']";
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
const proxy = net.createServer(client => {
    const server = net.connect(port, "127.0.0.1");
    forward(client, server);
    forward(server, client);
});

const button = (page, name) => page.getByRole("button", { name, exact: true });
const open = async (browser, at) => {
    const page = await (await browser.newContext({ viewport: { width: 1024, height: 900 } })).newPage();
    await page.goto(`http://127.0.0.1:${at}/settings/webhooks`);
    await page.waitForSelector(row);
    return page;
};
const ask = async page => {
    await page.locator(row).getByRole("button", { name: "Rotate secret" }).click();
    await page.waitForSelector("dialog[open] .setting-confirm");
};
const rotate = async page => {
    await ask(page);
    await page.locator("dialog[open] .setting-confirm").click();
    const secret = await page.locator(".new-secret-value").textContent();
    return secret;
};
const store = async page => {
    await button(page, "Copy").click();
    await button(page, "I have stored it").click();
    await page.waitForSelector("dialog[open]", { state: "detached" });
};
const warned = page => page.locator(`${row} .setting-elsewhere`).waitFor({ timeout: 6000 }).then(() => true, () => false);

(async () => {
    await new Promise(done => proxy.listen(port + 1, "127.0.0.1", done));
    const browser = await chromium.launch();
    const errors = [];
    const slow = await open(browser, port + 1);
    const fast = await open(browser, port);
    for (const page of [slow, fast]) page.on("console", m => m.type() === "error" && errors.push(m.text()));

    await ask(slow);
    say("the question says who changed it last", /Last changed .* by /.test(await slow.locator("dialog[open]").innerText()));
    await rotate(fast);
    await store(fast);
    await slow.waitForTimeout(3 * delay);
    await slow.locator("dialog[open] .setting-confirm").click();
    say("rotating what somebody rotated under the question is a conflict", await warned(slow));
    say("and shows no secret", await slow.locator(".new-secret-value").count() === 0);

    await slow.reload();
    await slow.waitForSelector(row);
    await slow.locator(row).getByRole("button", { name: /^Replace/ }).click();
    await slow.locator(`${row} input`).fill("a-secret-of-my-own-that-is-long-enough-0123456789");
    await slow.waitForTimeout(4 * delay);
    // Clicked as the other rotation is on its way to this browser
    await rotate(fast);
    await button(slow, "Save").click({ timeout: 1000, noWaitAfter: true });
    say("a save that crossed the news is a conflict", await warned(slow));
    await store(fast);
    await slow.waitForTimeout(4 * delay);
    say("and the input is kept", await button(slow, "Save over it").count() === 1);
    await button(slow, "Save over it").click();
    await slow.waitForTimeout(6 * delay);
    say("saving over it on purpose works", await slow.locator(row).getByText("Saved", { exact: true }).count() === 1);

    await slow.reload();
    await slow.waitForSelector(row);
    await rotate(slow);
    // Until the other page has heard of it, or its own rotation is the conflict
    await fast.waitForTimeout(1500);
    await rotate(fast);
    say("whoever holds a replaced secret is told", await slow.locator(".setting-replaced")
        .waitFor({ timeout: 6000 }).then(() => true, () => false));
    await store(fast);
    await slow.locator("dialog[open]").getByRole("button", { name: "Close", exact: true }).first().click();
    await slow.waitForSelector("dialog[open]", { state: "detached", timeout: 6000 });
    say("and can put it away", true);
    say("nothing in the console", errors.length === 0, errors.slice(0, 2).join(" | "));
    await browser.close();
    proxy.close();
    process.exit(failed ? 1 : 0);
})().catch(error => { console.error("FAIL", error.message.split("\n").slice(0, 3).join(" ")); process.exit(1); });
