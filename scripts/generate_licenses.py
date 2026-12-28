"""Collects the license texts of what the production image ships into deploy/third-party-licenses.txt.

A text comes from the NuGet package itself, or from the package's repository on GitHub at the commit it was built from.

Usage, from the repository root after a build:

    python3 scripts/generate_licenses.py
"""

import json
import re
import subprocess
import sys
import urllib.error
import urllib.request
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

REPOSITORY = Path(__file__).resolve().parents[1]
DEPENDENCIES = REPOSITORY / "src/Crawlstone/bin/Debug/net11.0/Crawlstone.deps.json"
OUTPUT = REPOSITORY / "deploy/third-party-licenses.txt"

LICENSE_NAMES = ["LICENSE", "LICENSE.txt", "LICENSE.md", "LICENSE.TXT", "License.txt", "license.txt", "License.md"]

# Packages that don't name their repository
REPOSITORIES = {"NetTopologySuite.IO.PostGis": "NetTopologySuite/NetTopologySuite.IO.PostGis"}


def main():
    libraries = json.loads(DEPENDENCIES.read_text())["libraries"]
    packages = [name for name, library in libraries.items() if library["type"] == "package"]
    cache = Path(run("dotnet", "nuget", "locals", "global-packages", "-l").split(": ", 1)[1].strip())

    with ThreadPoolExecutor(8) as pool:
        found = list(pool.map(lambda package: texts_of(package, cache), packages))

    owners = {}
    for name, texts in [*zip((p.split("/")[0] for p in packages), found), *browser_texts()]:
        for text in texts:
            owners.setdefault(text, []).append(name)

    missing = [package for package, texts in zip(packages, found) if not texts]
    if missing:
        sys.exit(f"no license text for: {', '.join(missing)}")

    line = "=" * 80
    blocks = [f"{line}\n" + "".join(f"- {name}\n" for name in names) + f"{line}\n\n{text}\n"
              for text, names in owners.items()]
    OUTPUT.write_text("\n".join(blocks))
    print(f"{len(packages)} packages, {len(owners)} texts, {OUTPUT.stat().st_size // 1024} KB")


def texts_of(package, cache):
    name, version = package.split("/")
    folder = cache / name.lower() / version.lower()
    files = [file for file in folder.rglob("*") if file.is_file() and ".playwright" not in file.parts]

    licenses = [file for file in files if re.match(r"licen[sc]e", file.name, re.I)]
    notices = [file for file in files if re.match(r"third-?party-?notices?", file.name, re.I)]

    texts = [read(file) for file in licenses] or [license_on_github(name, folder)]
    return [text for text in [*texts, *map(read, notices)] if text]


def license_on_github(name, folder):
    nuspec = next(folder.glob("*.nuspec")).read_text(encoding="utf-8-sig")
    url = re.search(r'<repository[^>]*\burl="https?://github\.com/([^"]+?)(?:\.git)?/?"', nuspec)
    commit = re.search(r'<repository[^>]*\bcommit="([^"]+)"', nuspec)
    repository = REPOSITORIES.get(name) or (url and url[1])
    if not repository:
        return None

    for revision in [commit[1] if commit else "HEAD", "HEAD"]:
        for file in LICENSE_NAMES:
            if text := download(f"{repository}/{revision}/{file}"):
                return text
    return None


def browser_texts():
    version = re.search(r"CHROME_VERSION=(\S+)", (REPOSITORY / "deploy/Dockerfile").read_text())[1]
    sources = {
        "Chromium": f"chromium/chromium/{version.split('-')[0]}/LICENSE",
        "ungoogled-chromium": f"ungoogled-software/ungoogled-chromium/{version}/LICENSE",
    }
    for name, path in sources.items():
        text = download(path) or sys.exit(f"no license text for {name} {version}")
        yield name, [text]


def download(path):
    try:
        with urllib.request.urlopen(f"https://raw.githubusercontent.com/{path}", timeout=30) as response:
            return clean(response.read().decode("utf-8-sig"))
    except urllib.error.HTTPError as error:
        if error.code == 404:
            return None
        raise


def read(file):
    text = file.read_text(encoding="utf-8-sig", errors="replace")
    return clean(plain_text(text) if file.suffix.lower() == ".rtf" else text)


def plain_text(rtf):
    rtf = re.sub(r"\{\\(?:fonttbl|colortbl|stylesheet|\*)(?:[^{}]|\{[^{}]*\})*\}", "", rtf)
    rtf = re.sub(r"\\'([0-9a-f]{2})", lambda m: bytes.fromhex(m[1]).decode("cp1252", "replace"), rtf)
    # A line break ends a control word as a space does
    rtf = re.sub(r"(\\[a-z]+-?\d*)\r?\n", r"\1 ", rtf)
    rtf = re.sub(r"[\r\n]", "", rtf)
    rtf = re.sub(r"\\(?:par|line)\b ?", "\n", rtf)
    return re.sub(r"\\[a-z]+-?\d* ?|[{}]", "", rtf)


def clean(text):
    return "\n".join(line.rstrip() for line in text.splitlines()).strip()


def run(*command):
    return subprocess.run(command, check=True, capture_output=True, text=True).stdout


if __name__ == "__main__":
    main()
