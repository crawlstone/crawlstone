// The way of a new Crawlstone: setup, the second factor on, a sign-in with a code and one with a recovery code, the
// second factor off, a new password. Run it on an empty database without the fake admin, which lets nobody sign in:
//   Crawlstone__DevelopmentSignIn=false tools/qa/serve.sh 5199 <new database>
//   NODE_PATH=$(npm root -g) node tools/qa/sign-in.js [port] [folder for screenshots]
// It sends ten forms, as many as one address may in a minute, so wait a minute before the next run.
// Set AXE_PATH to axe.min.js to run axe-core on every shot.
const crypto = require("crypto");
const { chromium } = require("playwright");

const base = `http://127.0.0.1:${process.argv[2] || 5199}`;
const out = process.argv[3];
const password = "correct horse battery";
const changed = "another horse battery";
let failed = 0;

function check(name, holds, detail = "") {
    if (!holds) failed++;
    console.log(`${holds ? "ok  " : "FAIL"} ${name}${holds ? "" : ` ${detail}`}`);
}

// RFC 6238, on its own here so that a mistake in the app shows
function codeOf(key, steps = 0) {
    const bits = [...key].map(c => "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567".indexOf(c).toString(2).padStart(5, "0")).join("");
    const bytes = Buffer.from(bits.match(/.{8}/g).map(b => parseInt(b, 2)));
    const counter = Buffer.alloc(8);
    counter.writeBigInt64BE(BigInt(Math.floor(Date.now() / 30000) + steps));
    const hash = crypto.createHmac("sha1", bytes).update(counter).digest();
    return String((hash.readUInt32BE(hash[19] & 15) & 0x7fffffff) % 1e6).padStart(6, "0");
}

async function shoot(page, name) {
    if (!out) return;
    for (const scheme of ["light", "dark"]) {
        await page.emulateMedia({ colorScheme: scheme });
        for (const width of [1440, 390]) {
            await page.setViewportSize({ width, height: 900 });
            await page.waitForTimeout(300);
            await page.screenshot({ path: `${out}/${name}-${scheme}-${width}.png` });
        }
        if (!process.env.AXE_PATH) continue;
        await page.addScriptTag({ path: process.env.AXE_PATH });
        const found = await page.evaluate(async () => (await window.axe.run()).violations
            .filter(v => v.impact === "serious" || v.impact === "critical")
            .map(v => `${v.id}: ${v.nodes.map(n => n.target.join(" ")).join(", ")}`));
        check(`${name} ${scheme} has no axe violation`, found.length === 0, found.join("; "));
    }
    await page.setViewportSize({ width: 1440, height: 900 });
}

(async () => {
    const browser = await chromium.launch({ executablePath: process.env.CHROME_PATH });
    const page = await browser.newPage({ viewport: { width: 1440, height: 900 } });
    page.setDefaultTimeout(8000);
    const errors = [];
    page.on("pageerror", error => errors.push(error.message));
    const path = () => new URL(page.url()).pathname;
    const dialog = page.locator("dialog[open]");
    const press = name => page.getByRole("button", { name, exact: true }).click();
    const signIn = async secret => {
        await page.waitForURL("**/sign-in*");
        await page.getByLabel("Username").fill("maxi");
        await page.getByLabel("Password").fill(secret);
        await press("Sign in");
    };
    const enter = async code => {
        await page.waitForURL("**/sign-in/code");
        await page.getByLabel("Code", { exact: true }).fill(code);
        await press("Sign in");
        await page.waitForLoadState();
    };

    await page.goto(`${base}/jobs`);
    check("a new Crawlstone asks for the admin", path() === "/setup", path());
    await shoot(page, "setup");
    await page.getByLabel("Username").fill("maxi");
    await page.getByLabel("Password", { exact: true }).fill(password);
    await page.getByLabel("Repeat password").fill(password);
    await press("Create account");
    await page.waitForURL(`${base}/`);
    check("the new admin is in the dashboard", path() === "/");

    await page.goto(`${base}/account`);
    await page.getByRole("button", { name: "Turn on", exact: true }).waitFor();
    await shoot(page, "account");
    await press("Turn on");
    await dialog.waitFor();
    await shoot(page, "turn-on");
    const key = await dialog.locator(".second-factor-key code").textContent();

    await dialog.getByLabel("Code", { exact: true }).fill("000000");
    await dialog.getByLabel("Your password").fill(password);
    await dialog.getByRole("button", { name: "Turn on", exact: true }).click();
    await dialog.locator(".form-field-error").waitFor();
    check("a wrong code turns nothing on", true);
    await dialog.getByLabel("Code", { exact: true }).fill(codeOf(key));
    await dialog.getByLabel("Your password").fill("not my password");
    await dialog.getByRole("button", { name: "Turn on", exact: true }).click();
    await dialog.getByText("This isn't your password.").waitFor();
    check("a wrong password turns nothing on", true);
    await dialog.getByLabel("Your password").fill(password);
    await dialog.getByLabel("Code", { exact: true }).fill(codeOf(key));
    await dialog.getByRole("button", { name: "Turn on", exact: true }).click();
    const codes = (await dialog.locator(".recovery-codes-value").textContent()).trim().split(" ");
    check("there are eight recovery codes", codes.length === 8, codes.length);
    await shoot(page, "recovery");
    await dialog.getByRole("button", { name: "Copy", exact: true }).click();
    await dialog.getByRole("button", { name: "I have stored it", exact: true }).click();

    await signIn(password);
    await page.waitForURL("**/sign-in/code");
    await page.goto(`${base}/account`);
    check("the password alone opens nothing", path() === "/sign-in", path());
    await page.goto(`${base}/sign-in/code`);
    await enter("000000");
    check("a wrong code is refused", await page.locator(".form-field-error").count() === 1);
    await shoot(page, "code");
    const code = codeOf(key);
    await enter(code);
    await page.waitForURL("**/account");
    check("a right code goes where the browser wanted to", true);

    // Not while the circuit starts, which would fail without its cookie
    await page.waitForLoadState("networkidle");
    await page.locator("h1").waitFor();
    await page.context().clearCookies();
    await page.goto(`${base}/jobs`);
    await shoot(page, "sign-in");
    await signIn(password);
    await enter(code);
    check("the same code doesn't count twice", path() === "/sign-in/code", path());
    await enter(codes[0].toUpperCase());
    await page.waitForURL("**/jobs");
    check("a recovery code signs in", true);

    await page.goto(`${base}/account`);
    await page.getByText("7 recovery codes are left.").waitFor();
    await shoot(page, "account-on");
    await press("Turn off");
    await dialog.getByLabel("Code", { exact: true }).fill(codes[0]);
    await dialog.getByRole("button", { name: "Turn off", exact: true }).click();
    await dialog.locator(".form-field-error").waitFor();
    check("a used recovery code turns nothing off", true);
    await shoot(page, "turn-off");
    await dialog.getByLabel("Code", { exact: true }).fill(codes[1]);
    await dialog.getByRole("button", { name: "Turn off", exact: true }).click();
    await signIn(password);
    await page.waitForURL("**/account");
    check("without the second factor the password is enough", true);

    await page.goto(`${base}/account`);
    await page.getByLabel("Current password").fill(password);
    await page.getByLabel("New password", { exact: true }).fill(changed);
    await page.getByLabel("Repeat new password").fill(changed);
    await press("Change password");
    await signIn(password);
    await page.waitForLoadState();
    check("the old password is refused", await page.locator(".form-field-error").count() === 1);
    await signIn(changed);
    await page.waitForURL("**/account");
    check("the new password signs in", true);

    check("no script failed", errors.length === 0, errors.join("; "));
    await browser.close();
    process.exit(failed ? 1 : 0);
})().catch(error => { console.log(`FAIL ${error.message}`); process.exit(1); });
