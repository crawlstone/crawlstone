# syntax=docker/dockerfile:1

# Crawlstone's production image: the published host beside a pinned Chrome, run without root. linux/amd64 only.

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /source

# The restore is a layer of its own, so a change of the code alone reuses it
COPY global.json .editorconfig ./
COPY src/Directory.Build.props src/Directory.Packages.props src/BannedSymbols.txt src/
COPY src/Crawlstone/Crawlstone.csproj src/Crawlstone/
COPY src/Crawlstone.Engine/Crawlstone.Engine.csproj src/Crawlstone.Engine/
COPY src/Crawlstone.Ui/Crawlstone.Ui.csproj src/Crawlstone.Ui/
RUN dotnet restore src/Crawlstone -r linux-x64

COPY src/Crawlstone/ src/Crawlstone/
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


# Chrome for Testing, whose versions stay available. Change the version and the checksum together.
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS chrome
ARG CHROME_VERSION=159.0.8154.112
ARG CHROME_SHA256=6b10f4a9d82f26bff4c2ad4884f3ff955245de7cd8c9ec0745eee485fdd2f4eb
ADD --checksum=sha256:${CHROME_SHA256} \
    https://storage.googleapis.com/chrome-for-testing-public/${CHROME_VERSION}/linux64/chrome-linux64.zip \
    /tmp/chrome.zip
RUN apt-get update \
    && apt-get install -y --no-install-recommends unzip \
    && unzip -q /tmp/chrome.zip -d /opt \
    && mv /opt/chrome-linux64 /opt/chrome


FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final

# curl for the health check, the fonts for screenshots, libatomic1 for Playwright's Node, the rest is what Chrome links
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
    && rm -rf /var/lib/apt/lists/*

COPY --from=chrome /opt/chrome /opt/chrome
ENV CHROME_PATH=/opt/chrome/chrome

WORKDIR /app
COPY --from=build /app ./
COPY LICENSE docs/third-party-notices.md ./

LABEL org.opencontainers.image.source=https://github.com/crawlstone/crawlstone \
      org.opencontainers.image.licenses=Apache-2.0

USER $APP_UID
EXPOSE 8080
HEALTHCHECK --interval=10s --timeout=5s --start-period=30s --retries=6 \
    CMD ["curl", "-fsS", "-o", "/dev/null", "http://127.0.0.1:8080/health/live"]

ENTRYPOINT ["dotnet", "Crawlstone.dll"]
