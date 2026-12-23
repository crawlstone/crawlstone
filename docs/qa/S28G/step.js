// UX28G-2 and UX28G-3 over a slow line, counted: NODE_PATH=$(npm root -g) node docs/qa/S28G/step.js [tries]   (app on 5110)
const q = require("../../../tools/qa/s28g-lib.js");
const tries = Number(process.argv[2] || 10);
const nav = (page, name) => page.getByRole("navigation", { name: "Main" }).getByRole("link", { name }).click();

(async () => {
    const browser = await q.start();
    for (const delay of [0, 75, 250, 400]) {
        q.state.delay = delay;
        const page = await q.open(browser, "/jobs");
        const rest = () => page.waitForTimeout(8 * delay + 1500);
        const count = { whole: 0, focusKept: 0, step: 0, headingOnArrival: 0, deep: 0, back: 0, again: 0, late: 0 };
        const lost = [];
        for (let i = 0; i < tries; i++) {
            const search = page.getByRole("searchbox", { name: "Search all settings" });
            await nav(page, "Settings");
            await search.waitFor();
            await search.pressSequentially("timeout", { delay: 70 });
            await rest();
            const value = await search.inputValue();
            if (value === "timeout") count.whole++; else lost.push(value);
            if ((await q.focused(page)).startsWith("INPUT")) count.focusKept++;
            // RF31-2: clear the search, type again
            await search.fill("");
            await rest();
            await search.pressSequentially("secret", { delay: 110 });
            await rest();
            if (await search.inputValue() === "secret") count.again++;

            // nothing typed: the step names the section, and the heading has the focus
            await nav(page, "Jobs");
            await rest();
            await nav(page, "Settings");
            await rest();
            if (page.url().endsWith("/settings/fetching") || /\/settings\/\w+$/.test(page.url())) count.step++;
            if ((await q.focused(page)).startsWith("H1")) count.headingOnArrival++;
            await page.goBack();
            await rest();
            if (page.url().endsWith("/jobs")) count.back++;
            await nav(page, "Jobs");
            await rest();
        }
        console.log(delay, "of", tries, JSON.stringify(count), "lost:", JSON.stringify(lost));
        await page.context().close();
    }
    await q.stop(browser);
})();
