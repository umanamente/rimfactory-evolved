"""Turns the release notes from Markdown into the plain text for Nexus Mods, whose changelogs show no markup.

    nexus_text.py <version> <notes>    prints the text. The notes are the Markdown text of the GitHub release
"""
import re
import sys
from pathlib import Path

from note_files import HEADINGS, SITE, parse

# Every line begins with one of these words, because Nexus has no headings.
LABELS = HEADINGS | {"highlights": "New", "also_new": "New"}


def plain(text):
    text = re.sub(r"!\[[^\]]*\]\([^)]*\)", "", text)
    text = re.sub(r"\[([^\]]+)\]\([^)]*\)", r"\1", text)
    return re.sub(r"\s+", " ", re.sub(r"\*\*|`|\\$", "", text)).strip()


def titles(markdown):
    """The list of commit titles, which a release shows when no model could write its notes."""
    lines, label = [], ""
    for line in map(str.strip, markdown.splitlines()):
        if line.startswith("#"):
            label = line.lstrip("# ") + ": "
        elif line:
            lines.append(label + plain(line.removeprefix("- ")))
    return lines


def nexus_text(version, markdown):
    """One change on each line, without the notes for developers."""
    try:
        notes = parse(markdown)
    except ValueError:
        lines = titles(markdown)
    else:
        lines = [notes["title"].rstrip(".") + ".", notes["summary"]]
        lines += ["Warning: " + entry["text"] for entry in notes["warning"]]
        for part, label in LABELS.items():
            for entry in notes[part]:
                name = entry["name"].rstrip(".") + ". " if part == "highlights" else ""
                lines.append(f"{label}: {name}{entry['text']}")
        lines = list(map(plain, lines))
    return "\n".join([*lines, f"Pictures and translations: {SITE}releases/{version}/"])


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8", newline="\n")
    print(nexus_text(sys.argv[1], Path(sys.argv[2]).read_text(encoding="utf-8")))
