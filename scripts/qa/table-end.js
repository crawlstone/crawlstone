// End, Home and the scrollbar leave no table blank: the request log, whose row count nobody knows, with 30,000 rows, on
// a direct line and over one of 150 ms each way, and the counted pages of the demo job with 3,000 of them. Takes about
// a minute, against a running app with the demo data: start it with --seed-demo --seed-demo-requests=30000. The counted
// table takes the same steps at any size, so more pages in that job (30,000 and up) need no change here.
//   NODE_PATH=$(npm root -g) CHROME_PATH=... node scripts/qa/table-end.js [appPort]
const net = require("node:net");
const { chromium } = require("playwright");

const port = Number(process.argv[2] || 5120);
const counted = "/jobs/0000003a-0521-4001-8000-000000000001";
const pause = ms => new Promise(done => setTimeout(done, ms));
setTimeout(() => { console.log("FAIL took more than 90 seconds"); process.exit(1); }, 90000).unref();

let failed = false;
const say = (name, ok, detail) => {
    failed ||= !ok;
    console.log(ok ? "ok  " : "FAIL", name, detail);
};

// A line to the app that holds every piece back for `delay` ms, in both directions
function slowLine(delay) {
    const carry = (from, to) => {
        from.on("data", piece => setTimeout(() => to.write(piece), delay));
        from.on("end", () => setTimeout(() => to.end(), delay));
        from.on("error", () => to.destroy());
    };
    const server = net.createServer(client => {
        const app = net.connect(port, "127.0.0.1");
        carry(client, app);
        carry(app, client);
    });
    return new Promise(done => server.listen(0, "127.0.0.1", () => done(server.unref())));
}

// What the box shows below its header, which may stick
const read = box => box.evaluate(element => {
    const view = element.getBoundingClientRect();
    const top = Math.max(view.top, element.querySelector("thead").getBoundingClientRect().bottom);
    const inView = row => Math.min(row.getBoundingClientRect().bottom, view.bottom)
        - Math.max(row.getBoundingClientRect().top, top) > 1;
    const rows = [...element.querySelectorAll("tbody > tr.data-table-row:not([aria-hidden])")].filter(inView);
    return {
        rows: rows.length,
        first: Number(rows[0]?.getAttribute("aria-rowindex") ?? 0),
        last: Number(rows.at(-1)?.getAttribute("aria-rowindex") ?? 0),
        blank: [...element.querySelectorAll("tbody > tr:empty")].some(inView),
        top: Math.round(element.scrollTop),
        count: Number(element.querySelector("table").getAttribute("aria-rowcount"))
    };
});

const shows = seen => seen.rows > 5 && !seen.blank;
const newestOnTop = seen => shows(seen) && seen.top === 0 && seen.first === 2;

async function open(page, url) {
    await page.goto(url);
    const box = page.locator(".data-table").first();
    await box.locator("tbody > tr.data-table-row:not([aria-hidden])").first().waitFor({ timeout: 15000 });
    await pause(500);
    return box;
}

// Takes the scrollbar's thumb, at the top or wherever the last drag left it, down to the end. Its arrow buttons are as
// high as the bar is wide, and in a long table the thumb is no higher.
async function dragToEnd(page, box) {
    const { x, y, width, height, at } = await box.evaluate(element => {
        const rect = element.getBoundingClientRect();
        const border = element.clientTop;
        const bar = element.offsetWidth - element.clientWidth - 2 * border;
        const track = element.clientHeight - 2 * bar;
        const thumb = Math.max(element.clientHeight / element.scrollHeight * track, bar);
        const share = element.scrollTop / (element.scrollHeight - element.clientHeight);
        const at = border + bar + share * (track - thumb) + thumb / 2;
        return { x: rect.x, y: rect.y, width: rect.width, height: rect.height, at };
    });
    await page.mouse.move(x + width - 6, y + at);
    await page.mouse.down();
    await page.mouse.move(x + width - 6, y + height + 100, { steps: 5 });
    // Chrome scrolls a dragged thumb on a thread of its own: a release right behind the move can overtake it
    await pause(200);
    await page.mouse.up();
}

const sequences = {
    "End": [["End", shows]],
    "End, Home": [["End", shows], ["Home", newestOnTop]],
    "End twice": [["End", shows], ["End", shows]],
    "scrollbar to the end twice": [["drag", shows], ["drag", shows]]
};

// Each sequence on a page of its own, so one tells nothing about the next
async function log(browser, line, base, settle) {
    await Promise.all(Object.entries(sequences).map(async ([name, steps]) => {
        const page = await browser.newPage({ viewport: { width: 1440, height: 900 } });
        const box = await open(page, `${base}/request-log`);
        await box.focus();
        const told = [];
        for (const [action, expect] of steps) {
            if (action === "drag") await dragToEnd(page, box);
            else await page.keyboard.press(action);
            await pause(settle);
            const seen = await read(box);
            told.push({ action, ok: expect(seen), ...seen });
        }
        say(`${line}: ${name}`, told.every(step => step.ok), JSON.stringify(told.map(({ ok, ...step }) => step)));
        await page.close();
    }));
}

// End from a row's own control reaches further every time, and then nothing loads by itself
async function further(browser, base) {
    const page = await browser.newPage({ viewport: { width: 1440, height: 900 } });
    const box = await open(page, `${base}/request-log`);
    await box.locator("tbody button").first().focus();
    let last = 0;
    for (let i = 1; i <= 3; i++) {
        await page.keyboard.press("End");
        await pause(1500);
        const seen = await read(box);
        say(`log: End ${i} from a row`, shows(seen) && seen.last > last, JSON.stringify(seen));
        last = seen.last;
    }
    await pause(2000);
    const later = await read(box);
    say("log: nothing loads by itself", later.last === last, JSON.stringify(later));
    await page.close();
}

async function jobPages(browser, base) {
    const page = await browser.newPage({ viewport: { width: 1440, height: 900 } });
    const box = await open(page, base + counted);
    await box.focus();
    const lastShows = seen => shows(seen) && seen.last === seen.count;
    const steps = [
        ["End", "End", lastShows], ["Home", "Home", newestOnTop],
        ["the scrollbar to the end", "drag", lastShows], ["the scrollbar to the end again", "drag", lastShows],
        ["Home after that", "Home", newestOnTop], ["End again", "End", lastShows], ["End twice", "End", lastShows]
    ];
    for (const [name, action, expect] of steps) {
        if (action === "drag") await dragToEnd(page, box);
        else await page.keyboard.press(action);
        // A jump to the end of a long table walks there page by page, showing skeletons meanwhile
        let seen;
        for (let waited = 0; waited < 10000; waited += 500) {
            await pause(500);
            seen = await read(box);
            if (expect(seen)) break;
        }
        say(`job pages: ${name}`, expect(seen), JSON.stringify(seen));
    }
    await page.close();
}

// Chrome writes a height of over a million pixels with six digits, so the script must not take that for the height
async function longSpacer(browser, base) {
    const page = await browser.newPage({ viewport: { width: 1440, height: 900 } });
    await page.goto(base);
    const height = await page.evaluate(async () => {
        document.body.innerHTML = "<div style='height: 300px; overflow: auto'>"
            + "<table style='border-spacing: 0'><tbody><tr style='height: 1278304px'></tr></tbody></table></div>";
        const box = document.body.firstElementChild;
        const { watch } = await import("/_content/Crawlstone.Ui/js/data-table.js");
        watch(box);
        box.dispatchEvent(new Event("scroll"));
        await new Promise(done => setTimeout(done, 600));
        return box.querySelector("tr").offsetHeight;
    });
    say("a spacer of over a million pixels keeps its height", height === 1278304, `${height} px`);
    await page.close();
}

(async () => {
    // Headless Chromium hides the scrollbars unless told not to
    const browser = await chromium.launch({
        executablePath: process.env.CHROME_PATH || "/opt/pw-browsers/chromium",
        ignoreDefaultArgs: ["--hide-scrollbars"]
    });
    try {
        const direct = `http://127.0.0.1:${port}`;
        const slow = `http://127.0.0.1:${(await slowLine(150)).address().port}`;
        await log(browser, "direct", direct, 1500);
        await log(browser, "150 ms each way", slow, 3000);
        await further(browser, direct);
        await jobPages(browser, direct);
        await longSpacer(browser, direct);
    } finally {
        await browser.close();
    }
    process.exit(failed ? 1 : 0);
})();
