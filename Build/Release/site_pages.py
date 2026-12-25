"""The pages of the website that the release notes may link to.

The site publishes pages.json with the live demos and their pictures. All other pages are made from the guides, the device
articles and the decision records of this repository, so they are read here, also when the site gets them only with this release.
"""
import json
import re
import urllib.request
from typing import NamedTuple

SITE = "https://umanamente.github.io/rfe/"
WORDS = {"demo": "Live demo", "more": "Read more", "story": "Behind the scenes"}  # The text of a link, by the kind of page.
FOLDERS = {"Docs/maintainers/ADR/": "decisions/", "Docs/Gamers/Devices/": "devices/", "Docs/Gamers/": "help/"}
ABOUT_LIMIT = 220


class Page(NamedTuple):
    title: str
    about: str
    picture: str = ""  # An address on the site.
    source: str = ""  # A file of this repository, or the address of a Markdown file on the site.


def kind(name):
    return {"guide": "demo", "decisions": "story"}.get(name.split("/")[0], "more")


def route(path):
    """The place of a Markdown file on the site. tools/import/documentation/markdown.mjs in the repository of the site has the same rule."""
    folder = next((folder for folder in FOLDERS if path.startswith(folder)), None)
    if not folder or not path.endswith(".md"):
        return None
    parts = [re.sub(r"([a-z0-9])([A-Z])", r"\1-\2", part).replace("_", "-").lower() for part in path[len(folder):-3].split("/")]
    return "/".join([FOLDERS[folder].rstrip("/"), *(parts[:-1] if parts[-1] == "readme" else parts)])


def plain(text):
    return re.sub(r"[*`]", "", re.sub(r"\[([^\]]+)\]\([^)]+\)", r"\1", text))


def shortened(text):
    """Whole sentences up to the limit, but at least one."""
    sentences = re.split(r"(?<=[.!?]) ", text)
    while len(sentences) > 1 and len(" ".join(sentences)) > ABOUT_LIMIT:
        sentences.pop()
    return " ".join(sentences)


def download(name):
    with urllib.request.urlopen(SITE + name, timeout=30) as answer:
        return answer.read().decode("utf-8")


def load(git, version):
    """All pages by their place on the site. Without the site only its live demos are missing.

    Only a live demo gives its picture: it shows the mod as it is, while the cover of a decision record may show an early plan.
    """
    try:
        listed = {page["page"]: page for page in json.loads(download("pages.json"))}
    except (OSError, ValueError, KeyError) as error:
        print(f"The list of live demos is missing: {error}")
        listed = {}
    pages = {name: Page(page["title"], page["about"], page["picture"], SITE + page["source"]) for name, page in listed.items() if kind(name) == "demo"}
    lines = git("grep", "-E", r'^(# |<!-- summary: |[A-Z"“])', version, "--", *(folder + "*.md" for folder in ("Docs/Gamers/", "Docs/maintainers/ADR/")))
    texts = {}
    for line in lines.splitlines():
        path, text = line[len(version) + 1:].split(":", 1)
        texts.setdefault(path, []).append(text)
    for path, found in texts.items():
        name, title = route(path), next((i for i, text in enumerate(found) if text.startswith("# ")), None)
        if title is None or name in ("decisions", "devices", "help"):
            continue
        about = next((text for text in found[title + 1:] if not text.startswith("# ")), "")
        summary = re.fullmatch(r"<!-- summary: (.+) -->", about)
        pages[name] = Page(plain(found[title][2:]), summary[1] if summary else shortened(plain(about)), source=path)
    return pages


def table(pages):
    """What the model sees."""
    order = {"demo": 0, "more": 1, "story": 2}
    names = sorted(pages, key=lambda name: (order[kind(name)], name))
    return "\n".join(f"{name} | {pages[name].title} | {pages[name].about}" for name in names)
