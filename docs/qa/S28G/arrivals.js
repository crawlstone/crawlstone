// Where an ordinary navigation leaves the focus, over a slow line: a screen reader says the heading it lands on.
//   NODE_PATH=$(npm root -g) node docs/qa/S28G/arrivals.js [delay]   (app on 5110)
const q = require("../../../tools/qa/s28g-lib.js");

(async () => {
    const browser = await q.start();
    q.state.delay = Number(process.argv[2] || 75);
    const page = await q.open(browser, "/settings/webhooks");
    const rest = () => page.waitForTimeout(8 * q.state.delay + 1200);
    const tell = async what => {
        await rest();
        console.log(what, "|", page.url().slice(21), "|", (await q.focused(page)).split("\n")[0]);
    };
    const main = name => page.getByRole("navigation", { name: "Main" }).getByRole("link", { name, exact: true });
    const section = name => page.getByRole("navigation", { name: "Setting sections" })
        .getByRole("link", { name, exact: true });

    await tell("deep link into a section");
    await section("Fetching").click();
    await tell("another section");
    await main("Jobs").click();
    await tell("sidebar, by click");
    await page.goBack();
    await tell("back into a section");
    await page.goForward();
    await tell("forward");
    await main("API keys").focus();
    await page.keyboard.press("Enter");
    await tell("sidebar, by Enter");
    await page.evaluate(() => Blazor.navigateTo("/jobs?status=failed"));
    await tell("to jobs with a filter");
    await page.locator("main button").first().focus();
    await page.evaluate(() => Blazor.navigateTo("/jobs?status=completed"));
    await tell("another filter, a button had the focus");
    await page.goto(q.base + "/settings");
    await q.ready(page);
    await tell("deep link to /settings");
    await page.context().close();
    await q.stop(browser);
})();
