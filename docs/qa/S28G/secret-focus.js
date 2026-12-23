// UX28G-3, counted: where the focus is once a secret was saved, by Enter and by Save, over a slow line. It changes the
// signing secret of the database.   NODE_PATH=$(npm root -g) node docs/qa/S28G/secret-focus.js [tries]   (app on 5110)
const q = require("../../../tools/qa/s28g-lib.js");
const tries = Number(process.argv[2] || 10);

(async () => {
    const browser = await q.start();
    for (const delay of (process.argv[3] || "0,75,250,400").split(",").map(Number)) {
        q.state.delay = delay;
        const page = await q.open(browser, "/settings/webhooks");
        const row = page.locator("[data-path='Webhooks:SigningSecret']");
        const rest = () => page.waitForTimeout(8 * delay + 1200);
        for (const by of ["Enter", "Save"]) {
            const landed = {};
            for (let i = 0; i < tries; i++) {
                await row.getByRole("button", { name: /^(Replace|Set value)/ }).click();
                await rest();
                await row.locator("input").pressSequentially(`fake-secret-${delay}-${by}-${i}-${Date.now()}`, { delay: 10 });
                if (by === "Enter") await page.keyboard.press("Enter");
                else await row.getByRole("button", { name: "Save" }).click();
                await rest();
                const at = (await q.focused(page)).startsWith('BUTTON "Replace') ? "Replace" : (await q.focused(page)).slice(0, 12);
                landed[at] = (landed[at] || 0) + 1;
            }
            console.log(delay, by, "of", tries, JSON.stringify(landed));
        }
        await page.context().close();
    }
    await q.stop(browser);
})();
