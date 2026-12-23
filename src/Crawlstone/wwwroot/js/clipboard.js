// Crawlstone.Components.Ui's clipboard access. CodeBlock imports
// it lazily and disposes it with itself; nothing else lives here.

// Resolves true once the text is on the clipboard, false when the browser refuses (no permission, insecure context)
export async function writeText(text) {
    try {
        await navigator.clipboard.writeText(text);
        return true;
    } catch {
        return false;
    }
}
