# syntax=docker/dockerfile:1

# Crawlstone's production image: the published host beside a pinned Chromium, run without root. linux/amd64 only.

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /source

# The restore is a layer of its own, so a change of the code alone reuses it
COPY global.json .editorconfig ./
COPY src/Directory.Build.props src/Directory.Packages.props src/BannedSymbols.txt src/
COPY src/Crawlstone/Crawlstone.csproj src/Crawlstone/
COPY src/Crawlstone.Dashboard/Crawlstone.Dashboard.csproj src/Crawlstone.Dashboard/
COPY src/Crawlstone.Engine/Crawlstone.Engine.csproj src/Crawlstone.Engine/
COPY src/Crawlstone.Ui/Crawlstone.Ui.csproj src/Crawlstone.Ui/
RUN dotnet restore src/Crawlstone -r linux-x64

COPY src/Crawlstone/ src/Crawlstone/
COPY src/Crawlstone.Dashboard/ src/Crawlstone.Dashboard/
COPY src/Crawlstone.Engine/ src/Crawlstone.Engine/
COPY src/Crawlstone.Ui/ src/Crawlstone.Ui/
# `./build.sh Image` sets it from the tag
ARG VERSION=0.0.0-dev
# For one platform, so Playwright brings the Node of that one alone. It comes with mode 744, and the app is not its owner.
RUN dotnet publish src/Crawlstone -c Release -r linux-x64 --self-contained false --no-restore -o /app -p:Version=$VERSION \
    && chmod a+x /app/.playwright/node/linux-x64/node
# Without this script every page of the dashboard stays blank, and nothing else would say so
RUN test -s /app/wwwroot/_framework/blazor.web.js \
    || { echo "blazor.web.js is missing: see RequiresAspNetWebAssets in Crawlstone.csproj" >&2; exit 1; }


# ungoogled-chromium: Google's terms forbid to pass Chrome for Testing on, and Chromium's own builds lack the security
# fixes of the stable versions. Change the version and the checksum together.
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS chrome
ARG CHROME_VERSION=159.0.8154.112-1
ARG CHROME_SHA256=d80a20197637712e6d93d28803e7dc24fff72e567571284d6c6c5a5f3bceff1c
ADD --checksum=sha256:${CHROME_SHA256} \
    https://github.com/ungoogled-software/ungoogled-chromium-portablelinux/releases/download/${CHROME_VERSION}/ungoogled-chromium-${CHROME_VERSION}-x86_64_linux.tar.xz \
    /tmp/chrome.tar.xz
# Its debug symbols and chromedriver are a third of its size
RUN apt-get update \
    && apt-get install -y --no-install-recommends binutils xz-utils \
    && mkdir /opt/chrome \
    && tar -xJf /tmp/chrome.tar.xz -C /opt/chrome --strip-components=1 --no-same-owner --exclude=chromedriver \
    && strip /opt/chrome/chrome


FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final

# tini cleans up after Chrome, curl is for the health check, the fonts for screenshots, libatomic1 for Playwright's Node, the rest is what Chrome links
# against (its deb.deps)
RUN apt-get update \
    && apt-get install -y --no-install-recommends \
        ca-certificates \
        curl \
        fonts-liberation \
        fonts-noto-cjk \
        fonts-noto-color-emoji \
        libasound2t64 \
        libatk-bridge2.0-0t64 \
        libatk1.0-0t64 \
        libatomic1 \
        libatspi2.0-0t64 \
        libcairo2 \
        libcups2t64 \
        libdbus-1-3 \
        libexpat1 \
        libgbm1 \
        libglib2.0-0t64 \
        libnspr4 \
        libnss3 \
        libpango-1.0-0 \
        libudev1 \
        libx11-6 \
        libxcb1 \
        libxcomposite1 \
        libxdamage1 \
        libxext6 \
        libxfixes3 \
        libxkbcommon0 \
        libxrandr2 \
        tini \
    && rm -rf /var/lib/apt/lists/*

COPY --from=chrome /opt/chrome /opt/chrome
ENV CHROME_PATH=/opt/chrome/chrome

WORKDIR /app
COPY --from=build /app ./
COPY LICENSE docs/third-party-notices.md deploy/third-party-licenses.txt ./

LABEL org.opencontainers.image.source=https://github.com/crawlstone/crawlstone \
      org.opencontainers.image.licenses=Apache-2.0

USER $APP_UID
EXPOSE 8080
HEALTHCHECK --interval=10s --timeout=5s --start-period=30s --retries=6 \
    CMD ["curl", "-fsS", "-o", "/dev/null", "http://127.0.0.1:8080/health/live"]

# -s, so it also works under the init process a container may be given
ENTRYPOINT ["tini", "-s", "--", "dotnet", "Crawlstone.dll"]
