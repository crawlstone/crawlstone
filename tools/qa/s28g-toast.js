// A rename, limit change or revoke that fails after Back: the toast, its axe result and whether keys dismiss it.
// The keys' table is locked so the change waits, and its backend is ended once the page was left.
//   NODE_PATH=$(npm root -g) AXE=<axe.min.js> node tools/qa/s28g-toast.js   (app on 5110, database crawlstone_s1)
const q = require("./s28g-lib.js");
const out = ".context/qa/S28G";
const key = "QA 15927";

(async () => {
    const browser = await q.start();
    const cases = [
        ["rename", "Rename", "Rename key", 1440, "light"], ["rename", "Rename", "Rename key", 1440, "dark"],
        ["rename", "Rename", "Rename key", 1024, "light"], ["rename", "Rename", "Rename key", 1024, "dark"],
        ["limit", "Change limit", "Change limit", 1440, "light"], ["limit", "Change limit", "Change limit", 390, "dark"],
        ["revoke", "Revoke key", "Revoke key", 1024, "light"], ["revoke", "Revoke key", "Revoke key", 390, "light"],
        ["rename", "Rename", "Rename key", 390, "light"], ["rename", "Rename", "Rename key", 390, "dark"]];
    for (const [name, item, confirm, width, theme] of cases) {
        q.state.delay = 0;
        const page = await q.open(browser, "/jobs", width, theme);
        const phone = width === 390;
        if (phone) await page.getByRole("button", { name: /menu|sidebar|navigation/i }).first().click();
        await page.getByRole("link", { name: "API keys", exact: true }).click();
        await page.getByRole("button", { name: `Actions for ${key}` }).click();
        await page.getByRole("menuitem", { name: item, exact: true }).click();
        const dialog = page.getByRole("dialog").or(page.getByRole("alertdialog"));
        if (name === "rename") await dialog.getByRole("textbox").fill(`${key} renamed`);
        if (name === "limit") await dialog.getByRole("textbox").fill("17");
        await page.waitForTimeout(500);
        q.state.delay = 250;
        const locker = q.lock("mt_doc_apikey", 8);
        await page.waitForTimeout(700);
        await dialog.getByRole("button", { name: confirm, exact: true }).click();
        await page.waitForTimeout(100);
        await page.goBack();
        await page.waitForTimeout(2000);
        const ended = q.sql("select count(pg_terminate_backend(pid)) from pg_stat_activity " +
            "where datname='crawlstone_s1' and wait_event_type='Lock'");
        await page.waitForTimeout(3000);
        const toast = page.locator(".toast-list li");
        console.log(name, width, theme, "ended", ended, page.url().slice(21), "dialogs", await dialog.count(),
            "toasts", JSON.stringify(await toast.allInnerTexts()));
        await page.screenshot({ path: `${out}/key-failure-${name}-${width}-${theme}.png` });
        await q.axe(page, `toast ${name} ${width} ${theme}`);
        if (await toast.count()) {
            let tabs = 0;
            await page.evaluate(() => document.activeElement.blur());
            while (tabs < 4 && !(await q.focused(page)).includes("Dismiss")) { await page.keyboard.press("Shift+Tab"); tabs++; }
            console.log("  Shift+Tab presses to Dismiss", tabs, await q.focused(page));
            await page.keyboard.press("Enter");
            await page.waitForTimeout(1500);
            console.log("  left", await toast.count(), "focus", await q.focused(page));
        }
        locker.kill();
        await page.context().close();
        console.log("  names", q.sql("select string_agg(data->>'Name', ',') from mt_doc_apikey where data->>'Name' like 'QA 15927%'"));
    }
    await q.stop(browser);
})();
