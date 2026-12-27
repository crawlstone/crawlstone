import { defineConfig } from "@rspress/core";

const repository = "https://github.com/crawlstone/crawlstone";

export default defineConfig({
  root: ".",
  title: "Crawlstone",
  description: "Turn web pages into content a language model can read, on your own server.",
  icon: "/logo-on-light.svg",
  logo: { light: "/logo-on-light.svg", dark: "/logo-on-dark.svg" },
  route: {
    // The first three are no pages; the last two are for who works on Crawlstone and stay off the site
    exclude: ["rspress.config.ts", "node_modules/**", "doc_build/**", "backlog.md", "ui-rules.md"],
  },
  themeConfig: {
    // A new page needs a line here
    sidebar: {
      "/": [
        {
          text: "Use it",
          items: [
            { text: "API", link: "/api" },
            { text: "Operations", link: "/operations" },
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
