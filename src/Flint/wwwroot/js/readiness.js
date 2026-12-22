// Whether Flint takes work, asked until it does. Its port is closed for a while between two starts.
const pause = 1_000;

async function isReady() {
    try {
        const answer = await fetch("/health/ready", { cache: "no-store" });
        return answer.ok;
    } catch {
        return false;
    }
}

export async function whenReady() {
    while (!(await isReady())) {
        await new Promise(resolve => setTimeout(resolve, pause));
    }
}
