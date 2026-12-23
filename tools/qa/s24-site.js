// A site with the pages the playground has to stand: huge, slow, hostile, refused, right to left.
//   node tools/qa/s24-site.js [port]
// It stands in for a language model too: `Crawlstone__Llm__BaseUrl=http://127.0.0.1:<port>/v1
// Crawlstone__Llm__Model=stand-in`.
// Crawlstone visits it once its address is among `Crawlstone__Fetching__AllowedPrivateHosts__0=127.0.0.1:<port>`.
const http = require("http");

const page = (title, body) => `<!doctype html><html><head><title>${title}</title></head><body><main>${body}</main></body></html>`;
const words = "Holz aus dem Pinzgau, gesägt und getrocknet, in Brettern von vier Metern. ";

const pages = {
    "/big": () => page("Big", `<h1>Big</h1>${`<p>${words.repeat(5)}</p>`.repeat(8000)}`),
    "/links": () => page("Links", `<h1>Links</h1><p>${words}</p>${
        Array.from({ length: 10000 }, (_, n) => `<a href="/page-${n}">Page ${n}</a> `).join("")}`),
    "/hostile": () => page("&lt;img src=x onerror=window.pwned=1&gt;",
        `<h1>Hostile</h1><p>&lt;script&gt;window.pwned=1&lt;/script&gt; ${words.repeat(3)}</p>
         <p><a href="javascript:window.pwned=1">Click</a> <img src="/a.png" alt="&quot;&gt;&lt;img src=x onerror=window.pwned=1&gt;"></p>
         <script>window.pwned=1</script>`),
    "/arabic": () => page("مرحبا بكم في متجر الأخشاب", `<div dir="rtl"><h1>مرحبا</h1><p>${"نبيع الخشب من الجبال. ".repeat(20)}</p></div>`),
    "/empty": () => page("Empty", ""),
};

// Two seconds, so that the wait for the model can be seen
function chat(request, response) {
    let body = "";
    request.on("data", part => body += part);
    request.on("end", () => setTimeout(() => {
        const wantsJson = JSON.parse(body).response_format?.type?.startsWith("json");
        const content = wantsJson
            ? JSON.stringify(body.includes("apple") ? { color: "green" } : { products: [{ name: "Lärchenbrett", price: 12.5 }] })
            : "A dealer from the Pinzgau sells sawn and dried wood.\nBoards come in lengths of four metres.";
        response.setHeader("Content-Type", "application/json");
        response.end(JSON.stringify({
            id: "1", object: "chat.completion", created: 1, model: "stand-in",
            choices: [{ index: 0, finish_reason: "stop", message: { role: "assistant", content } }],
            usage: { prompt_tokens: 100, completion_tokens: 20, total_tokens: 120 } }));
    }, 2000));
}

http.createServer((request, response) => {
    const path = request.url.split("?")[0];
    if (path === "/v1/chat/completions") return chat(request, response);
    if (path === "/slow") return setTimeout(() => response.end(page("Slow", words)), 60000);
    if (path === "/robots.txt") { response.statusCode = 404; return response.end(); }
    if (path === "/refused") response.statusCode = 403;
    response.setHeader("Content-Type", "text/html; charset=utf-8");
    response.end((pages[path] || (() => page("Refused", `<p>${words}</p>`)))());
}).listen(process.argv[2] || 5199, "127.0.0.1");
