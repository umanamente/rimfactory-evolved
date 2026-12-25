#!/usr/bin/env python3
"""Tells people what the models are doing while they work: in the log, and in a line among the checks of the release pull request.

GitHub shows the summary of a run only when the run has ended. The status of a commit is the one text that a run can change while
it works. Without STATUS_TOKEN and STATUS_COMMIT only the log is written.

    note_status.py success|failure|cancelled     ends the line, the last step of release-notes.yml
"""
import json
import os
import sys
import threading
import time
import urllib.request

LIMIT = 140  # Characters that GitHub accepts.
TOKEN = os.environ.pop("STATUS_TOKEN", "")  # Programs that are started later do not get it.
ENDS = {"success": ("success", "Finished"), "cancelled": ("success", "Cancelled"), "failure": ("failure", "Failed, the page of the run names the reason")}
now, lock = {}, threading.Lock()  # What each model does. Several of them write drafts at the same time.


def tell(who, text):
    print(f"{who} {text}", file=sys.stderr, flush=True)
    with lock:
        now[who] = text
        send("pending", " · ".join(f"{name} {doing}" for name, doing in now.items()))


def send(state, text):
    """A line that cannot be shown must not stop the work."""
    commit, repository, server = (os.environ.get(name, "") for name in ("STATUS_COMMIT", "GITHUB_REPOSITORY", "GITHUB_SERVER_URL"))
    if not (TOKEN and commit):
        return
    if len(text) > LIMIT:
        text = text[:LIMIT - 1] + "…"
    fields = {"state": state, "context": "Release notes", "description": text, "target_url": f"{server}/{repository}/actions/runs/{os.environ.get('GITHUB_RUN_ID')}"}
    request = urllib.request.Request(f"{os.environ.get('GITHUB_API_URL')}/repos/{repository}/statuses/{commit}", json.dumps(fields).encode(),
                                     {"Authorization": f"Bearer {TOKEN}", "Accept": "application/vnd.github+json"})
    try:
        urllib.request.urlopen(request, timeout=10).close()
    except OSError as error:
        print(f"The status is not shown on GitHub: {error}", file=sys.stderr)


def finish(who):
    now.pop(who, None)


def wait(who, reason, seconds, left):
    """Waits and counts the minutes down. "left" is how long the program still tries after this pause.
    The page of the pull request cuts off everything after about 55 characters."""
    before = now.get(who, "works")
    while seconds > 0:
        tell(who, f"{reason}, retry in {span(seconds)}, {span(seconds + left)} left")
        step = seconds % 60 or 60
        time.sleep(step)
        seconds -= step
    tell(who, before)


def span(seconds):
    return f"{seconds} s" if seconds < 60 else f"{round(seconds / 60)} min"


if __name__ == "__main__":
    send(*ENDS[sys.argv[1]])
