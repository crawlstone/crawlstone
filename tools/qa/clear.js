// Types into the search field of a list and presses "Clear filters" at every moment after it, on a fast line and a
// slow one. Fails when the old text stays in the field or comes back as a filter, and when a text typed after the
// press gets lost.
//   NODE_PATH=$(npm root -g) node tools/qa/clear.js [appPort] [oneWayDelayMs]
// Without a delay it runs 0, 150 and 300 ms. It delays each way through a TCP proxy on appPort + 1.
const { chromium } = require("playwright");
const { slowLine, checks, openPage, settle, expectHealthy } = require("./presses.js");

const port = Number(process.argv[2] || 5080);
const delays = process.argv[3] ? [Number(process.argv[3])] : [0, 150, 300];
// The pause the field waits for is 300 ms, and each answer takes one round trip
const waits = [0, 120, 280, 320, 450, 700, 1000, 1500];
const all = checks();
let line;

// Another filter shows the button before anything is typed
const filtered = "/request-log?outcome=failed";
const search = page => page.getByLabel("URL or host starts with");
const clear = page => page.getByRole("button", { name: "Clear filters", exact: true }).first();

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
    const query = new URL(page.url()).searchParams.get("q") ?? "";
    const title = `${line.delay} ms, cleared ${wait} ms after typing${typedAfter ? ", then typed again" : ""}`;
    all.check(title, field === (typedAfter ?? "") && query === (typedAfter ?? ""), `field "${field}", query "${query}"`);
    await expectHealthy(page, all, title);
    await page.close();
}

async function run() {
    line = await slowLine(port);
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH || "/opt/pw-browsers/chromium" });

    for (line.delay of delays) {
        const work = waits.flatMap(wait => [undefined, "docs"].map(typed => () => cleared(browser, wait, typed)));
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
