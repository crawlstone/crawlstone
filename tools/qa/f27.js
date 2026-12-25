// Slice F27: a job's warnings in the list and on its page, at each width and theme, with axe-core, contrast and keys.
// Against a running app with fresh demo data. With a second app whose jobs all have many warnings it checks the box too.
//   NODE_PATH=$(npm root -g) CHROME_PATH=... AXE_PATH=axe.min.js node tools/qa/f27.js [appPort] [manyPort] [shotDir]
const { chromium } = require("playwright");
const http = require("http");
const fs = require("fs");

const one = `http://127.0.0.1:${process.argv[2] || 5120}`;
const many = process.argv[3] && `http://127.0.0.1:${process.argv[3]}`;
const out = process.argv[4] || ".context/qa/F27";
const warned = "/jobs/00000038-0521-4001-8000-000000000001";
const heights = { 1440: 900, 1024: 768, 768: 1024, 390: 844 };
const say = (...words) => console.log(words.join(" "));

async function go(page, url) {
    await page.goto(url);
    await page.waitForLoadState("networkidle");
    await page.locator("h1").first().waitFor();
    await page.locator("main tbody tr, .job-progress-words").first().waitFor().catch(() => {});
    await page.waitForTimeout(800);
}

async function check(page, name) {
    const sideways = await page.evaluate(() => [document.documentElement, ...document.querySelectorAll(".shell-content")]
        .some(e => e.scrollWidth > e.clientWidth + 1));
    if (sideways) say(name, "scrolls sideways");
    await page.addScriptTag({ path: process.env.AXE_PATH });
    const bad = await page.evaluate(async () => (await window.axe.run()).violations
        .map(v => `${v.impact} ${v.id} ${v.nodes.length}x ${v.nodes.slice(0, 2).map(n => n.target).join(" ")}`));
    say(name, "axe", bad.length ? bad.join("; ") : "0");
    await page.screenshot({ path: `${out}/${name}.png` });
}

// Contrast of the sign's color against the first opaque background behind it
const contrast = page => page.evaluate(() => {
    const canvas = document.createElement("canvas").getContext("2d", { willReadFrequently: true });
    const rgb = color => {
        canvas.clearRect(0, 0, 1, 1);
        canvas.fillStyle = color;
        canvas.fillRect(0, 0, 1, 1);
        return [...canvas.getImageData(0, 0, 1, 1).data];
    };
    const light = ([r, g, b]) => [r, g, b].map(v => v / 255)
        .map(v => v <= 0.03928 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4)
        .reduce((sum, v, i) => sum + v * [0.2126, 0.7152, 0.0722][i], 0);
    const sign = document.querySelector(".job-warning .icon, .job-warnings .icon");
    let behind = sign;
    while (behind && rgb(getComputedStyle(behind).backgroundColor)[3] < 250) behind = behind.parentElement;
    const [a, b] = [light(rgb(getComputedStyle(sign).color)),
        light(rgb(getComputedStyle(behind ?? document.body).backgroundColor))].sort((x, y) => y - x);
    const box = sign.getBoundingClientRect();
    return `${((a + 0.05) / (b + 0.05)).toFixed(2)}:1 at ${box.width}x${box.height}`;
});

const places = page => page.evaluate(() => {
    const top = s => Math.round(document.querySelector(s)?.getBoundingClientRect().top ?? -1);
    const box = document.querySelector(".job-warning-box");
    const table = document.querySelector("main table");
    return JSON.stringify({
        table: table && Math.round(table.getBoundingClientRect().top), words: top(".job-progress-words"),
        box: box && { high: box.clientHeight, all: box.scrollHeight, wide: box.clientWidth, needs: box.scrollWidth }
    });
});

async function listFacts(page, name) {
    const facts = await page.locator(".job-name").evaluateAll(cells => cells
        .filter(c => c.querySelector(".job-warning"))
        .map(c => {
            const link = c.querySelector("a").getBoundingClientRect();
            const sign = c.querySelector(".job-warning").getBoundingClientRect();
            const cell = c.closest("td").getBoundingClientRect();
            const icon = c.querySelector(".job-warning svg, .job-warning .icon");
            return {
                name: c.querySelector("a").textContent.trim().slice(0, 40), linkWide: Math.round(link.width),
                inCell: sign.right <= cell.right + 1, off: Math.round((sign.top + sign.bottom - link.top - link.bottom) / 2),
                expired: !!c.querySelector(".job-expired"),
                label: icon.getAttribute("aria-label")?.slice(0, 80), role: icon.getAttribute("role"),
                title: c.querySelector(".job-warning").title.length
            };
        }));
    say(name, "signs", facts.length, JSON.stringify(facts.filter((f, i) => i < 2 || f.expired || f.linkWide > 250).slice(0, 5)));
}

async function views(browser, run) {
    for (const theme of ["light", "dark"]) {
        for (const width of [1440, 1024, 768, 390]) {
            const context = await browser.newContext(
                { viewport: { width, height: heights[width] }, colorScheme: theme, reducedMotion: "reduce" });
            const page = await context.newPage();
            page.on("console", m => m.type() === "error" && say(width, theme, "console", m.text()));
            await run(page, width, `${width}-${theme}`);
            await context.close();
        }
    }
}

async function keyboard(page, name) {
    const summary = page.locator(".job-warnings summary");
    const focused = () => page.evaluate(() => {
        const e = document.activeElement;
        const s = getComputedStyle(e);
        return `${e.tagName}.${e.className} "${(e.getAttribute("aria-label") ?? e.textContent).trim().slice(0, 30)}"`
            + ` outline ${s.outlineStyle} ${s.outlineWidth} shadow ${s.boxShadow.slice(0, 60)}`;
    });
    const before = await places(page);
    let tabs = 0;
    await page.locator("body").click({ position: { x: 2, y: 2 } });
    while (tabs++ < 60 && !await summary.evaluate(e => e === document.activeElement)) await page.keyboard.press("Tab");
    say(name, "summary after", tabs, "tabs", await focused());
    await page.screenshot({ path: `${out}/job-many-focus-summary-${name}.png` });
    await page.keyboard.press("Enter");
    await page.waitForTimeout(300);
    say(name, "closed", before, "open", await places(page));
    await page.keyboard.press("Tab");
    say(name, "next", await focused());
    for (const key of ["ArrowDown", "PageDown", "End"]) {
        await page.keyboard.press(key);
        await page.waitForTimeout(300);
        say(name, key, "box at", await page.locator(".job-warning-box").evaluate(e => e.scrollTop));
    }
    await page.screenshot({ path: `${out}/job-many-focus-box-${name}.png` });
    await page.keyboard.press("Tab");
    say(name, "after the box", await focused());
    await page.keyboard.press("Shift+Tab");
    await page.keyboard.press("Shift+Tab");
    await page.keyboard.press(" ");
    await page.waitForTimeout(300);
    say(name, "Space closes", !await page.locator(".job-warnings details").evaluate(e => e.open));
}

async function running(browser) {
    // A slow site of five-kilobyte pages, so that the batch is under way while the box is open
    const site = http.createServer((request, response) => setTimeout(() => {
        response.writeHead(200, { "content-type": "text/html" });
        response.end(`<h1>Page ${request.url}</h1><p>${"Words of a page. ".repeat(40)}</p><a href="/">Home</a>`);
    }, 1200));
    await new Promise(resolve => site.listen(5135, "127.0.0.1", resolve));
    const page = await browser.newPage({ viewport: { width: 1440, height: 900 } });
    await go(page, `${many}/api-keys`);
    await page.getByRole("button", { name: "Issue key", exact: true }).click();
    await page.locator("dialog[open] input").first().fill(`F27 QA ${Date.now()}`);
    await page.waitForTimeout(500);
    await page.locator("dialog[open] button[type=submit]").click();
    const key = (await page.locator(".key-secret-value").textContent()).trim();
    const started = await fetch(`${many}/api/v1/batches`, {
        method: "POST", headers: { authorization: `Bearer ${key}`, "content-type": "application/json" },
        body: JSON.stringify({ urls: Array.from({ length: 80 }, (_, i) => `http://127.0.0.1:5135/p${i}`) })
    });
    const job = await started.json();
    say("batch", started.status, started.ok ? "" : JSON.stringify(job));
    await go(page, `${many}/jobs/${job.id}`);
    await page.locator(".job-warnings summary").click();
    await page.locator(".job-warning-box").evaluate(e => e.scrollTop = 200);
    const look = async () => ({
        words: (await page.locator(".job-progress-words").textContent()).trim(),
        ...await page.locator(".job-warnings details").evaluate(e =>
            ({ open: e.open, at: e.querySelector(".job-warning-box").scrollTop }))
    });
    for (let i = 0; i < 4; i++) {
        say("running", JSON.stringify(await look()));
        if (i === 1) await page.screenshot({ path: `${out}/job-running-open-1440-light.png` });
        await page.waitForTimeout(5000);
    }
    await page.close();
    site.close();
}

// The expired job is the oldest of the list, so it scrolls down to it
async function expired(browser) {
    for (const width of [1440, 1024, 768]) {
        const page = await browser.newPage({ viewport: { width, height: heights[width] } });
        await go(page, `${many}/jobs`);
        const row = page.locator("main tr", { has: page.locator(".job-expired") }).first();
        for (let i = 0; i < 40 && !await row.count(); i++) {
            await page.mouse.move(width * 0.6, heights[width] * 0.6);
            await page.mouse.wheel(0, 500);
            await page.waitForTimeout(400);
        }
        say(width, "expired row, name wide",
            await row.locator("a.job-link").evaluate(a => a.getBoundingClientRect().width));
        await page.screenshot({ path: `${out}/list-expired-${width}-light.png` });
        if (width === 1440) {
            await go(page, many + await row.locator("a.job-link").getAttribute("href"));
            await check(page, "job-expired-1440-light");
        }
        await page.close();
    }
}

(async () => {
    fs.mkdirSync(out, { recursive: true });
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH });
    const links = {};
    await views(browser, async (page, width, size) => {
        if (width !== 390) {
            await go(page, `${one}/jobs`);
            await check(page, `list-one-${size}`);
            await listFacts(page, `list-one-${size}`);
            say(`list-one-${size}`, "contrast", await contrast(page));
            for (const [what, part] of [["none", "docs.example"]]) {
                links[what] ??= await page.locator("a.job-link", { hasText: part }).first().getAttribute("href");
            }
        }
        await go(page, one + warned);
        await check(page, `job-one-${size}`);
        say(`job-one-${size}`, await places(page), "contrast", await contrast(page));
        await go(page, one + links.none);
        await check(page, `job-none-${size}`);
        say(`job-none-${size}`, "blocks", await page.locator(".job-warnings").count());
        if (!many) return;
        if (width !== 390) {
            await go(page, `${many}/jobs`);
            await check(page, `list-many-${size}`);
            await listFacts(page, `list-many-${size}`);
        }
        await go(page, many + warned);
        await check(page, `job-many-closed-${size}`);
        say(`job-many-closed-${size}`, await places(page));
        await page.locator(".job-warnings summary").click();
        await page.waitForTimeout(300);
        await check(page, `job-many-open-${size}`);
        say(`job-many-open-${size}`, await places(page));
    });
    if (many) {
        for (const width of [1440, 390]) {
            const page = await browser.newPage({ viewport: { width, height: heights[width] } });
            await go(page, many + warned);
            await keyboard(page, `${width}-light`);
            await page.close();
        }
        await expired(browser);
        await running(browser);
    }
    await browser.close();
})();
