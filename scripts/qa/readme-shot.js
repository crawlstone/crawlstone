// Takes the README's pictures, docs/public/playground-dark.png and activity-dark.png, from a running instance with demo data:
//   NODE_PATH=<folder with playwright> node scripts/qa/readme-shot.js [port]
// Start it as docs/development.md says, on a new database and with --seed-demo-requests=9000 as well. The seed's proxies
// don't exist, so Activity warns about them: don't commit a picture with that warning.
// The Playground scrapes a real page, so it needs the internet.
const path = require("path");
const { chromium } = require("playwright");

const base = `http://127.0.0.1:${process.argv[2] || 5199}`;
const pictures = path.join(__dirname, "../../docs/public");
const request = new URLSearchParams({ url: "https://en.wikipedia.org/wiki/Web_crawler", formats: "markdown,links,screenshot" });

const shots = {
    "playground-dark.png": async page => {
        await page.goto(`${base}/playground?${request}`, { waitUntil: "networkidle" });
        await page.getByRole("button", { name: "Scrape", exact: true }).click();
        await page.getByRole("tab", { name: "Markdown" }).waitFor({ timeout: 45000 });
        await page.getByRole("button", { name: "Show source" }).waitFor();
        await page.evaluate(() => document.activeElement.blur());
    },
    "activity-dark.png": async page => {
        await page.goto(base, { waitUntil: "networkidle" });
        await page.getByText("Running jobs").waitFor();
        await page.getByText(/requests in the last 24 hours/).first().waitFor();
    },
};

(async () => {
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH });
    const page = await browser.newPage({ viewport: { width: 1440, height: 900 }, deviceScaleFactor: 2, colorScheme: "dark" });

    for (const [name, open] of Object.entries(shots)) {
        await open(page);
        await page.waitForTimeout(500);
        await page.screenshot({ path: path.join(pictures, name) });
        console.log(path.join(pictures, name));
    }

    await browser.close();
})().catch(error => {
    console.error(error);
    process.exit(1);
});
