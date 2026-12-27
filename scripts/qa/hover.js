// Counts the messages a pointer and the wheel send over the circuit on the gallery's lists, against a running
// Crawlstone.
//   NODE_PATH=$(npm root -g) node scripts/qa/hover.js [baseUrl]
// Only calls into .NET count (events and script calls), not the acknowledgements of renders.
const { chromium } = require("playwright");

const base = process.argv[2] || "http://127.0.0.1:5080";
let failed = 0;
let sent = 0;

function expect(name, ok, seen) {
    if (!ok) failed++;
    console.log(`${ok ? "ok  " : "FAIL"} ${name}${ok ? "" : `: ${seen}`}`);
}

async function counted(page, act) {
    await page.waitForTimeout(400);
    sent = 0;
    await act();
    await page.waitForTimeout(600);
    return sent;
}

// Ten moves inside the option, never leaving it
async function wander(page, option) {
    const box = await option.boundingBox();
    for (let step = 0; step < 10; step++) {
        await page.mouse.move(box.x + 10 + step * 3, box.y + box.height / 2);
        await page.waitForTimeout(20);
    }
}

const activeText = list => list.evaluate(element => {
    const active = element.querySelector("[data-active=true]")
        ?? (element.contains(document.activeElement) ? document.activeElement : null);
    return active?.textContent.trim() ?? "";
});

async function check(page, name, list, options, keyboard) {
    const first = options.nth(1);
    const second = options.nth(2);
    const textOf = async option => (await option.textContent()).trim();

    const onFirst = await counted(page, () => wander(page, first));
    expect(`${name}: ten moves in one option send one message`, onFirst === 1, onFirst);
    expect(`${name}: the option under the pointer is highlighted`,
        await activeText(list) === await textOf(first), await activeText(list));

    const onSecond = await counted(page, () => wander(page, second));
    expect(`${name}: the next option sends one message`, onSecond === 1, onSecond);

    const again = await counted(page, () => wander(page, second));
    expect(`${name}: more moves over the highlighted option send nothing`, again === 0, again);

    if (keyboard) {
        await counted(page, () => page.keyboard.press("ArrowDown"));
        const back = await counted(page, () => wander(page, second));
        expect(`${name}: after an arrow the pointer takes the highlight back with one message`, back === 1, back);
        expect(`${name}: and it is on the pointer's option again`,
            await activeText(list) === await textOf(second), await activeText(list));
    }
}

async function wheel(page, name, list) {
    const turn = async () => {
        for (let step = 0; step < 10; step++) {
            await page.mouse.wheel(0, 4);
            await page.waitForTimeout(20);
        }
    };

    const quiet = await counted(page, turn);
    expect(`${name}: wheeling after the pointer sends nothing`, quiet === 0, quiet);

    await counted(page, () => page.keyboard.press("ArrowDown"));
    const once = await counted(page, turn);
    expect(`${name}: wheeling after an arrow sends one message`, once === 1, once);
    expect(`${name}: and the list stops snapping`,
        await list.getAttribute("data-navigation") === "pointer", await list.getAttribute("data-navigation"));
}

async function run() {
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH || "/opt/pw-browsers/chromium" });
    const page = await browser.newPage({ viewport: { width: 1440, height: 900 } });
    page.on("websocket", socket => socket.on("framesent", frame => {
        const text = frame.payload.toString();
        if (text.includes("DispatchBrowserEvent") || text.includes("BeginInvokeDotNetFromJS")) sent++;
    }));

    await page.goto(`${base}/dev/ui`);
    await page.waitForLoadState("networkidle");
    await page.waitForTimeout(800);

    const country = page.getByRole("combobox", { name: "Country" });
    await country.scrollIntoViewIfNeeded();
    await country.focus();
    await page.keyboard.press("Enter");
    const countries = page.getByRole("listbox", { name: "Country" });
    await check(page, "select", countries, countries.getByRole("option"), true);
    await wheel(page, "select", countries);
    await page.keyboard.press("Escape");

    const host = page.getByRole("combobox", { name: "Host" });
    await host.scrollIntoViewIfNeeded();
    await host.focus();
    await page.keyboard.press("ArrowDown");
    const hosts = page.getByRole("listbox", { name: "Host" });
    await check(page, "combobox", hosts, hosts.getByRole("option"), true);
    await wheel(page, "combobox", hosts);
    await page.keyboard.press("Escape");

    const actions = page.getByRole("button", { name: "Key actions" });
    await actions.scrollIntoViewIfNeeded();
    await actions.click();
    const menu = page.getByRole("menu");
    await check(page, "menu", menu, menu.locator("[role=menuitem]:not([aria-disabled])"), false);
    const disabled = menu.locator("[role=menuitem][aria-disabled=true]");
    const onDisabled = await counted(page, () => wander(page, disabled));
    expect("menu: moves over a disabled item send one message, the leave", onDisabled === 1, onDisabled);
    await counted(page, () => wander(page, menu.getByRole("menuitem").first()));
    const left = await counted(page, () => page.mouse.move(5, 5));
    expect("menu: leaving the items sends one message", left === 1, left);
    const focused = await page.evaluate(() => document.activeElement.getAttribute("role"));
    expect("menu: and the menu takes the highlight back", focused === "menu", focused);
    await page.keyboard.press("Escape");

    await page.keyboard.press("Control+k");
    await page.waitForTimeout(600);
    const commands = page.locator(".command-palette-list");
    await check(page, "palette", commands, commands.getByRole("option"), true);
    await wheel(page, "palette", commands);
    await page.keyboard.press("Escape");

    await browser.close();
    process.exit(failed ? 1 : 0);
}

run().catch(error => { console.error(error.message); process.exit(1); });
