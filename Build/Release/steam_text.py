"""Turns the release notes from Markdown into the markup of Steam."""
import re

# The program cannot send translations to Steam, so the first line of every change note leads to them. The site opens the version after the #.
LANGUAGES = "[url=https://umanamente.github.io/rfe/releases/#{version}]Deutsch · Français · Español · Português · Русский · 简体中文 · 日本語 · 한국어 · and 21 more languages[/url]"
# Steam shows a picture in its full size, so it gets only the small ones that were made for the notes. GitHub and the website show all.
SMALL = re.compile(r"!\[[^\]]*\]\((https://umanamente\.github\.io/rfe/releases/[^)\s]+\.(?:jpg|png))\)")
PICTURE = re.compile(r"!\[[^\]]*\]\(https://[^)]+\)\n?")
# GitHub and the website show these parts, Steam does not.
LEGEND = "*The notes with a line on the left are for developers.*"
INTERNAL = "### Only for developers"
# The first line of a translation: the fingerprint of the English text and the word for a warning, which GitHub shows itself.
STAMP = re.compile(r"<!-- English text (?P<english>\w+)\. Warning: (?P<warning>.*?) -->\n+")


def steam_text(markdown):
    """Knows only what note_files.py writes: headings, bold names, lists, links, pictures, a warning and notes for developers."""
    text = markdown.replace("\r\n", "\n")
    stamp = STAMP.match(text)
    text = text[stamp.end() if stamp else 0:].split("\n" + INTERNAL)[0].replace(LEGEND, "")
    text = text.replace("> [!WARNING]\n> ", f"**{stamp['warning'] if stamp else 'Warning'}**\n")
    text = re.sub(r"(?m)^ *> .*$", "", text).replace("\\\n", "\n")  # The backslash keeps a line break on GitHub.
    text = PICTURE.sub("", SMALL.sub(r"[img]\1[/img]", text))
    result, in_list = [], False
    for block in re.split(r"\n\s*\n", text.strip()):
        item = block.startswith("- ")
        if in_list and not item:
            result[-1] += "\n[/list]"
        if item:
            block = re.sub(r"(?m)^- ", "[*]", block)
        block = re.sub(r"(?m)^### (.+)", r"[h2]\1[/h2]", block)
        block = re.sub(r"(?m)^## (.+)", r"[h1]\1[/h1]", block)
        block = re.sub(r"\*\*(.+?)\*\*", r"[b]\1[/b]", block)
        block = re.sub(r"(?m)^\*(.+)\*$", r"[i]\1[/i]", block)
        block = re.sub(r"\[([^\]]+)\]\((https://[^)]+)\)", r"[url=\2]\1[/url]", block)
        if item and in_list:
            result[-1] += "\n" + block
        else:
            result.append("[list]\n" + block if item else block)
        in_list = item
    return "\n\n".join(result) + ("\n[/list]" if in_list else "") + "\n"


def change_note(version, markdown):
    """The whole text of a version in Steam."""
    return f"RimFactory Evolved {version}\n{LANGUAGES.format(version=version)}\n\n{steam_text(markdown)}".strip()
