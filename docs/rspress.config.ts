import path from "node:path";
import { defineConfig } from "@rspress/core";
import { dokployTemplate } from "./dokploy-template";

const repository = "https://github.com/crawlstone/crawlstone";

// `./build.sh Docs` sets both: the version it builds, and all of them with the newest first. `npm run build` has neither
const version = process.env.DOCS_VERSION;
const versions = process.env.DOCS_VERSIONS?.split(" ") ?? [];
const pathOf = (v: string) => (v === versions[0] ? "/" : `/${v}/`);

export default defineConfig({
  root: ".",
  base: version ? pathOf(version) : "/",
  siteOrigin: "https://docs.crawlstone.com",
  title: "Crawlstone",
  description: "Turn web pages into content a language model can read, on your own server.",
  icon: "/favicon.ico",
  logo: { light: "/wordmark-on-light.svg", dark: "/wordmark-on-dark.svg" },
  // The picture of a shared link. Its address is a full one, or chats don't load it
  head: [
    ["meta", { property: "og:image", content: "https://docs.crawlstone.com/social.png" }],
    ["meta", { property: "og:image:width", content: "1200" }],
    ["meta", { property: "og:image:height", content: "630" }],
    ["meta", { property: "og:image:alt", content: "Crawlstone Docs. Ember, a spider of stone, sits before the glow of lava." }],
    ["meta", { name: "twitter:card", content: "summary_large_image" }],
  ],
  globalStyles: path.join(import.meta.dirname, "styles/site.css"),
  route: {
    // The first four are no pages; the last two are for who works on Crawlstone and stay off the site
    exclude: ["*.ts", "components/**", "node_modules/**", "doc_build/**", "backlog.md", "ui-rules.md"],
  },
  builderConfig: { source: { define: { DOKPLOY_TEMPLATE: JSON.stringify(dokployTemplate()) } } },
  themeConfig: {
    nav: [
      { text: "Install", link: "/self-hosting", activeMatch: "/(self-hosting|install/)" },
      { text: "Dashboard", link: "/dashboard/" },
      { text: "API", link: "/api", activeMatch: "/(api$|api/|connect/|migrate-from-firecrawl)" },
      // Full addresses, or Rspress puts the base of this version before them
      ...(version
        ? [{ text: version, items: versions.map((v) => ({ text: v, link: `https://docs.crawlstone.com${pathOf(v)}` })) }]
        : []),
    ],
    // A new page needs a line here. The group of the open page unfolds by itself
    sidebar: {
      "/": [
        {
          text: "Install",
          collapsed: true,
          items: [
            { text: "Quick install", link: "/self-hosting" },
            { text: "Dokploy", link: "/install/dokploy" },
            { text: "Coolify", link: "/install/coolify" },
            { text: "Docker Compose", link: "/install/compose" },
            { text: "Any other tool", link: "/install/services" },
            { text: "Reverse proxy", link: "/install/reverse-proxy" },
            { text: "First steps", link: "/install/first-steps" },
          ],
        },
        {
          text: "Run",
          collapsed: true,
          items: [
            { text: "Configuration", link: "/configuration" },
            { text: "Operations", link: "/operations" },
          ],
        },
        {
          text: "Dashboard",
          collapsed: true,
          items: [
            { text: "Overview", link: "/dashboard/" },
            { text: "Playground", link: "/dashboard/playground" },
            { text: "Jobs", link: "/dashboard/jobs" },
            { text: "Activity and logs", link: "/dashboard/activity" },
            { text: "API keys", link: "/dashboard/api-keys" },
            { text: "Proxies", link: "/dashboard/proxies" },
            { text: "Settings", link: "/dashboard/settings" },
            { text: "Sign-in", link: "/dashboard/sign-in" },
          ],
        },
        {
          text: "API",
          collapsed: true,
          items: [
            { text: "Overview", link: "/api" },
            { text: "Scrape", link: "/api/scrape" },
            { text: "Search", link: "/api/search" },
            { text: "Crawl, batch and map", link: "/api/crawl" },
            { text: "Webhooks", link: "/api/webhooks" },
            { text: "Switch from Firecrawl", link: "/migrate-from-firecrawl" },
          ],
        },
        {
          text: "Connect",
          collapsed: true,
          items: [
            { text: "n8n", link: "/connect/n8n" },
            { text: "Open WebUI", link: "/connect/open-webui" },
            { text: "Hermes Agent", link: "/connect/hermes" },
          ],
        },
        {
          text: "Contribute",
          collapsed: true,
          items: [
            { text: "Development", link: "/development" },
            { text: "Architecture", link: "/architecture" },
            { text: "Third-party notices", link: "/third-party-notices" },
          ],
        },
      ],
    },
    socialLinks: [{ icon: "github", mode: "link", content: repository }],
    editLink: { docRepoBaseUrl: `${repository}/tree/main/docs` },
  },
});
