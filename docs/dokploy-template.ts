import { readFileSync } from "node:fs";
import path from "node:path";

const deploy = path.join(import.meta.dirname, "../deploy");
const read = (file: string) => readFileSync(path.join(deploy, file), "utf8");
const mount = (filePath: string, content: string) =>
  `\n[[config.mounts]]\nfilePath = "${filePath}"\ncontent = '''\n${content}'''\n`;

/** What Dokploy's "Import" takes: the compose file and the template with its files, as base64 */
export function dokployTemplate(): string {
  const config =
    read("dokploy/template.toml") +
    mount("settings.yml", read("searxng/settings.yml")) +
    mount("seccomp.json", JSON.stringify(JSON.parse(read("chrome/seccomp.json"))));

  return Buffer.from(JSON.stringify({ compose: read("dokploy/compose.yml"), config })).toString("base64");
}
