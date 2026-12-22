// Two people save one setting in the same moment, round after round: the second must never win without having been
// told. "Told" is a warning that stood for a second, since nobody reads one that came under a finger on its way.
//   NODE_PATH=$(npm root -g) node tools/qa/same-moment.js [appPort] [rounds] [stepMs] [fromMs]
const { chromium } = require("playwright");

const port = Number(process.argv[2] || 5080);
const rounds = Number(process.argv[3] || 24);
const step = Number(process.argv[4] || 12);
const from = Number(process.argv[5] || 480);
const row = "[data-path='Fetching:HostDelayMs']";

(async () => {
    const browser = await chromium.launch();
    const open = async () => {
        const page = await (await browser.newContext()).newPage();
        await page.goto(`http://127.0.0.1:${port}/settings/fetching`);
        await page.waitForSelector(row);
        await page.waitForTimeout(500);
        return page;
    };
    const [first, second] = await Promise.all([open(), open()]);
    const wait = ms => first.waitForTimeout(ms);
    const read = page => page.evaluate(selector => {
        const row = document.querySelector(selector);
        return {
            value: row.querySelector("input").value,
            warned: !!row.querySelector(".setting-elsewhere"),
            status: row.querySelector("[role=status]").textContent.trim()
        };
    }, row);
    let unseen = 0;

    for (let round = 0; round < rounds; round++) {
        const apart = from + Math.floor(round / 2) * step;
        const byKey = round % 2 === 1;
        // Never a default, which would save nothing
        const [one, two] = [String(3001 + round), String(6001 + round)];
        await Promise.all([first.fill(`${row} input`, one), second.fill(`${row} input`, two)]);
        await wait(150);

        const act = page => byKey
            ? page.press(`${row} input`, "Enter")
            : page.locator(`${row} .setting-actions button`).first().dispatchEvent("click", { detail: 1 });
        await Promise.all([act(first), wait(apart).then(() => act(second))]);
        await wait(700);

        const [a, b] = [await read(first), await read(second)];
        const bothSaved = a.status === "Saved" && b.status === "Saved";
        const isLost = !a.warned && !b.warned;
        if (isLost) unseen++;
        console.log(isLost ? "FAIL" : "ok  ", `${apart} ms apart`, byKey ? "Enter" : "click",
            `first ${JSON.stringify(a)}`, `second ${JSON.stringify(b)}`, bothSaved ? "both say Saved" : "");

        for (const page of [first, second]) {
            const drop = page.locator(`${row} .setting-actions button`).nth(1);
            if (await drop.count()) await drop.click();
        }
        await wait(600);
    }

    await browser.close();
    process.exit(unseen ? 1 : 0);
})().catch(error => { console.error("FAIL", error.message.split("\n")[0]); process.exit(1); });
