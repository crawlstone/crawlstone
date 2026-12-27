// The form for a new key: what is wrong shows on submit, takes the focus, and goes while typing, never on leaving a
// field, so the button stays under the click. It issues one key.
//   NODE_PATH=$(npm root -g) node scripts/qa/validation.js [port]
const { chromium } = require("playwright");

const base = `http://127.0.0.1:${process.argv[2] || 5080}`;
let failed = 0;

function check(name, holds, detail = "") {
    if (!holds) failed++;
    console.log(`${holds ? "ok  " : "FAIL"} ${name}${holds ? "" : ` ${detail}`}`);
}

(async () => {
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH });
    const page = await browser.newPage({ viewport: { width: 1440, height: 900 } });
    const errors = [];
    page.on("pageerror", error => errors.push(error.message));
    await page.goto(`${base}/api-keys?action=issue`);

    const dialog = page.locator("dialog");
    const name = dialog.getByLabel("Name");
    const limit = dialog.getByLabel("Requests per minute");
    const submit = dialog.getByRole("button", { name: "Issue key", exact: true });
    const problems = dialog.locator(".form-field-error");
    const isFocused = field => field.evaluate(element => element === document.activeElement);
    const settle = () => page.waitForTimeout(500);
    await submit.waitFor();
    await settle();

    await name.focus();
    await limit.focus();
    await settle();
    check("leaving an empty field says nothing", await problems.count() === 0);

    await limit.fill("many");
    await submit.click();
    await settle();
    check("the submit names both fields", await problems.count() === 2, `${await problems.count()}`);
    check("the first wrong field has the focus", await isFocused(name));

    await name.pressSequentially(`validation ${Date.now().toString(36)}`);
    await settle();
    check("the message goes while typing", await problems.count() === 1, `${await problems.count()}`);

    await submit.click();
    await settle();
    check("the focus skips the field that is right", await isFocused(limit));

    await limit.fill("0");
    await submit.click();
    await settle();
    check("the Engine's refusal shows under its field",
        (await problems.allTextContents()).join().includes("between 1 and"), (await problems.allTextContents()).join());
    check("and has the focus", await isFocused(limit));

    await limit.fill("5");
    await submit.click();
    const issued = await dialog.locator(".key-secret-value").waitFor({ timeout: 8000 }).then(() => true, () => false);
    check("one click after the correction issues the key", issued);
    check("no script failed", errors.length === 0, errors.join());

    await browser.close();
    process.exit(failed ? 1 : 0);
})();
