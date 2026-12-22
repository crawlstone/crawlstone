// End, Home and a jump of the scrollbar leave no table blank: not the request log, whose row count nobody knows, nor the
// counted pages of the demo job with 3,000 of them. Ends within a minute, against a running app with the demo data and
// at least 1,000 requests.
//   NODE_PATH=$(npm root -g) CHROME_PATH=... node tools/qa/table-end.js [appPort]
const { chromium } = require("playwright");

const base = `http://127.0.0.1:${process.argv[2] || 5120}`;
const counted = "/jobs/0000003a-0521-4001-8000-000000000001";
const pause = ms => new Promise(done => setTimeout(done, ms));
setTimeout(() => { console.log("FAIL took more than a minute"); process.exit(1); }, 60000).unref();

let failed = false;
const say = (name, ok, detail) => {
    failed ||= !ok;
    console.log(ok ? "ok  " : "FAIL", name, detail);
};

// What the box shows below its header, which may stick: the rows with content, the last one's place and whether an empty spacer is in it
const read = box => box.evaluate(element => {
    const view = element.getBoundingClientRect();
    const top = Math.max(view.top, element.querySelector("thead").getBoundingClientRect().bottom);
    const inView = row => Math.min(row.getBoundingClientRect().bottom, view.bottom)
        - Math.max(row.getBoundingClientRect().top, top) > 1;
    const rows = [...element.querySelectorAll("tbody > tr.data-table-row:not([aria-hidden])")].filter(inView);
    return {
        rows: rows.length,
        last: Number(rows.at(-1)?.getAttribute("aria-rowindex") ?? 0),
        blank: [...element.querySelectorAll("tbody > tr:empty")].some(inView),
        height: element.scrollHeight,
        count: Number(element.querySelector("table").getAttribute("aria-rowcount"))
    };
});

async function check(name, box, act, expect = () => true) {
    await act();
    await pause(1500);
    const seen = await read(box);
    say(name, seen.rows > 5 && !seen.blank && expect(seen), JSON.stringify(seen));
    return seen;
}

async function open(page, path) {
    await page.goto(base + path);
    const box = page.locator(".data-table").first();
    await box.locator("tbody > tr.data-table-row:not([aria-hidden])").first().waitFor({ timeout: 15000 });
    await pause(500);
    return box;
}

async function run(browser) {
    const page = await browser.newPage({ viewport: { width: 1440, height: 900 } });

    let box = await open(page, "/request-log");
    await box.locator("tbody button").first().focus();
    let last = 0;
    const further = seen => { const is = seen.last > last; last = seen.last; return is; };
    for (let i = 1; i <= 3; i++)
        await check(`log, End ${i} from a row`, box, () => page.keyboard.press("End"), further);

    box = await open(page, "/request-log");
    await box.focus();
    last = 0;
    let seen;
    for (let i = 1; i <= 3; i++)
        seen = await check(`log, End ${i} from the box`, box, () => page.keyboard.press("End"), further);
    await check("log, then nothing loads by itself", box, () => pause(1500), now => now.height === seen.height);
    await check("log, Home", box, () => page.keyboard.press("Home"), now => now.last < 40);
    await box.hover();
    await check("log, a fling of the wheel after Home", box, () => page.mouse.wheel(0, 100000));
    await check("log, jump of the scrollbar", box, () => box.evaluate(e => e.scrollTop = e.scrollHeight));
    await check("log, jump back into the middle", box, () => box.evaluate(e => e.scrollTop = e.scrollHeight / 3));

    box = await open(page, counted);
    await box.focus();
    await check("job pages, End reaches the last", box, () => page.keyboard.press("End"), now => now.last === now.count);
    await check("job pages, Home", box, () => page.keyboard.press("Home"), now => now.last < 40);
}

(async () => {
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH || "/opt/pw-browsers/chromium" });
    try {
        await run(browser);
    } finally {
        await browser.close();
    }
    process.exit(failed ? 1 : 0);
})();
