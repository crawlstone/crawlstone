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
  icon: "/logo-on-light.svg",
  logo: { light: "/logo-on-light.svg", dark: "/logo-on-dark.svg" },
  route: {
    // The first three are no pages; the last two are for who works on Crawlstone and stay off the site
    exclude: ["rspress.config.ts", "node_modules/**", "doc_build/**", "backlog.md", "ui-rules.md"],
  },
  themeConfig: {
    // Full addresses, or Rspress puts the base of this version before them
    nav: version
      ? [{ text: version, items: versions.map((v) => ({ text: v, link: `https://docs.crawlstone.com${pathOf(v)}` })) }]
      : [],
    // A new page needs a line here
    sidebar: {
      "/": [
        {
          text: "Run it",
          items: [
            { text: "Self-hosting", link: "/self-hosting" },
            { text: "Configuration", link: "/configuration" },
            { text: "Operations", link: "/operations" },
          ],
        },
        {
          text: "Use it",
          items: [
            { text: "The dashboard", link: "/dashboard/" },
            { text: "Playground", link: "/dashboard/playground" },
            { text: "Jobs", link: "/dashboard/jobs" },
            { text: "Activity and logs", link: "/dashboard/activity" },
            { text: "API keys", link: "/dashboard/api-keys" },
            { text: "Proxies", link: "/dashboard/proxies" },
            { text: "Settings", link: "/dashboard/settings" },
            { text: "Sign-in", link: "/dashboard/sign-in" },
            { text: "API", link: "/api" },
          ],
        },
        {
          text: "Work on it",
          items: [
            { text: "Development", link: "/development" },
            { text: "Architecture", link: "/architecture" },
          ],
        },
        {
          text: "Legal",
          items: [{ text: "Third-party notices", link: "/third-party-notices" }],
        },
      ],
    },
    socialLinks: [{ icon: "github", mode: "link", content: repository }],
    editLink: { docRepoBaseUrl: `${repository}/tree/main/docs` },
  },
});
