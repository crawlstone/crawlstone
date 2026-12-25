// Settings over a slow line: "changed it after you", a save refused by Enter, the step from /settings and its search.
// It changes the signing secret and saves Fetching settings.
//   NODE_PATH=$(npm root -g) AXE=<axe.min.js> node tools/qa/s28g-settings.js   (app on 5110)
const q = require("./s28g-lib.js");
const out = ".context/qa/S28G";
const secret = "[data-path='Webhooks:SigningSecret']";

(async () => {
    const browser = await q.start();
    const settle = p => p.waitForTimeout(1500);
    q.state.delay = 75;
    const replace = async (p, value) => {
        await p.locator(secret).getByRole("button", { name: /^(Replace|Set value)/ }).click();
        await settle(p);
        await p.locator(secret).locator("input").pressSequentially(value, { delay: 40 });
        await p.keyboard.press("Enter");
        await settle(p);
    };
    for (const [width, theme] of [[1440, "light"], [1440, "dark"], [1024, "light"], [1024, "dark"], [390, "light"]]) {
        const first = await q.open(browser, "/settings/webhooks", width, theme);
        await replace(first, `first-secret-of-enough-length-${width}-${theme}`);
        console.log(width, theme, "after own save", JSON.stringify(await first.locator(secret).innerText()),
            "focus", await q.focused(first));
        const second = await q.open(browser, "/settings/webhooks", width, theme);
        await replace(second, `second-secret-of-enough-length-${width}-${theme}`);
        await first.waitForTimeout(2500);
        console.log("  after the other", JSON.stringify(await first.locator(secret).innerText()));
        await first.screenshot({ path: `${out}/setting-overtaken-${width}-${theme}.png` });
        await q.axe(first, `overtaken ${width} ${theme}`);
        await first.context().close();
        await second.context().close();

        const page = await q.open(browser, "/settings/fetching", width, theme);
        for (const [label, bad] of [["Fetches per host", "0"], ["Gap per host (ms)", "abc"]]) {
            const field = page.getByRole("textbox", { name: label });
            await field.fill(bad);
            await field.press("Enter");
            await settle(page);
            const row = page.locator(".setting", { has: field });
            console.log("  refused", label, "focus", await q.focused(page), "invalid",
                await field.getAttribute("aria-invalid"), "value", await field.inputValue());
            await page.keyboard.press("Tab");
            const one = await q.focused(page);
            await page.keyboard.press("Tab");
            console.log("    tab", one, "then", await q.focused(page));
        }
        await page.getByRole("textbox", { name: "Fetches per host" }).focus();
        await page.getByRole("textbox", { name: "Fetches per host" }).press("Enter");
        await settle(page);
        await page.screenshot({ path: `${out}/setting-refused-${width}-${theme}.png` });
        await q.axe(page, `refused ${width} ${theme}`);
        await page.context().close();
    }

    for (const delay of [75, 400]) {
        q.state.delay = delay;
        const page = await q.open(browser, "/jobs");
        await page.getByRole("navigation", { name: "Main" }).getByRole("link", { name: "Settings" }).click();
        await page.waitForTimeout(8 * delay + 1500);
        console.log(delay, "sidebar ->", page.url().slice(21));
        await page.goBack();
        await page.waitForTimeout(8 * delay + 1500);
        console.log(delay, "back ->", page.url().slice(21));

        // a search typed at once, before the first section could be named
        await page.getByRole("navigation", { name: "Main" }).getByRole("link", { name: "Settings" }).click();
        const search = page.getByRole("searchbox", { name: "Search all settings" });
        await search.waitFor();
        await search.pressSequentially("timeout", { delay: 70 });
        await page.waitForTimeout(8 * delay + 2000);
        console.log(delay, "typed at once:", await search.inputValue(), page.url().slice(21), await q.focused(page));
        await search.fill("");
        await page.waitForTimeout(8 * delay + 2000);
        console.log(delay, "cleared:", JSON.stringify(await search.inputValue()), page.url().slice(21));
        await search.pressSequentially("secret", { delay: 110 });
        await page.waitForTimeout(8 * delay + 2000);
        console.log(delay, "typed again:", await search.inputValue(), page.url().slice(21));
        await page.getByRole("navigation", { name: "Main" }).getByRole("link", { name: "Settings" }).click();
        await page.waitForTimeout(8 * delay + 2000);
        console.log(delay, "sidebar while searching ->", page.url().slice(21), JSON.stringify(await search.inputValue()));
        await page.context().close();
    }
    for (const [width, theme] of [[1440, "light"], [1024, "dark"], [390, "light"]]) {
        q.state.delay = 0;
        const page = await q.open(browser, "/settings", width, theme);
        console.log(width, "open /settings ->", page.url().slice(21),
            await page.locator("[aria-current=page]").allInnerTexts());
        await page.screenshot({ path: `${out}/settings-first-${width}-${theme}.png` });
        await q.axe(page, `first section ${width} ${theme}`);
        await page.getByRole("searchbox").fill("nothing matches this");
        await settle(page);
        console.log("  empty search", JSON.stringify((await page.locator("main").innerText()).slice(-120)));
        await q.axe(page, `empty search ${width} ${theme}`);
        await page.context().close();
    }
    await q.stop(browser);
})();
