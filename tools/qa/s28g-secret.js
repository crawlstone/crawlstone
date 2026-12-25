// The webhook signing secret: none that can be read (spoil the stored value, then start the app), its rotate dialog, events that wait for it, and "changed it after you".
// It rotates the secret of the database.
//   NODE_PATH=$(npm root -g) AXE=<axe.min.js> node tools/qa/s28g-secret.js <id of a job with a webhook>
//   (app on 5110, database crawlstone_s1)
const q = require("./s28g-lib.js");
const out = ".context/qa/S28G";
const job = process.argv[2];
const row = "[data-path='Webhooks:SigningSecret']";
const themes = [[1440, "light"], [1440, "dark"], [1024, "light"], [1024, "dark"], [390, "light"], [390, "dark"]];

(async () => {
    const browser = await q.start();
    q.state.delay = 75;
    let page = await q.open(browser, "/settings/webhooks");
    const dialog = () => page.getByRole("dialog").or(page.getByRole("alertdialog"));
    const settle = () => page.waitForTimeout(1500);
    console.log("row without a secret:", JSON.stringify(await page.locator(row).innerText()));
    await page.context().close();

    for (const [width, theme] of themes) {
        page = await q.open(browser, "/settings/webhooks", width, theme);
        const rotate = page.locator(row).getByRole("button", { name: /Rotate secret/ });
        await rotate.focus();
        await page.keyboard.press("Enter");
        await settle();
        console.log(width, theme, JSON.stringify(await dialog().innerText()), "focus", await q.focused(page));
        const order = [];
        for (let i = 0; i < 4; i++) { await page.keyboard.press("Tab"); order.push(await q.focused(page)); }
        console.log("  tab", order.join(", "));
        await page.screenshot({ path: `${out}/rotate-none-${width}-${theme}.png` });
        await q.axe(page, `rotate ${width} ${theme}`);
        await page.keyboard.press("Escape");
        await settle();
        console.log("  after escape", await dialog().count(), await q.focused(page));
        await q.axe(page, `webhooks settings ${width} ${theme}`);
        await page.screenshot({ path: `${out}/webhooks-none-${width}-${theme}.png` });

        await page.goto(`${q.base}/jobs/${job}`);
        await q.ready(page);
        console.log("  deliveries", JSON.stringify((await page.locator("main").innerText()).split("Webhook deliveries")[1]),
            "overflow", await page.evaluate(() => document.documentElement.scrollWidth - innerWidth));
        await page.screenshot({ path: `${out}/deliveries-none-${width}-${theme}.png`, fullPage: true });
        await q.axe(page, `deliveries ${width} ${theme}`);
        await page.context().close();
    }

    // changed after you: the first tab saves, a second one rotates
    for (const [width, theme] of [[1440, "dark"], [1024, "light"], [390, "light"]]) {
        page = await q.open(browser, "/settings/webhooks", width, theme);
        const first = page;
        const rotate = async p => {
            page = p;
            await p.locator(row).getByRole("button", { name: /Rotate secret/ }).click();
            await settle();
            await dialog().getByRole("button", { name: "Rotate secret", exact: true }).click();
            await settle();
            await p.keyboard.press("Tab");
            const store = dialog().getByRole("button", { name: "I have stored it" });
            await dialog().getByRole("button", { name: "Copy" }).click();
            await settle();
            console.log("  new secret dialog", JSON.stringify((await dialog().innerText()).split("\n").filter(Boolean).filter(l => l.length < 90)));
            await store.click();
            await settle();
        };
        await rotate(first);
        console.log("first", JSON.stringify(await first.locator(row).innerText()));
        const second = await q.open(browser, "/settings/webhooks", width, theme);
        await rotate(second);
        await first.waitForTimeout(2500);
        page = first;
        console.log(width, "after other", JSON.stringify(await first.locator(row).innerText()));
        await first.screenshot({ path: `${out}/setting-overtaken-${width}-${theme}.png` });
        await q.axe(first, `overtaken ${width} ${theme}`);
        await first.context().close();
        await second.context().close();
    }
    await q.stop(browser);
})();
