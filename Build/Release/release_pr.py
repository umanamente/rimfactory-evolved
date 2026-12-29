#!/usr/bin/env python3
"""Keeps the pull request of the next release: a draft from develop to main with a summary of what is still missing.

    release_pr.py sync       brings the commits of main into develop, moves the saved release notes when the next version
                             has got another number, and pushes develop
    release_pr.py update     opens the pull request when develop has something to release, and renews the summary
    release_pr.py show       prints the summary, changes nothing
    release_pr.py tag        prints the tag of the next version, or of the last one when nothing changes for players

release-pr.yml runs the first two after every change. They look only at the present state of both branches, so
the history of develop may be rewritten at any time. "gh" must be signed in.
"""
import hashlib
import json
import os
import re
import subprocess
import sys

import player_notes
import release
from note_files import AUTHOR, Folder
from player_notes import BAD, GOOD, OLD, PAGE, WAITING

REPOSITORY = os.environ.get("GITHUB_REPOSITORY", "umanamente/rimfactory-evolved")
# raw.githubusercontent.com sometimes answers 503, and the page then shows a broken picture. This mirror of public
# repositories keeps every file of a commit for good.
BUTTONS = f"https://cdn.jsdelivr.net/gh/{REPOSITORY}@{{commit}}/.github/buttons"
BOT = ("-c", "user.name=github-actions[bot]", "-c", "user.email=41898282+github-actions[bot]@users.noreply.github.com")
START, END = "<!-- release summary: start -->", "<!-- release summary: end -->"
WRITTEN = re.compile(r"<!-- release title: (\w+) -->")  # The last title of this script. Any other was written by a person and stays.
APPROVAL, FAILED = f"{WAITING} [**Waiting for your approval**]", f"{BAD} [**Failed**]"
RESULTS = {"success": f"{GOOD} [Passed]", "failure": FAILED, "timed_out": FAILED, "startup_failure": FAILED, "action_required": APPROVAL, "cancelled": f"{OLD} [**Cancelled**]"}
SITE, NOTES, BUILD = ".github/workflows/site.yml", ".github/workflows/release-notes.yml", ".github/workflows/build.yml"
SITE_FILES = ("Core", "Modules", "Compatibility", "Docs", ":!Docs/ReleaseNotes")


def succeeds(*args):
    run = subprocess.run(["git", "-C", str(release.ROOT), *args], capture_output=True, text=True, encoding="utf-8")
    if run.stderr:
        print(run.stderr.strip(), file=sys.stderr)
    return run.returncode == 0


def fetch():
    release.git("fetch", "-q", "--tags", "origin", "+refs/heads/main:refs/remotes/origin/main", "+refs/heads/develop:refs/remotes/origin/develop")
    release.git("checkout", "-q", "--detach", "origin/develop")


def sync(attempts=3):
    """Returns None, or the reason why develop still lacks commits of main. Never forces a push."""
    for _ in range(attempts):
        fetch()
        if succeeds("merge-base", "--is-ancestor", "origin/main", "HEAD"):
            return None
        # A fast-forward when develop has no commits of its own, otherwise a merge commit.
        if not succeeds(*BOT, "merge", "-q", "-m", "Merge main into develop", "origin/main"):
            files = release.git("diff", "--name-only", "--diff-filter=U").split()
            release.git("reset", "-q", "--hard", "origin/develop")
            return "both branches changed " + (", ".join(f"`{f}`" for f in files) or "the same lines")
        if succeeds("push", "-q", "origin", "HEAD:refs/heads/develop"):
            return None
    fetch()
    return "GitHub refused the push, see the log of the workflow"


def move_notes(api):
    """Moves the saved release notes to the folder of the next version, so that the links in the summary keep working.
    Otherwise the folder moves when "Release notes" ends, and an open page of the pull request leads nowhere."""
    version, _, _ = player_notes.span()
    # A run that writes texts has the old folder and could not save them any more. Its end starts this script again.
    writes = lambda run: run["path"].split("@")[0] == NOTES or run["path"].split("@")[0] == BUILD and run["head_branch"] == "main"
    if not version or any(run["status"] != "completed" and writes(run) for run in api("actions/runs?per_page=100")["workflow_runs"]):
        return
    if old := Folder(version).rename_draft(release.versions()):
        release.git("add", "-A", "Docs/ReleaseNotes")
        release.git(*BOT, "commit", "-q", "-m", f"docs(release): move the notes of {old} to {version}")
        if not succeeds("push", "-q", "origin", "HEAD:refs/heads/develop"):  # A newer commit starts this script again.
            release.git("reset", "-q", "--hard", "origin/develop")


def pending():
    """Commits of develop that main lacks. Merges and saved release notes alone are no reason for a release."""
    return release.git("log", "--no-merges", "--format=%h", "origin/main..HEAD", "--", ".", ":!Docs/ReleaseNotes").split()


def behind():
    return int(release.git("rev-list", "--count", "HEAD..origin/main"))


def notes_state(version, start, end, folder=None):
    """Returns the texts for the rows of the release notes and of the translations, and the table of the drafts."""
    if not version:
        return "Not needed, nothing changes for players", "Not needed", ""
    folder = folder or Folder(version)
    old = folder.rename_draft(release.versions())  # "Release notes" does the same before it writes.
    saved = f"{PAGE}/%s/develop/Docs/ReleaseNotes/{old or version}"  # develop still has the folder with the old name.
    text_page, translations_page = f" · [Read]({saved % 'blob'}/notes.md)", f" · [Read]({saved % 'tree'}/translations)"
    try:
        state = player_notes.status(folder, start, end)
    except ValueError as error:
        return f"{BAD} **Cannot be published**: `notes.md`, {error}{text_page}", f"{WAITING} Waiting for the English text", ""
    drafts = player_notes.table(folder, start, end, old)
    if state["text"] == "missing":
        return f"{WAITING} Not written yet", f"{WAITING} Waiting for the English text", drafts
    if state["new_commits"]:
        text = f"{OLD} **Out of date**: " + player_notes.behind(state["known"], state["new_commits"])
    elif folder.known() and not player_notes.known_commit(folder, start, end):
        text = f"{OLD} **Check by hand**: the text does not match the history of develop"
    else:
        text = f"{GOOD} Up to date"
    if authors := folder.authors():
        text += f", written by {AUTHOR.match(authors[0])[1]}"
    counts = {name: len(codes) for name, codes in state["translations"].items()}
    ready = f"{GOOD if counts['finished'] == sum(counts.values()) else OLD} {counts['finished']} of {sum(counts.values())} up to date"
    return text + text_page, ready + (translations_page if counts["finished"] or counts["outdated"] else ""), drafts


def headline(version, folder=None):
    """The title of the pull request. The words after the version are the heading of the release notes."""
    if not version:
        return "Next release"
    try:
        notes = (folder or Folder(version)).notes()
    except ValueError:  # The summary names the mistake.
        notes = None
    return f"Release {version}" + (f" — {notes['title']}" if notes else "")


def mark(title):
    return f"<!-- release title: {hashlib.sha256(title.encode()).hexdigest()[:12]} -->"


def build_state(runs, checks):
    """Takes the runs of "Build and release" for the last commit, the newest first. Returns the row of the table and the page of the run."""
    # GitHub does not accept a run that was started by hand for the protection of main.
    run = next((r for r in runs if r["event"] in ("pull_request", "push")), None)
    if not run:
        return f"{WAITING} [Not started for the last commit]({checks})", checks
    if run["status"] == "completed":
        result = RESULTS.get(run["conclusion"], f"{OLD} [**{run['conclusion']}**]")
    else:
        result = APPROVAL if run["status"] == "action_required" else f"{WAITING} [Running]"
    return f"{result}({run['html_url']})", run["html_url"]


def site_state(runs, jobs):
    """Takes the last runs of all workflows in develop, the newest first. Returns the row about the website."""
    run = next((r for r in runs if r["path"].split("@")[0] == SITE), None)
    if not run:
        return f"{WAITING} [Not started]({PAGE}/actions/workflows/{SITE.split('/')[-1]})"
    # The last job of the run renews this summary, so the run itself is still going on.
    job = next((j for j in jobs(run["id"]) if j["name"].startswith("site")), run)
    page = run["html_url"]
    # A commit of a workflow starts no check. Usually it only saves release notes.
    if not succeeds("diff", "--quiet", run["head_sha"], "HEAD", "--", *SITE_FILES):
        return f"{OLD} [**Changed since the last check**]({page})"
    if job["status"] != "completed":
        return f"{WAITING} [Running]({page})"
    if job["conclusion"] == "success":
        return f"{GOOD} [Ready for this version]({page})"
    if job["conclusion"] in ("failure", "timed_out", "startup_failure"):
        return f"{BAD} [**Cannot follow this version yet**]({page})"
    return f"{OLD} [**Not checked**]({page})"


def summary(notes, translations, drafts, build, build_page, site, lacks=0, reason=None):
    pictures = BUTTONS.format(commit=release.git("log", "-1", "--format=%H", "--", ".github/buttons").strip() or "develop")
    button = lambda name, text, page: f'<a href="{page}"><img src="{pictures}/{name}.svg" alt="{text}" height="56"></a>'
    texts = f"{PAGE}/actions/workflows/release-notes.yml"
    parts = [START]
    if lacks:
        parts.append(f"> [!WARNING]\n> develop lacks {lacks} commit{'s' if lacks > 1 else ''} of main and could not be updated: {reason or 'the workflow has not run yet'}. Merge main into develop by hand.")
    parts.append(f"| | |\n|---|---|\n| Release notes | {notes} |\n| Translations | {translations} |\n| Build and tests | {build} |\n| Website | {site} |")
    if drafts:
        parts.append(f"**Drafts of the release notes**\n\n{drafts}")
        parts.append('Only commits that players notice are counted. To use another draft, press **Generate release notes** and select "Use the draft of this model".')
    parts.append(" ".join([button("release-notes", "Generate release notes", texts), button("translations", "Translate", texts), button("run-checks", "Run checks", build_page)]))
    parts.append("Each button opens a page where you choose options and confirm. Nothing starts from here.")
    return "\n\n".join([*parts, END])


def merged(body, text):
    """Replaces the summary and keeps everything that people wrote around it."""
    body = (body or "").replace("\r\n", "\n")
    if START in body and END in body:
        return body[:body.index(START)] + text + body[body.index(END) + len(END):]
    return f"{text}\n\n{body}".strip()


def api(path, method="GET", **fields):
    command = ["gh", "api", "-X", method, f"repos/{REPOSITORY}/{path}"]
    answer = subprocess.run(command + (["--input", "-"] if fields else []), input=json.dumps(fields) if fields else None, capture_output=True, text=True, encoding="utf-8")
    if answer.returncode:
        raise RuntimeError(f"{method} {path}: {answer.stderr.strip()} {answer.stdout.strip()}")
    return json.loads(answer.stdout)


def update(reason=None, api=api, dry=False):
    """Returns the number of the pull request, or None when nothing waits for a release."""
    owner = REPOSITORY.split("/")[0]
    found = api(f"pulls?state=open&base=main&head={owner}:develop")
    request = found[0] if found else None
    if not request and not pending() and not dry:
        return None
    version, start, end = player_notes.span()
    texts = notes_state(version, start, end)
    title = headline(version)
    head = release.git("rev-parse", "HEAD").strip()
    if not request and not dry:
        request = api("pulls", "POST", title=title, head="develop", base="main", draft=True, body=f"{START}\n{mark(title)}\n{END}")
    checks = f"{PAGE}/pull/{request['number']}/checks" if request else f"{PAGE}/actions/workflows/build.yml"
    runs = api(f"actions/workflows/build.yml/runs?head_sha={head}&per_page=30")["workflow_runs"]
    site = site_state(api("actions/runs?branch=develop&per_page=100")["workflow_runs"], lambda run: api(f"actions/runs/{run}/jobs")["jobs"])
    text = summary(*texts, *build_state(runs, checks), site, behind(), reason)
    if dry:
        print(f"{title}\n\n{text}")
        return None
    fields = {}
    written = WRITTEN.search(request["body"] or "")
    if written and written[0] == mark(request["title"]):
        fields["title"] = title
    else:
        title = None
    kept = mark(title) if title else written[0] if written else ""
    fields["body"] = merged(request["body"], text.replace(START, f"{START}\n{kept}".strip(), 1))
    if any((request[name] or "").replace("\r\n", "\n") != value for name, value in fields.items()):
        api(f"pulls/{request['number']}", "PATCH", **fields)
    return request["number"]


def main():
    command = sys.argv[1] if len(sys.argv) == 2 else ""
    if command == "sync":
        reason = sync()
        move_notes(api)
        if reason:
            print(f"::error title=develop lacks commits of main::{reason}")
        if "GITHUB_OUTPUT" in os.environ:
            with open(os.environ["GITHUB_OUTPUT"], "a", encoding="utf-8") as out:
                out.write(f"reason={reason or ''}\n")
    elif command == "update":
        number = update(os.environ.get("REASON"))
        print(f"{PAGE}/pull/{number} is up to date" if number else "Nothing waits for a release")
    elif command == "show":
        update(dry=True)
    elif command == "tag":
        last, planned, _ = release.next_version()
        print(f"tag=v{planned or last}")
    else:
        sys.exit(__doc__)


if __name__ == "__main__":
    main()
