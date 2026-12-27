// Takes docs/public/activity-dark.png, the README's picture of Activity, from a running instance with demo data:
//   NODE_PATH=<folder with playwright> node scripts/qa/readme-shot.js [port]
// Start it as docs/development.md says, on a new database and with --seed-demo-requests=9000 as well. The seed's proxies
// don't exist, so Activity warns about them: don't commit a picture with that warning.
const path = require("path");
const { chromium } = require("playwright");

const base = `http://127.0.0.1:${process.argv[2] || 5199}`;
const target = path.join(__dirname, "../../docs/public/activity-dark.png");

(async () => {
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH });
    const page = await browser.newPage({ viewport: { width: 1440, height: 900 }, deviceScaleFactor: 2, colorScheme: "dark" });

    await page.goto(base, { waitUntil: "networkidle" });
    await page.getByText("Running jobs").waitFor();
    await page.getByText(/requests in the last 24 hours/).first().waitFor();
    await page.waitForTimeout(500);

    await page.screenshot({ path: target });
    await browser.close();
    console.log(target);
})().catch(error => {
    console.error(error);
    process.exit(1);
});
