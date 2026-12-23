// Whether Crawlstone takes work, asked until it does. Its port is closed for a while between two starts.
const pause = 1_000;

async function isReady() {
    try {
        const answer = await fetch("/health/ready", { cache: "no-store" });
        return answer.ok;
    } catch {
        return false;
    }
}

/** Resolves to true once Crawlstone is ready, or to false when the signal ends the wait. */
export async function whenReady(signal) {
    while (!signal?.aborted) {
        if (await isReady()) return !signal?.aborted;
        await new Promise(resolve => setTimeout(resolve, pause));
    }

    return false;
}
