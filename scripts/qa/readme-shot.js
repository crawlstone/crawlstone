// Takes docs/public/playground-dark.png, the README's picture of the Playground with a finished scrape:
//   scripts/qa/serve.sh 5199 <database>
//   NODE_PATH=$(npm root -g) node scripts/qa/readme-shot.js [port]
// It scrapes a real page, so it needs the internet.
const path = require("path");
const { chromium } = require("playwright");

const base = `http://127.0.0.1:${process.argv[2] || 5199}`;
const target = path.join(__dirname, "../../docs/public/playground-dark.png");
const request = new URLSearchParams({ url: "https://en.wikipedia.org/wiki/Web_crawler", formats: "markdown,links,screenshot" });

(async () => {
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH });
    const page = await browser.newPage({ viewport: { width: 1280, height: 800 }, deviceScaleFactor: 1.5, colorScheme: "dark" });

    await page.goto(`${base}/playground?${request}`, { waitUntil: "networkidle" });
    await page.getByRole("button", { name: "Scrape", exact: true }).click();
    await page.getByRole("tab", { name: "Markdown" }).waitFor({ timeout: 45000 });
    await page.getByRole("button", { name: "Show source" }).waitFor();
    await page.evaluate(() => document.activeElement.blur());
    await page.waitForTimeout(500);

    await page.screenshot({ path: target });
    await browser.close();
    console.log(target);
})().catch(error => {
    console.error(error);
    process.exit(1);
});
