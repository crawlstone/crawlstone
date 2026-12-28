import path from "node:path";
import { defineConfig } from "@rspress/core";

const repository = "https://github.com/crawlstone/crawlstone";

// `./build.sh Docs` sets both: the version it builds, and all of them with the newest first. `npm run build` has neither
const version = process.env.DOCS_VERSION;
const versions = process.env.DOCS_VERSIONS?.split(" ") ?? [];
const pathOf = (v: string) => (v === versions[0] ? "/" : `/${v}/`);

export default defineConfig({
  root: ".",
  base: version ? pathOf(version) : "/",
  title: "Crawlstone",
  description: "Turn web pages into content a language model can read, on your own server.",
  icon: "/favicon.ico",
  logo: { light: "/wordmark-on-light.svg", dark: "/wordmark-on-dark.svg" },
  globalStyles: path.join(import.meta.dirname, "styles/site.css"),
  route: {
    // The first three are no pages; the last two are for who works on Crawlstone and stay off the site
    exclude: ["rspress.config.ts", "node_modules/**", "doc_build/**", "backlog.md", "ui-rules.md"],
  },
  themeConfig: {
    nav: [
      { text: "Install", link: "/self-hosting", activeMatch: "/(self-hosting|install/)" },
      { text: "Dashboard", link: "/dashboard/" },
      { text: "API", link: "/api", activeMatch: "/(api$|api/|migrate-from-firecrawl)" },
      // Full addresses, or Rspress puts the base of this version before them
      ...(version
        ? [{ text: version, items: versions.map((v) => ({ text: v, link: `https://docs.crawlstone.com${pathOf(v)}` })) }]
        : []),
    ],
    // A new page needs a line here
    sidebar: {
      "/": [
        {
          text: "Install",
          items: [
            { text: "Quick install", link: "/self-hosting" },
            { text: "Docker Compose", link: "/install/compose" },
            { text: "Container by container", link: "/install/docker" },
            { text: "Dokploy", link: "/install/dokploy" },
            { text: "Reverse proxy", link: "/install/reverse-proxy" },
            { text: "First steps", link: "/install/first-steps" },
          ],
        },
        {
          text: "Run",
          items: [
            { text: "Configuration", link: "/configuration" },
            { text: "Operations", link: "/operations" },
          ],
        },
        {
          text: "Dashboard",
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
          text: "Contribute",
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
