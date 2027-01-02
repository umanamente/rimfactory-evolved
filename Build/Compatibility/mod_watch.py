#!/usr/bin/env python3
"""Tells which tested mods have got a new build on the Steam Workshop since their last test.

    mod_watch.py update     asks Steam once about every mod of the list and keeps one issue with a table of the mods
                            to test again. The issue is opened when the first mod changes and closed when none is left
    mod_watch.py show       prints the text of the issue, changes nothing

compat-watch.yml runs "update" every day. Nothing is saved between two runs: the list names the build of the last
test, Steam names the present build, and the open issue says what was already reported. "gh" must be signed in.

A test is out of date when the build differs, not when the page of the mod changed: the date of a Workshop item also
moves when the author edits the description. Most mods of the list give no version number at all.
"""
import datetime
import json
import os
import re
import subprocess
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
LIST = "Docs/Gamers/Compatibility/mods.json"
GUIDE = "Docs/maintainers/Testing/Compatibility.md"
REPOSITORY = os.environ.get("GITHUB_REPOSITORY", "umanamente/rimfactory-evolved")
PAGE = f"https://github.com/{REPOSITORY}"
# Needs no key and takes every mod in one request. "hcontent_file" is the build that the test records as workshopManifestId.
STEAM = "https://api.steampowered.com/ISteamRemoteStorage/GetPublishedFileDetails/v1/"
LABEL, TITLE = "compat-retest", "Tested mods have been updated on Steam"
MARK = "<!-- mod watch -->"  # The issue of this script. People may write anything below the table and in the comments.
END = "<!-- mod watch: end -->"
REPORTED = "<!-- reported: {} -->"  # Mod and build of every row, so that a mod is announced once.
RESULTS = {"compatible": "Compatible", "limited": "Partially compatible", "patch_required": "Patch required", "incompatible": "Incompatible"}


def tested(root=None):
    """Mods with at least one test, each with its last one."""
    mods = json.loads(((root or ROOT) / LIST).read_text(encoding="utf-8"))["mods"]
    return [{"id": mod["workshopId"], "name": mod["name"], "url": mod["steamUrl"], **{key: mod["tests"][-1][key] for key in ("testedAt", "rfeVersion", "workshopManifestId", "status")}}
            for mod in mods if mod["tests"]]


def steam(ids, attempts=4, pause=20, open=urllib.request.urlopen):
    """Returns the answer of Steam for each mod. Steam sometimes refuses for a minute, so it is asked again."""
    fields = {"itemcount": len(ids), **{f"publishedfileids[{n}]": mod for n, mod in enumerate(ids)}}
    for attempt in range(attempts):
        try:
            with open(urllib.request.Request(STEAM, urllib.parse.urlencode(fields).encode()), timeout=30) as answer:
                found = {item["publishedfileid"]: item for item in json.load(answer)["response"]["publishedfiledetails"]}
            if set(found) == set(ids):
                return found
            reason = "the answer lacks some of the mods"
        except (OSError, ValueError, KeyError) as error:
            reason = str(error)
        if attempt + 1 < attempts:
            time.sleep(pause)
    raise RuntimeError(f"Steam gave no answer: {reason}")


def changed(mods, found):
    """Mods to test again, in the order of the list: a new build, or a page that is hidden or gone."""
    rows = []
    for mod in mods:
        item = found[mod["id"]]
        build = item.get("hcontent_file") if item.get("result") == 1 else None
        if build != mod["workshopManifestId"]:
            day = datetime.datetime.fromtimestamp(item["time_updated"], datetime.timezone.utc).date().isoformat() if build and item.get("time_updated") else None
            rows.append({**mod, "build": build, "updated": day})
    return rows


def body(rows, now):
    """The text of the issue. A pipe in a name would break the table."""
    lines = [MARK, REPORTED.format(", ".join(key(row) for row in rows)),
             f"These mods of the [tested list]({PAGE}/blob/develop/{LIST}) have changed on the Steam Workshop since their last test. "
             f"The [compatibility page]({PAGE}/blob/develop/Docs/Gamers/Compatibility.md) still shows the result of the older build.",
             "",
             "| Mod | Now on Steam | Last test | Tested with | Result then |",
             "|---|---|---|---|---|"]
    for row in rows:
        state = f"New build of {row['updated']}" if row["updated"] else "New build" if row["build"] else "**Hidden or removed**"
        name = row["name"].replace("|", "\\|").replace("[", "\\[").replace("]", "\\]")
        lines.append(f"| [{name}]({row['url']}) | {state} | {row['testedAt']} | Evolved {row['rfeVersion']} | {RESULTS.get(row['status'], row['status'])} |")
    lines += ["",
              f"Test them again with `python Build/Compatibility/retest.py` on a computer with the game, as [Test the changed mods again]({PAGE}/blob/develop/{GUIDE}#test-the-changed-mods-again) describes. "
              "A mod leaves this table when the list names a test of its present build. The issue closes itself when the table is empty.",
              "",
              f"Last check: {now:%Y-%m-%d %H:%M} UTC. [Workflow]({PAGE}/actions/workflows/compat-watch.yml)",
              END]
    return "\n".join(lines)


def merged(old, text):
    """Replaces the table and keeps what people wrote below it."""
    old = (old or "").replace("\r\n", "\n")
    return text + old[old.index(END) + len(END):] if END in old else text


def key(row):
    return f"{row['id']}:{row['build'] or 0}"


def reported(text):
    found = re.search(REPORTED.format("([0-9:, ]*)"), text or "")
    return set(found[1].split(", ")) if found else set()


def api(path, method="GET", **fields):
    command = ["gh", "api", "-X", method, f"repos/{REPOSITORY}/{path}"]
    answer = subprocess.run(command + (["--input", "-"] if fields else []), input=json.dumps(fields) if fields else None, capture_output=True, text=True, encoding="utf-8")
    if answer.returncode:
        raise RuntimeError(f"{method} {path}: {answer.stderr.strip()} {answer.stdout.strip()}")
    return json.loads(answer.stdout)


def due(today, days):
    """Whether a scheduled run works today. The schedule of GitHub cannot read a setting, so the workflow starts
    every day and counts the days itself. The count needs no memory of the last run."""
    return today.toordinal() % max(1, days) == 0


def update(rows, now, api=api):
    """Returns what was done, for the log."""
    issues = [issue for issue in api(f"issues?state=open&labels={LABEL}&per_page=100") if "pull_request" not in issue and MARK in (issue["body"] or "")]
    issue = issues[0] if issues else None
    if not rows:
        if not issue:
            return "Every tested mod has the build of its last test"
        api(f"issues/{issue['number']}/comments", "POST", body="Every mod of the table has been tested again, or has returned to the tested build.")
        api(f"issues/{issue['number']}", "PATCH", state="closed", state_reason="completed")
        return f"Closed {issue['html_url']}"
    text = body(rows, now)
    if not issue:
        try:
            api("labels", "POST", name=LABEL, color="d4a72c", description="A tested mod has a newer build on Steam")
        except RuntimeError:  # It exists already.
            pass
        issue = api("issues", "POST", title=TITLE, body=text, labels=[LABEL])
        return f"Opened {issue['html_url']} for {len(rows)} mod{'s' if len(rows) > 1 else ''}"
    known = reported(issue["body"])
    api(f"issues/{issue['number']}", "PATCH", body=merged(issue["body"], text))
    # GitHub sends no mail for a changed text. A comment tells the owner about each new mod or build once.
    if new := [row for row in rows if key(row) not in known]:
        names = ", ".join(f"[{row['name']}]({row['url']})" for row in new)
        api(f"issues/{issue['number']}/comments", "POST", body=f"Changed on Steam since the last check: {names}. The table above is up to date.")
    return f"Updated {issue['html_url']}: {len(rows)} to test again, {len(new)} new"


def main():
    command = sys.argv[1] if len(sys.argv) == 2 else ""
    if command not in ("update", "show"):
        sys.exit(__doc__)
    now = datetime.datetime.now(datetime.timezone.utc)
    days = int(os.environ.get("COMPAT_CHECK_DAYS") or 1)
    if command == "update" and os.environ.get("GITHUB_EVENT_NAME") == "schedule" and not due(now.date(), days):
        print(f"Not today: the mods are checked every {days} days, see the variable COMPAT_CHECK_DAYS")
        return
    mods = tested()
    rows = changed(mods, steam([mod["id"] for mod in mods])) if mods else []
    if command == "show":
        print(body(rows, now) if rows else f"All {len(mods)} tested mods have the build of their last test")
    else:
        print(update(rows, now))


if __name__ == "__main__":
    try:
        main()
    except RuntimeError as error:
        sys.exit(f"::error title=The tested mods were not checked::{error}")
