// Uses the request log and activity pages over a slow line: keyboard, typing, menus, palette, double clicks.
//   NODE_PATH=$(npm root -g) node tools/qa/s21-use.js [appPort]
// It delays each way by 75 ms through a TCP proxy on appPort + 3.
const net = require("net");
const { chromium } = require("playwright");

const port = Number(process.argv[2] || 5120);
const base = `http://127.0.0.1:${port + 3}`;
const forward = (from, to) => {
    from.on("data", chunk => setTimeout(() => to.writable && to.write(chunk), 75));
    from.on("end", () => setTimeout(() => to.end(), 75));
    from.on("error", () => to.destroy());
};
const proxy = net.createServer(client => {
    const server = net.connect(port, "127.0.0.1");
    forward(client, server);
    forward(server, client);
});

const wait = (page, ms = 900) => page.waitForTimeout(ms);
const active = page => page.evaluate(() => {
    const e = document.activeElement;
    const s = getComputedStyle(e);
    const ring = s.outlineStyle !== "none" && s.outlineWidth !== "0px" || s.boxShadow !== "none";
    const name = (e.getAttribute("aria-label") || e.textContent || e.value || "").trim().replace(/\s+/g, " ");
    return `${e.tagName.toLowerCase()} "${name.slice(0, 30)}"${ring ? "" : " NO RING"}`;
});
async function ready(page, path) {
    await page.goto(base + path);
    await page.waitForLoadState("networkidle");
    await page.waitForSelector("h1");
    await wait(page, 2500);
}
async function press(page, ...keys) {
    for (const key of keys) {
        await page.keyboard.press(key);
        await wait(page);
    }
}
const dialogs = page => page.locator("dialog[open]").count();
const menuOpen = page => page.locator(".dropdown-menu-content:popover-open").count();
const url = page => page.url().replace(base, "");

async function run() {
    await new Promise(resolve => proxy.listen(port + 3, "127.0.0.1", resolve));
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH || "/opt/pw-browsers/chromium" });
    const page = await browser.newPage({ viewport: { width: 1440, height: 900 } });

    // What a full load shows over time
    await page.addInitScript(() => {
        window.seen = [];
        new MutationObserver(() => {
            const now = document.querySelector(".activity-sentence") ? "data"
                : document.querySelector(".activity[aria-busy]") ? "skeleton" : null;
            if (now && window.seen[window.seen.length - 1] !== now) window.seen.push(now);
        }).observe(document, { childList: true, subtree: true });
    });
    await ready(page, "/");
    console.log("full load shows:", (await page.evaluate(() => window.seen)).join(" > "));

    await page.locator(".activity-list a").filter({ hasText: "Connection failed" }).first().click();
    await wait(page, 2000);
    console.log("failure link:", url(page), "| Result select reads:",
        JSON.stringify(await page.getByRole("combobox", { name: "Result" }).textContent()));

    await ready(page, "/request-log");
    const order = [];
    await page.locator(".request-filters button").first().focus();
    for (let i = 0; i < 10; i++) {
        order.push(await active(page));
        await press(page, "Tab");
    }
    console.log("tab order:", order.join(", "));

    const host = page.getByRole("textbox", { name: "Host" }).or(page.getByRole("searchbox", { name: "Host" })).first();
    for (const every of [40, 100, 200, 350]) {
        await host.fill("");
        await wait(page, 1500);
        await host.pressSequentially("status.example", { delay: every });
        await wait(page, 2000);
        console.log(`host, a key every ${every} ms:`, JSON.stringify(await host.inputValue()), url(page));
    }

    await ready(page, "/request-log");
    await page.locator(".request-open").first().focus();
    await press(page, "ArrowDown", "ArrowDown");
    console.log("row after down down:", await active(page));
    await press(page, "Enter");
    console.log("Enter opens sheet:", await dialogs(page), "focus", await active(page));
    const inside = [];
    for (let i = 0; i < 4; i++) {
        await press(page, "Tab");
        inside.push(await active(page));
    }
    console.log("sheet tab:", inside.join(", "));
    const more = page.getByRole("button", { name: "More actions" });
    await more.focus();
    await press(page, "Enter");
    console.log("menu by Enter:", await menuOpen(page), await active(page));
    await page.getByRole("menuitem").hover();
    await press(page, "ArrowDown");
    console.log("hover then ArrowDown:", await active(page));
    await press(page, "Escape");
    console.log("Escape on menu: menu", await menuOpen(page), "sheet", await dialogs(page), await active(page));
    await more.click();
    await wait(page);
    await page.context().grantPermissions(["clipboard-read", "clipboard-write"]);
    await page.getByRole("menuitem").click();
    await wait(page);
    console.log("after copy: menu", await menuOpen(page), "clipboard",
        (await page.evaluate(() => navigator.clipboard.readText())).length, "chars, toasts",
        await page.locator("[role=status]").allTextContents());
    await more.dblclick();
    await wait(page);
    console.log("double click on More: menu", await menuOpen(page));
    await press(page, "Escape");
    if (await dialogs(page)) await press(page, "Escape");
    console.log("sheet closed:", await dialogs(page), "focus back:", await active(page));
    await page.locator(".request-open").nth(1).dblclick();
    await wait(page);
    console.log("double click on a row: dialogs", await dialogs(page));
    await press(page, "Escape");

    await press(page, "Control+k");
    await page.locator(".command-palette [role=option]").nth(3).hover();
    await wait(page);
    const chosen = () => page.locator(".command-palette [aria-selected=true]").textContent();
    console.log("palette hover 4th:", (await chosen()).trim());
    await press(page, "ArrowDown");
    console.log("then ArrowDown:", (await chosen()).trim());
    await page.keyboard.type("act", { delay: 40 });
    await page.keyboard.press("Enter");
    await wait(page, 2000);
    console.log("type act, Enter at once:", url(page), "dialogs", await dialogs(page));

    const tablet = await browser.newPage({ viewport: { width: 768, height: 1024 } });
    for (const [name, path] of [["activity", "/"], ["request-log", "/request-log"]]) {
        await ready(tablet, path);
        await tablet.screenshot({ path: `.context/qa/S21/${name}-populated-768-light.png` });
    }

    await browser.close();
    proxy.close();
    process.exit(0);
}

run().catch(error => { console.error(error.message.slice(0, 600)); process.exit(1); });
