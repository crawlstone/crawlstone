// Saves a text the server streams. As plain bytes: the browser must never open a fetched page as one
// of Crawlstone's own.
export async function save(name, stream) {
    const content = new Blob([await stream.arrayBuffer()], { type: "application/octet-stream" });
    const address = URL.createObjectURL(content);
    const link = document.createElement("a");
    link.href = address;
    link.download = name;
    link.click();

    // Once the browser has begun to save it
    setTimeout(() => URL.revokeObjectURL(address), 1000);
}
