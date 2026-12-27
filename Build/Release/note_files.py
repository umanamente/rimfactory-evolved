"""The texts of the releases in Docs/ReleaseNotes, with one folder for each version:

    commits.md            the commits that the text knows
    notes.md              the text for players with notes for developers. Steam and the translations are made from it
    for-translators.md    explains phrases that are easy to translate wrongly
    translations/         one file for each language of Steam
    drafts/               the text of each model, named after its profile. Nothing publishes them

People may edit notes.md, for-translators.md and the translations. Finished files are only completed, never written again.
"""
import hashlib
import json
import re
from pathlib import Path

import release
import site_pages
from site_pages import SITE
from steam_text import INTERNAL, LEGEND, STAMP

FOLDER = release.ROOT / "Docs/ReleaseNotes"
# The names of Steam for its languages, their folders in RimWorld, and the first line of a translation.
LANGUAGES = json.loads(Path(__file__).with_name("steam_languages.json").read_text(encoding="utf-8"))
PARTS = {"warning": 1, "highlights": 3, "also_new": 20, "fixed": 20, "good_to_know": 4}  # The most entries in each part.
HEADINGS = {"highlights": "Highlights", "also_new": "Also new", "fixed": "Fixed", "good_to_know": "Good to know"}
WORDS = {"warning": "Warning", **HEADINGS}
KNOWN = "The text knows the commits from {start} to {end}."
AUTHOR = re.compile(r"(?m)^(?:Written|Completed) by (?P<model>\S+), profile (?P<profile>\S+), .+$")  # Lines in commits.md.
ORIGIN = re.compile(r"<!-- draft (\{.+\}) -->\n")  # The first line of a draft.
FOR_TRANSLATORS = "\n### For translators\n\n"  # Only drafts have this part. Otherwise it is a file of its own.


def entries(notes):
    return [e for part in PARTS for e in notes[part]]


def commits(entry):
    return ", ".join(s for s in entry["sources"] if re.fullmatch(r"[0-9a-f]{7,40}", s))  # GitHub makes links of them.


def linked(entry, words):
    """The links stand at the end, because Steam adds the address of the site to each of them."""
    links = " · ".join(f"[{(site_pages.WORDS | words)[site_pages.kind(page)]}]({SITE}{page}/)" for page in entry["pages"])
    return f" {links}" if links else ""


def markdown(notes, words={}):
    """The text for GitHub. steam_text() takes the parts for developers out of it. The words replace the headings and links in a translation.

    The backslash after the title of a highlight keeps the line break. Without it, GitHub joins both lines when it shows the file.
    """
    def note(entry, indent=""):
        return f"\n\n{indent}> {entry['developers']} {commits(entry)}".rstrip() if entry["developers"] else ""

    parts = [f"## {notes['title']}\n\n{notes['summary']}"]
    parts += [f"> [!WARNING]\n> {e['text']}" for e in notes["warning"]]
    if any(e["developers"] for e in entries(notes)):
        parts.append(LEGEND)
    for part, heading in HEADINGS.items():
        lines = []
        for entry in notes[part]:
            if part == "highlights":
                name = entry["name"].rstrip(".")
                picture = f"![{name}]({SITE}{entry['picture']})\\\n" if entry["picture"] else ""
                lines.append(f"**{name}**\\\n{picture}{entry['text']}{linked(entry, words)}{note(entry)}")
            else:
                name = entry["name"]
                picture = f"\\\n  ![{name}]({SITE}{entry['picture']})" if entry["picture"] else ""
                lines.append(f"- {f'**{name}**' if name else ''}{entry['text'][len(name):]}{linked(entry, words)}{picture}{note(entry, '  ')}")
        if lines:
            parts.append(f"### {words.get(part, heading)}\n\n" + "\n\n".join(lines))
    if notes["internal"]:
        parts.append(INTERNAL + "\n\n" + "\n\n".join(f"- {e['text']} {commits(e)}".rstrip() for e in notes["internal"]))
    return "\n\n".join(parts) + "\n"


def parse(text):
    """The opposite of markdown(). It accepts other line breaks, because people edit the file."""
    notes = {"title": "", "summary": "", **{part: [] for part in PARTS}, "internal": [], "for_translators": [], "left_out": [], "corrections": []}
    names = {f"### {heading}": part for part, heading in HEADINGS.items()} | {INTERNAL: "internal"}
    part, place = None, None  # The place takes the next lines.

    def add(part, name="", text=""):
        notes[part].append({"name": name, "text": text, "developers": "", "pages": [], "picture": "", "sources": []})
        return notes[part][-1], "text"

    for number, line in enumerate(text.lstrip("\ufeff").splitlines(), 1):
        line = line.strip()
        if not line or line == LEGEND:
            continue
        if line.startswith("## "):
            notes["title"], place = line[3:].strip(), (notes, "summary")
        elif line.startswith("#"):
            if line not in names:
                raise ValueError(f"line {number}: unknown heading {line}")
            part, place = names[line], None
        elif line == "> [!WARNING]":
            place = add("warning")
        elif line.startswith(">") and not (notes["warning"] and place and place[0] is notes["warning"][-1]):
            if not part or part == "internal" or not notes[part]:
                raise ValueError(f"line {number}: a note for developers must stand below an entry")
            place = notes[part][-1], "developers"
            place[0]["developers"] += " " + line[1:].strip()
        elif part in HEADINGS and notes[part] and (picture := re.fullmatch(r"!\[[^\]]*\]\(" + re.escape(SITE) + r"([^)\s]+)\)\\?", line)):
            notes[part][-1]["picture"] = picture[1]
        elif part == "highlights" and (name := re.fullmatch(r"\*\*([^*]+)\*\*\\?", line)):
            place = add(part, name[1])
        elif part and part != "highlights" and line.startswith("- "):
            name = re.match(r"\*\*([^*]+)\*\*", line[2:])
            place = add(part, name[1] if name else "", line[2:].replace("**", "", 2) if name else line[2:])
        elif place:
            place[0][place[1]] += " " + line.removeprefix(">").strip()
        else:
            raise ValueError(f"line {number}: this text belongs to no entry")
    notes["summary"] = notes["summary"].strip()
    if not notes["title"] or not notes["summary"]:
        raise ValueError("the text must begin with a title and a summary")
    link = r"\[[^\]]+\]\(" + re.escape(SITE) + r"([\w/-]+)/\)"
    links = re.compile(rf" {link}(?: · {link})*$")
    for entry in entries(notes) + notes["internal"]:
        entry["text"] = entry["text"].strip().removesuffix("\\")  # The line break before a picture.
        field = "text" if entry in notes["internal"] else "developers"
        if found := re.search(r"(?:^| )([0-9a-f]{7,40}(?:, [0-9a-f]{7,40})*)$", entry[field]):
            entry["sources"], entry[field] = found[1].split(", "), entry[field][:found.start()]
        entry["developers"] = entry["developers"].strip()
        if found := links.search(entry["text"]):
            entry["pages"], entry["text"] = re.findall(link, found[0]), entry["text"][:found.start()]
    notes["internal"] = [{"text": e["text"], "sources": e["sources"]} for e in notes["internal"]]
    return notes


def hints(notes):
    return "".join(f"- \"{h['phrase']}\": {h['meaning']}\n" for h in notes["for_translators"])


def parse_hints(text):
    return [{"phrase": phrase, "meaning": meaning.strip()} for phrase, meaning in re.findall(r'(?m)^- "(.+?)": (.+)$', text)]


def texts(notes):
    """Everything a player reads, by id."""
    found = {"title": notes["title"], "summary": notes["summary"]}
    for part in PARTS:
        for i, entry in enumerate(notes[part]):
            name = entry["name"]
            if part == "highlights":
                found[f"{part}.{i}.name"] = name
            found[f"{part}.{i}"] = f"**{name}**{entry['text'][len(name):]}" if name and part != "highlights" else entry["text"]
    used = {"warning": notes["warning"], **{part: notes[part] for part in HEADINGS}}
    return found | {f"word.{key}": word for key, word in WORDS.items() if used[key]}


def price(origin):
    return f"${origin['cost']:.2f}" if origin["cost"] else "no charge"


def listed(text):
    """How commits.md names a commit."""
    change = release.classify(text)
    return change[1][0].upper() + change[1][1:] if change else text.splitlines()[0]


def fingerprint(notes):
    """Changes when players read something else. Each translation holds the one of its English text."""
    return hashlib.sha256(json.dumps(texts(notes), sort_keys=True).encode()).hexdigest()[:12]


class Folder:
    def __init__(self, version, root=FOLDER):
        self.version, self.path = version, root / version

    def read(self, name):
        path = self.path / name
        return path.read_text(encoding="utf-8") if path.exists() else ""

    def write(self, name, text):
        path = self.path / name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(text, encoding="utf-8", newline="\n")

    def notes(self):
        """The saved text, or None. Raises ValueError when somebody broke its form."""
        if not (text := self.read("notes.md")):
            return None
        return parse(text) | {"for_translators": parse_hints(self.read("for-translators.md"))}

    def save(self, notes):
        self.write("notes.md", markdown(notes))
        self.write("for-translators.md", hints(notes))

    def known(self):
        """The last commit that the text knows."""
        found = re.search(re.escape(KNOWN).replace(r"\{start\}", r"\S+").replace(r"\{end\}", "([0-9a-f]+)"), self.read("commits.md"))
        return found[1] if found else None

    def drafts(self):
        """Where each draft comes from: the model, the date, the cost in dollars and the last commit that it knows."""
        paths = sorted((self.path / "drafts").glob("*.md"), key=lambda path: path.stem)
        found = {path.stem: ORIGIN.match(path.read_text(encoding="utf-8")) for path in paths}
        return {profile: json.loads(origin[1]) for profile, origin in found.items() if origin}

    def draft(self, profile):
        """The notes of a draft, or None. Raises ValueError when somebody broke its form."""
        if not (text := self.read(f"drafts/{profile}.md")):
            return None
        body, _, meanings = text[text.index("\n## ") + 1:].partition(FOR_TRANSLATORS)
        return parse(body) | {"for_translators": parse_hints(meanings)}

    def save_draft(self, profile, origin, notes):
        about = f"*A draft of {origin['model']}, {origin['date']}, {price(origin)}. It knows the commits up to {origin['commit']}.*"
        text = f"<!-- draft {json.dumps(origin)} -->\n{about}\n\n{markdown(notes)}"
        self.write(f"drafts/{profile}.md", text + (FOR_TRANSLATORS + hints(notes) if notes["for_translators"] else ""))

    def authors(self):
        """The lines that say which models wrote and completed the text."""
        return [line[0] for line in AUTHOR.finditer(self.read("commits.md"))]

    def save_commits(self, start, end, messages, authors=()):
        """The messages are pairs of a commit id and its text."""
        parts = ["\n".join([KNOWN.format(start=start, end=end), *authors])]
        for heading, level in (*release.GROUPS, ("Not noticeable for players", None)):
            lines = [f"- {listed(text)} {sha}" for sha, text in messages if (release.classify(text) or [None])[0] == level]
            if lines:
                parts.append(f"### {heading}\n\n" + "\n".join(lines))
        self.write("commits.md", "\n\n".join(parts) + "\n")

    def translation(self, code):
        return self.read(f"translations/{code}.md")

    def outdated(self, code, notes):
        """Is the translation missing, or was it made from another English text?"""
        found = STAMP.match(self.translation(code))
        return not found or found["english"] != fingerprint(notes)

    def rename_draft(self, released):
        """Uses the folder of an older plan when new commits have changed the number of the next version."""
        for path in sorted(self.path.parent.glob("*")) if not self.path.exists() else ():
            old = path.name
            if release.VERSION.fullmatch(old) and old not in released and release.number(old) > max(map(release.number, released), default=(0, 0, 0)):
                path.rename(self.path)
                for file in self.path.rglob("*.md"):
                    text = file.read_text(encoding="utf-8")
                    for place in ("\nRimFactory Evolved {}\n", SITE + "releases/{}/"):
                        text = text.replace(place.format(old), place.format(self.version))
                    file.write_text(text, encoding="utf-8", newline="\n")
                return old
        return None
