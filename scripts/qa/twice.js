// Presses the actions of the gallery twice, by a double click, two clicks within one round trip, clicks until the
// outcome shows and a held Enter, on a fast line and on a slow one. Fails when an action ran a second time, when a
// control whose every press counts lost one, and when something was logged or a circuit ended.
//   NODE_PATH=$(npm root -g) [APP_LOG=<the app's log>] node scripts/qa/twice.js [appPort] [oneWayDelayMs]
// Without a delay it runs 0 and 300 ms. It delays each way through a TCP proxy on appPort + 1.
const { chromium } = require("playwright");
const {
    slowLine, checks, openPage, settle, doubleClick, clickTogether, clickUntil, holdEnter, expectHealthy, appLog
} = require("./presses.js");

const port = Number(process.argv[2] || 5080);
const delays = process.argv[3] ? [Number(process.argv[3])] : [0, 300];
const all = checks();
let line;

const button = (page, name) => page.getByRole("button", { name, exact: true });
const told = page => page.locator("#once ~ [role=status]").textContent();
const runs = async (page, action) => Number((await told(page)).match(new RegExp(`\\b${action} (\\d+) times`))?.[1] ?? 0);

// How often the actions ran through what is done here, once everything on its way has arrived
async function expectRuns(page, title, expected, act) {
    const before = {};
    for (const action in expected) before[action] = await runs(page, action);
    await act();
    await settle(page, line);

    const ran = {};
    for (const action in expected) ran[action] = await runs(page, action) - before[action];
    const holds = Object.keys(expected).every(action => ran[action] === expected[action]);
    all.check(`${line.delay} ms, ${title}`, holds, `ran ${JSON.stringify(ran)}, not ${JSON.stringify(expected)}`);
}

const next = async (page, action) => `${action} ${await runs(page, action) + 1} times`;

async function buttons(page) {
    const save = button(page, "Save limits");
    const instant = button(page, "Mark as read");
    await expectRuns(page, "a double click on a button", { button: 1 }, () => doubleClick(page, save));
    await expectRuns(page, "a second click 150 ms later", { instant: 1 }, () => doubleClick(page, instant, { gap: 150 }));
    await expectRuns(page, "two clicks within one round trip", { button: 1 }, () => clickTogether(page, save, save));
    await expectRuns(page, "clicks until the outcome shows", { button: 1 },
        async () => clickUntil(page, save, await next(page, "button")));
    await expectRuns(page, "clicks until an instant outcome shows", { instant: 1 },
        async () => clickUntil(page, instant, await next(page, "instant")));
    await expectRuns(page, "a held Enter on a button", { button: 1 }, async () => {
        await save.focus();
        await holdEnter(page);
    });
    await expectRuns(page, "a click once the outcome showed runs again", { button: 1 }, () => save.click());
}

async function others(page) {
    await expectRuns(page, "every quick press on a repeating button counts", { repeating: 3 },
        () => doubleClick(page, button(page, "Move down"), { times: 3 }));
    await expectRuns(page, "a double click never reaches the button that takes the place", { removal: 0 },
        () => doubleClick(page, button(page, "Ask to remove"), { gap: 2 * line.delay + 100 }));
    // Whoever reads what the first click brought and then presses means it
    await expectRuns(page, "the button in its place takes its own click", { removal: 1 },
        () => button(page, "Remove proxy").click());
}

async function forms(page) {
    const field = page.getByLabel("New name");
    const submit = button(page, "Rename");
    await expectRuns(page, "a double click on a submit button", { form: 1 }, () => doubleClick(page, submit));
    await expectRuns(page, "two submits within one round trip", { form: 1 }, () => clickTogether(page, submit, submit));
    await expectRuns(page, "submits until the outcome shows", { form: 1 },
        async () => clickUntil(page, submit, await next(page, "form")));
    await expectRuns(page, "a held Enter in a field", { form: 1 }, async () => {
        await field.focus();
        await holdEnter(page);
    });
}

// By a script, since the action takes 200 ms and a person is as quick as that only with luck
const againOnceHidden = (trigger, entry) => trigger.evaluate((trigger, entry) => new Promise(resolve => {
    const menu = entry.closest("[role=menu]");
    const again = event => {
        if (event.newState !== "closed") return;

        menu.removeEventListener("toggle", again);
        trigger.click();
        entry.click();
        resolve();
    };
    menu.addEventListener("toggle", again);
    entry.click();
}), entry);

async function menus(page) {
    const trigger = button(page, "Proxy actions");
    const entry = name => page.getByRole("menuitem", { name, exact: true });

    await expectRuns(page, "an entry clicked twice as the menu opens", { test: 1 }, async () => {
        await trigger.click();
        await clickTogether(page, entry("Test"), entry("Test"));
    });
    await expectRuns(page, "an entry and its neighbour", { disable: 1, test: 0 }, async () => {
        await trigger.click();
        await clickTogether(page, entry("Disable"), entry("Test"));
    });
    await expectRuns(page, "a double click on an entry", { test: 1, disable: 0, forget: 0 }, async () => {
        await trigger.click();
        await doubleClick(page, entry("Test"));
    });
    await expectRuns(page, "an entry again while it runs", { test: 1 }, async () => {
        await trigger.click();
        await againOnceHidden(await trigger.elementHandle(), await entry("Test").elementHandle());
    });
    await expectRuns(page, "a held Enter that opens the menu selects nothing", { test: 0 }, async () => {
        await trigger.focus();
        await holdEnter(page);
    });
    await expectRuns(page, "a held Enter on an entry", { test: 1 }, () => holdEnter(page));

    const isOpen = () => entry("Test").isVisible();
    await doubleClick(page, trigger);
    await settle(page, line);
    all.check(`${line.delay} ms, a double click on a trigger leaves its menu open`, await isOpen());
    await trigger.click();
    await settle(page, line);
    all.check(`${line.delay} ms, a click on the trigger closes the menu`, !await isOpen());
}

async function palettes(page) {
    const command = name => page.getByRole("option", { name, exact: true });
    const open = async () => {
        await button(page, "Run a command").click();
        await command("Clear the cache").waitFor();
    };
    await expectRuns(page, "two commands within one round trip", { clear: 1, "test-all": 0 }, async () => {
        await open();
        await clickTogether(page, command("Clear the cache"), command("Clear the cache"), command("Test every proxy"));
    });
    await expectRuns(page, "a double click on a command", { clear: 1 }, async () => {
        await open();
        await doubleClick(page, command("Clear the cache"));
    });
    await expectRuns(page, "a held Enter in the palette", { clear: 1 }, async () => {
        await open();
        await holdEnter(page);
    });
}

// Two keys with no round trip between them: the menu takes the second one, and the table behind it never scrolls
async function menuKeys(page) {
    const trigger = button(page, "Proxy actions");
    const active = () => page.evaluate(() => document.activeElement.textContent.trim());
    for (const [opening, key, expected] of [
        ["Enter", "End", "Forget"], ["Enter", "ArrowDown", "Disable"], ["Space", "End", "Forget"],
        ["ArrowDown", "End", "Forget"], ["ArrowDown", "ArrowDown", "Disable"], ["ArrowUp", "Home", "Test"]
    ]) {
        await trigger.focus();
        const top = await page.evaluate(() => document.scrollingElement.scrollTop);
        await page.keyboard.press(opening);
        await page.keyboard.press(key);
        await settle(page, line);
        const now = await page.evaluate(() => document.scrollingElement.scrollTop);
        const name = `${line.delay} ms, ${opening} then ${key} goes to ${expected} and scrolls nothing`;
        all.check(name, await active() === expected && now === top, `on "${await active()}", scrolled ${now - top}`);
        await page.keyboard.press("Escape");
        await settle(page, line);
    }
}

// A key of a menu whose page is left in the same moment moves the focus to an entry that is gone
async function goneMenus(page) {
    await button(page, "Proxy actions").click();
    await settle(page, line);
    await page.evaluate(() => {
        const menu = document.querySelector("#once [role=menu]");
        document.querySelector(".shell-sidebar a[href$='jobs']").click();
        for (const key of ["End", "Home", "ArrowDown"]) menu.dispatchEvent(new KeyboardEvent("keydown", { key, bubbles: true }));
    });
    await settle(page, line);
    all.check(`${line.delay} ms, a page left with a key on its way in a menu`, page.url().endsWith("/jobs"), page.url());
}

async function run() {
    line = await slowLine(port);
    const log = appLog();
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH || "/opt/pw-browsers/chromium" });

    for (line.delay of delays) {
        const parts = { buttons, others, forms, menus, palettes, menuKeys, goneMenus };
        // Side by side, each on a page of its own
        await Promise.all(Object.entries(parts).map(async ([name, part]) => {
            const page = await openPage(browser, line, "/dev/ui", page => button(page, "Save limits"));
            await part(page).catch(error => all.check(`${line.delay} ms, ${name}`, false, error.message.split("\n")[0]));
            await expectHealthy(page, all, `${line.delay} ms, ${name}`);
            await page.close();
        }));
    }

    await browser.close();
    line.stop();
    if (log.isRead) all.check("the app logged no error", log.problems().length === 0, log.problems().slice(0, 5).join("\n"));
    console.log(all.failed ? `${all.failed} failed` : "every action ran once");
    process.exit(all.failed ? 1 : 0);
}

run().catch(error => { console.error(error.message); process.exit(1); });
