// Types into the palette, the combobox and a bound input over a slow line, and fails when letters get lost.
//   NODE_PATH=$(npm root -g) node tools/qa/typing.js [appPort] [oneWayDelayMs] [outDir]
// It puts a delaying TCP proxy before the app on 127.0.0.1:<appPort>, listening on appPort + 1.
const net = require("net");
const { chromium } = require("playwright");

const port = Number(process.argv[2] || 5080);
const delay = Number(process.argv[3] || 75);
const out = process.argv[4];
const base = `http://127.0.0.1:${port + 1}`;
let failed = 0;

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

async function open(page, path) {
    await page.goto(base + path);
    await page.waitForLoadState("networkidle");
    await page.waitForTimeout(1500);
}

async function type(page, name, field, text, every) {
    await field.pressSequentially(text, { delay: every });
    await page.waitForTimeout(2000);
    const value = await field.inputValue();
    if (value !== text) failed++;
    console.log(`${value === text ? "ok  " : "FAIL"} ${name}, a key every ${every} ms: "${value}"`);
}

async function run() {
    await new Promise(resolve => proxy.listen(port + 1, "127.0.0.1", resolve));
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH || "/opt/pw-browsers/chromium" });
    const page = await browser.newPage({ viewport: { width: 1440, height: 900 } });

    await open(page, "/jobs");
    for (const every of [60, 120, 200]) {
        await page.keyboard.press("Control+k");
        await page.waitForTimeout(1000);
        await type(page, "palette", page.locator(".command-palette-input"), "keyboard short", every);
        if (every === 120 && out) await page.screenshot({ path: `${out}/palette-lost-letters-1440-light.png` });
        await page.keyboard.press("Escape");
        await page.waitForTimeout(1000);
    }
    await open(page, "/dev/ui");
    await type(page, "combobox", page.getByRole("combobox", { name: "Host" }), "docs.example.net", 80);
    await page.keyboard.press("Tab");
    await type(page, "input", page.getByLabel("Key name"), "docs.example.net", 80);

    await browser.close();
    proxy.close();
    process.exit(failed ? 1 : 0);
}

run().catch(error => { console.error(error.message); process.exit(1); });
