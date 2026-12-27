// Types into the palette, the combobox, an Input, a Textarea and a field of a validated form over a slow line, and fails when letters get lost
// or when a value the server changes on purpose does not reach the field.
//   NODE_PATH=$(npm root -g) node scripts/qa/typing.js [appPort] [oneWayDelayMs] [outDir]
// It puts a delaying TCP proxy before the app on 127.0.0.1:<appPort>, listening on appPort + 1. Without a delay it
// runs 25, 75 and 200 ms. With an output directory it shoots the palette after typing.
const net = require("net");
const { chromium } = require("playwright");

const port = Number(process.argv[2] || 5080);
const delays = process.argv[3] ? [Number(process.argv[3])] : [25, 75, 200];
const out = process.argv[4];
const base = `http://127.0.0.1:${port + 1}`;
// Ten tries, a key every so many milliseconds
const speeds = [30, 45, 60, 70, 80, 95, 110, 130, 160, 200];
let delay = delays[0];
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

// Long enough for the last key to reach the server and its render to come back
const settle = page => page.waitForTimeout(4 * delay + 500);

async function open(browser, path) {
    const page = await browser.newPage({ viewport: { width: 1440, height: 900 } });
    await page.goto(base + path);
    await page.waitForLoadState("networkidle");
    // Shortcuts and bindings are dead until the circuit connects, which takes several round trips
    await page.waitForTimeout(20 * delay + 1500);
    return page;
}

async function expectValue(page, name, field, expected) {
    await settle(page);
    const value = await field.inputValue();
    if (value !== expected) {
        failed++;
        console.log(`FAIL ${name}: "${value}" instead of "${expected}"`);
    }
    return value === expected;
}

// Ten tries at the field, each from an empty one; before and after bring it there and back
async function tries(page, name, field, text, before, after) {
    let kept = 0;
    for (const every of speeds) {
        await before();
        await field.pressSequentially(text, { delay: every });
        if (await expectValue(page, `${name}, a key every ${every} ms`, field, text)) kept++;
        await after();
    }
    console.log(`${kept === speeds.length ? "ok  " : "FAIL"} ${delay} ms, ${name}: ${kept} of ${speeds.length} whole`);
}

async function palette(browser) {
    const page = await open(browser, "/jobs");
    const field = page.locator(".command-palette-input");
    await tries(page, "palette", field, "keyboard short",
        async () => {
            await page.keyboard.press("Control+k");
            await field.waitFor();
            await expectValue(page, "palette opens empty again", field, "");
        },
        async () => {
            if (out && delay === 75) await page.screenshot({ path: `${out}/palette-typed-1440-light.png` });
            await page.keyboard.press("Escape");
            await field.waitFor({ state: "hidden" });
            await settle(page);
        });
    await page.close();
}

async function gallery(browser) {
    const page = await open(browser, "/dev/ui");
    const host = page.getByRole("combobox", { name: "Host" });
    // Leaving the field without a choice is a value the server takes back
    await tries(page, "combobox", host, "docs.example.net",
        () => host.focus(),
        async () => {
            await page.keyboard.press("Tab");
            await expectValue(page, "combobox forgets text without a choice", host, "");
        });

    for (const [name, label] of [["input", "Key name"], ["textarea", "Note"]]) {
        const field = page.getByLabel(label);
        await tries(page, name, field, "docs.example.net",
            () => field.focus(),
            async () => {
                await field.fill("");
                await settle(page);
            });
    }
    await page.close();
}

async function validated(browser) {
    const page = await open(browser, "/api-keys?action=issue");
    const field = page.locator("dialog").getByLabel("Name");
    await tries(page, "field of a form with a model", field, "correct horse battery",
        () => field.focus(),
        async () => {
            await field.fill("");
            await settle(page);
        });
    await page.close();
}

async function run() {
    await new Promise(resolve => proxy.listen(port + 1, "127.0.0.1", resolve));
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH || "/opt/pw-browsers/chromium" });

    for (delay of delays) {
        await palette(browser);
        await gallery(browser);
        await validated(browser);
    }

    await browser.close();
    proxy.close();
    console.log(failed ? `${failed} failed` : "nothing lost");
    process.exit(failed ? 1 : 0);
}

run().catch(error => { console.error(error.message); process.exit(1); });
