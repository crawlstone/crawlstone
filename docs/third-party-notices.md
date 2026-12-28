# Third-party notices

Crawlstone contains or changes these works of others:

| What | License | Where |
|---|---|---|
| Public Suffix List, publicsuffix.org, unchanged | MPL 2.0 | `src/Crawlstone.Engine/Infrastructure/Urls/Suffixes/public_suffix_list.dat`, which is its source |
| Lucide icons, some of them from Feather | ISC, MIT | `src/Crawlstone.Ui/wwwroot/licenses/lucide-ISC.txt` |
| Space Grotesk | OFL 1.1 | `src/Crawlstone.Ui/wwwroot/fonts/OFL-space-grotesk.txt` |
| JetBrains Mono | OFL 1.1 | `src/Crawlstone.Ui/wwwroot/fonts/OFL-jetbrains-mono.txt` |
| Docker's seccomp profile from moby/profiles, with two rules added | Apache 2.0 | `deploy/chrome/seccomp.json` |

The NuGet packages it runs with, those they bring along included:

- **MIT:** AngleSharp, Marten, Weasel, JasperFx, Wolverine, DocumentFormat.OpenXml, ReverseMarkdown, Tabula,
  OpenAI, Blazilla, Cronos, Humanizer, FastExpressionCompiler, Spectre.Console, Asp.Versioning,
  Net.Codecrete.QrCodeGenerator, and those of Microsoft, Playwright for .NET among them
- **Apache 2.0:** FluentValidation, PdfPig, OpenTelemetry, NewId, System.Linq.Dynamic.Core
- **BSD 2-Clause:** Markdig. **BSD 3-Clause:** Polly, NetTopologySuite
- **PostgreSQL License:** Npgsql

Playwright brings Node.js along (MIT, with the notices of its parts in `.playwright/` of the published app). The tests
use FluentAssertions 7, which must stay on 7: from 8 on it is no longer free.

The image also holds .NET's and Ubuntu's own packages, and
[ungoogled-chromium](https://github.com/ungoogled-software/ungoogled-chromium) (BSD 3-Clause), whose page
`chrome://credits` names the works in it. The texts of the packages and of Chromium are in
`/app/third-party-licenses.txt`, those of Ubuntu's packages under `/usr/share/doc`. Postgres and SearXNG (AGPL 3.0,
unchanged) run as containers of their own.

Crawlstone has none of Firecrawl's code. Its behavior was learned from Firecrawl's public documentation.
