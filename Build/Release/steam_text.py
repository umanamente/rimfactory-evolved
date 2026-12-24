"""Turns the release notes from Markdown into the markup of Steam."""
import re

# GitHub shows these parts, Steam does not.
LEGEND = "*The notes with a line on the left are for developers.*"
INTERNAL = "### Only for developers"
# The first line of a translation: the fingerprint of the English text and the word for a warning, which GitHub shows itself.
STAMP = re.compile(r"<!-- English text (?P<english>\w+)\. Warning: (?P<warning>.*?) -->\n+")


def steam_text(markdown):
    """Knows only what note_files.py writes: headings, bold names, lists, links, a warning and notes for developers."""
    text = markdown.replace("\r\n", "\n")
    stamp = STAMP.match(text)
    text = text[stamp.end() if stamp else 0:].split("\n" + INTERNAL)[0].replace(LEGEND, "")
    text = text.replace("> [!WARNING]\n> ", f"**{stamp['warning'] if stamp else 'Warning'}**\n")
    text = re.sub(r"(?m)^ *> .*$", "", text).replace("\\\n", "\n")  # The backslash keeps a line break on GitHub.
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
