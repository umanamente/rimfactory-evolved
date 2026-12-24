#!/usr/bin/env python3
"""Chooses the next version from the commit titles and prepares a release.

    release.py plan [--bump auto|patch|minor|major]   next version and notes, nothing is written to git
    release.py stamp <version>                        writes the version to About.xml and Manifest.xml
    release.py steam <package> <notes> <item.vdf> --version X
                                                      describes the Workshop update for steamcmd. The notes are the
                                                      Markdown text of the GitHub release
"""
import argparse
import os
import re
import subprocess
from pathlib import Path

from steam_text import steam_text

ROOT = Path(__file__).resolve().parents[2]
ABOUT = ROOT / "Build/Package/About"
APP_ID, ITEM_ID = "294100", "3861838116"
NOTE_LIMIT = 7000  # Steam cuts longer change notes.

TITLE = re.compile(r"^(?P<type>[a-z]+)(?:\((?P<scope>[^)]*)\))?(?P<breaking>!)?: (?P<text>.+)$")
VERSION = re.compile(r"\d+\.\d+\.\d+")
# These never reach the player, so they do not make a release.
INTERNAL = {"ci", "test", "tests", "promo", "docs", "release"}
LEVELS = {"patch": 1, "minor": 2, "major": 3}
GROUPS = (("Breaking changes", "major"), ("New", "minor"), ("Fixed and improved", "patch"))


def classify(message):
    """Returns (level, text) of a commit that changes the mod, otherwise None."""
    title, _, body = message.strip().partition("\n")
    match = TITLE.match(title)
    if not match or match["scope"] in INTERNAL:
        return None
    text = match["text"]
    if match["breaking"] or re.search(r"^BREAKING[ -]CHANGE: ", body, re.M):
        return "major", text
    if match["type"] == "feat":
        return "minor", text
    if match["type"] in ("fix", "perf", "revert"):
        return "patch", text
    return None


def bump(version, level):
    major, minor, patch = number(version)
    if level == "major":
        return f"{major + 1}.0.0"
    if level == "minor":
        return f"{major}.{minor + 1}.0"
    return f"{major}.{minor}.{patch + 1}"


def plan(version, messages, forced="auto"):
    """Returns (next version or None, notes)."""
    changes = [c for c in map(classify, messages) if c]
    level = forced
    if forced == "auto":
        if not changes:
            return None, ""
        level = max((c[0] for c in changes), key=LEVELS.get)
        # Before 1.0.0 a breaking change raises the middle number. 1.0.0 is the owner's choice.
        if level == "major" and version.startswith("0."):
            level = "minor"
    notes = []
    for heading, name in GROUPS:
        texts = [text for kind, text in changes if kind == name]
        if texts:
            notes.append(f"### {heading}\n\n" + "\n".join(f"- {t[0].upper()}{t[1:]}" for t in texts))
    return bump(version, level), "\n\n".join(notes) or "Maintenance update."


def git(*args):
    return subprocess.run(["git", "-C", str(ROOT), *args], check=True, capture_output=True, text=True, encoding="utf-8").stdout


def number(version):
    return tuple(map(int, version.split(".")))


def versions():
    """All released versions, the last one at the end. Their tags stand on main, so develop may not contain them."""
    return sorted((t[1:] for t in git("tag").split() if t[0] == "v" and VERSION.fullmatch(t[1:])), key=number)


def next_version(forced="auto"):
    """Returns (last version, next version or None, notes)."""
    last = (versions() or [None])[-1]
    messages = git("log", "--reverse", "-z", "--format=%B", f"v{last}..HEAD" if last else "HEAD").split("\0")
    return last, *plan(last or "0.0.0", messages, forced)


def replace_once(path, pattern, value):
    text = path.read_bytes().decode("utf-8")
    text, count = re.subn(pattern, lambda m: m[1] + value + m[2], text)
    if count != 1:
        raise SystemExit(f"{path}: expected one version, found {count}")
    path.write_bytes(text.encode("utf-8"))


def stamp(version, folder=ABOUT):
    if not VERSION.fullmatch(version):
        raise SystemExit(f"Not a version: {version}")
    replace_once(folder / "Manifest.xml", r"(<version>)[^<]*(</version>)", version)
    replace_once(folder / "About.xml", r"(<modVersion>)[^<]*(</modVersion>)", version)


def steam(package, notes):
    """Only the files and the change note are sent. Steam keeps the title, texts, pictures and visibility of the page."""
    # A straight quotation mark ends a value of this format.
    quote = lambda s: '"' + re.sub(r'"([^"\n]*)"', r"“\1”", s).replace("\\", "/").replace('"', "'") + '"'
    fields = {"appid": APP_ID, "publishedfileid": ITEM_ID, "contentfolder": str(package), "changenote": notes[:NOTE_LIMIT]}
    return '"workshopitem"\n{\n' + "".join(f"  {quote(k)} {quote(v)}\n" for k, v in fields.items()) + "}\n"


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    commands = parser.add_subparsers(dest="command", required=True)
    commands.add_parser("plan").add_argument("--bump", default="auto", choices=["auto", *LEVELS])
    commands.add_parser("stamp").add_argument("version")
    item = commands.add_parser("steam")
    for name in ("package", "notes", "item"):
        item.add_argument(name, type=Path)
    item.add_argument("--version", required=True)
    args = parser.parse_args()

    if args.command == "stamp":
        stamp(args.version)
    elif args.command == "steam":
        package = args.package.resolve(strict=True)
        # The game uses this file to recognize the Workshop copy of the mod.
        (package / "About/PublishedFileId.txt").write_text(ITEM_ID, encoding="ascii")
        notes = f"RimFactory Evolved {args.version}\n\n{steam_text(args.notes.read_text(encoding='utf-8'))}".strip()
        args.item.write_text(steam(package, notes), encoding="utf-8")
    else:
        last, version, notes = next_version(args.bump)
        print(f"Last version: {last or 'none'}\nNext version: {version or 'no release'}\n\n{notes}")
        if "GITHUB_OUTPUT" in os.environ:
            with open(os.environ["GITHUB_OUTPUT"], "a", encoding="utf-8") as out:
                out.write(f"version={version or ''}\nnotes<<END_OF_NOTES\n{notes}\nEND_OF_NOTES\n")


if __name__ == "__main__":
    main()
