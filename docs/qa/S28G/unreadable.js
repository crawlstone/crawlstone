// The rotate dialog of a secret that can't be read, and a rotation by another tab under this one's own. Spoil the
// stored value first, then start the app. It rotates the secret of the database.
//   NODE_PATH=$(npm root -g) AXE=<axe.min.js> node docs/qa/S28G/unreadable.js   (app on 5110)
const q = require("../../../tools/qa/s28g-lib.js");
const out = "docs/qa/S28G";
const themes = [[1440, "light"], [1440, "dark"], [1024, "light"], [1024, "dark"], [390, "light"], [390, "dark"]];

(async () => {
    const browser = await q.start();
    q.state.delay = 75;
    const settle = page => page.waitForTimeout(1800);
    const row = page => page.locator("[data-path='Webhooks:SigningSecret']");
    const dialog = page => page.getByRole("dialog").or(page.getByRole("alertdialog"));
    const axe = async (page, name) => { if (process.env.AXE) await q.axe(page, name); };
    for (const [width, theme] of themes) {
        const page = await q.open(browser, "/settings/webhooks", width, theme);
        await row(page).getByRole("button", { name: /Rotate secret/ }).click();
        await settle(page);
        console.log(width, theme, JSON.stringify(await dialog(page).innerText()));
        await page.screenshot({ path: `${out}/rotate-none-${width}-${theme}.png` });
        if (width !== 390) await page.screenshot({ path: `${out}/rotate-without-secret-${width}-${theme}.png` });
        await axe(page, `rotate ${width} ${theme}`);
        await page.context().close();
    }
    const rotate = async page => {
        await row(page).getByRole("button", { name: /Rotate secret/ }).click();
        await settle(page);
        await dialog(page).getByRole("button", { name: "Rotate secret", exact: true }).click();
        await settle(page);
        await dialog(page).getByRole("button", { name: "Copy" }).click();
        await settle(page);
        await dialog(page).getByRole("button", { name: "I have stored it" }).click();
        await settle(page);
    };
    for (const [width, theme] of themes.slice(0, 5)) {
        const first = await q.open(browser, "/settings/webhooks", width, theme);
        await rotate(first);
        console.log(width, theme, "after own", JSON.stringify(await row(first).innerText()),
            "focus", (await q.focused(first)).split("\n")[0]);
        const second = await q.open(browser, "/settings/webhooks", width, theme);
        await rotate(second);
        await first.waitForTimeout(2500);
        console.log("  after the other", JSON.stringify(await row(first).innerText()));
        await first.screenshot({ path: `${out}/setting-overtaken-${width}-${theme}.png` });
        await axe(first, `overtaken ${width} ${theme}`);
        await first.context().close();
        await second.context().close();
    }
    await q.stop(browser);
})();
