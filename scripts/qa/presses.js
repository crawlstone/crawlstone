// What the scripts share that press things twice: a slow line to the app, the ways a person or a machine presses
// twice, and what a page must not have logged. scripts/qa/twice.js shows how they are used.
const fs = require("fs");
const net = require("net");

// A TCP proxy before the app, whose delay each way can change while it runs
async function slowLine(appPort, listenPort = appPort + 1) {
    const line = { url: `http://127.0.0.1:${listenPort}`, delay: 0 };
    const forward = (from, to) => {
        // In order also when the delay just fell
        let last = 0;
        const later = action => {
            last = Math.max(last, performance.now() + line.delay);
            setTimeout(action, last - performance.now());
        };
        from.on("data", chunk => later(() => to.writable && to.write(chunk)));
        from.on("end", () => later(() => to.end()));
        from.on("error", () => to.destroy());
    };
    const server = net.createServer(client => {
        const app = net.connect(appPort, "127.0.0.1");
        forward(client, app);
        forward(app, client);
    });
    await new Promise(resolve => server.listen(listenPort, "127.0.0.1", resolve));
    line.stop = () => server.close();
    return line;
}

// Counts what doesn't hold and says it
function checks() {
    const all = {
        failed: 0,
        check(name, holds, detail = "") {
            if (!holds) all.failed++;
            console.log(`${holds ? "ok  " : "FAIL"} ${name}${holds ? "" : ` ${detail}`}`);
        }
    };
    return all;
}

// A page that notes what went wrong in it: page.problems stays empty while the circuit lives and logs nothing
async function watchedPage(browser, options = { viewport: { width: 1440, height: 900 } }) {
    const page = await browser.newPage(options);
    page.problems = [];
    page.on("pageerror", error => page.problems.push(error.message));
    page.on("console", message => message.type() === "error" && page.problems.push(message.text()));
    return page;
}

// The circuit answers once a press reached the server and its render came back; ready() says when that is
async function openPage(browser, line, path, ready) {
    const page = await watchedPage(browser);
    await page.goto(line.url + path);
    await ready(page).waitFor({ timeout: 15000 });
    await settle(page, line);
    return page;
}

const settle = (page, line) => page.waitForTimeout(6 * line.delay + 500);

// A press and its later ones as the mouse sends them, each with the count the system gives it; where the first was
async function doubleClick(page, locator, { gap = 60, times = 2 } = {}) {
    await locator.scrollIntoViewIfNeeded();
    const box = await locator.boundingBox();
    await page.mouse.move(box.x + Math.min(box.width / 2, 24), box.y + box.height / 2);
    for (let count = 1; count <= times; count++) {
        await page.mouse.down({ clickCount: count });
        await page.mouse.up({ clickCount: count });
        if (count < times) await page.waitForTimeout(gap);
    }
}

// Both in one task of the browser, so neither the server nor the page saw the first one when the second came
const clickTogether = (page, ...locators) => Promise.all(locators.map(locator => locator.elementHandle()))
    .then(elements => page.evaluate(elements => elements.forEach(element => element.click()), elements));

// Presses a control every few milliseconds, always the same element, until the page says its outcome
const clickUntil = async (page, locator, outcome, every = 15) =>
    page.evaluate(([element, outcome, every]) => new Promise((resolve, reject) => {
        const end = performance.now() + 10000;
        let presses = 0;
        const press = () => {
            if (document.body.textContent.includes(outcome)) return resolve(presses);
            if (performance.now() > end) return reject(new Error(`"${outcome}" never showed`));

            element.click();
            presses++;
            setTimeout(press, every);
        };
        press();
    }), [await locator.elementHandle(), outcome, every]);

// Enter held down on what has the focus: the first press, then what the keyboard repeats
async function holdEnter(page, milliseconds = 900, every = 30) {
    for (let held = 0; held < milliseconds; held += every) {
        await page.keyboard.down("Enter");
        await page.waitForTimeout(every);
    }
    await page.keyboard.up("Enter");
}

// The circuit's end shows in the page, everything else in the console
async function expectHealthy(page, all, name) {
    const ended = await page.locator("#blazor-error-ui").isVisible();
    all.check(`${name}: no error and the circuit lives`, !ended && page.problems.length === 0, page.problems.join(" | "));
}

// What the app logged since now, when the environment names its log in APP_LOG
function appLog() {
    const file = process.env.APP_LOG;
    const from = file ? fs.statSync(file).size : 0;
    const bad = /invalid element|JSException|Unhandled exception|^(fail|crit):/i;
    // Marten logs a query as failed that ended because somebody left the page
    const left = /^fail: Marten[^]*OperationCanceledException: Query was cancelled/;
    const isBad = entry => bad.test(entry) && !left.test(entry);
    const entries = text => text.split(/^(?=[a-z]{4}: )/m);
    return {
        isRead: !!file,
        problems: () => file ? entries(fs.readFileSync(file).subarray(from).toString()).filter(isBad) : []
    };
}

module.exports = {
    slowLine, checks, watchedPage, openPage, settle, doubleClick, clickTogether, clickUntil, holdEnter, expectHealthy,
    appLog
};
