import tempfile
import unittest
from pathlib import Path
from unittest import mock

import player_notes
import release
import release_pr
import site_pages
from note_files import Folder, fingerprint
from test_player_notes import GOOD


class Branches(unittest.TestCase):
    """A copy of the repository with a remote, as in GitHub Actions."""

    def setUp(self):
        place = tempfile.TemporaryDirectory()
        self.addCleanup(place.cleanup)
        self.root, self.remote = Path(place.name) / "copy", Path(place.name) / "remote"
        self.root.mkdir()
        self.enterContext(mock.patch.object(release, "ROOT", self.root))
        self.enterContext(mock.patch.object(release_pr, "Folder", lambda version: Folder(version, self.root / "Docs/ReleaseNotes")))
        release.git("init", "-q", "--bare", "-b", "main", str(self.remote))
        release.git("init", "-q", "-b", "main")
        release.git("remote", "add", "origin", str(self.remote))
        for key, value in (("user.name", "x"), ("user.email", "x@y"), ("commit.gpgsign", "false")):
            release.git("config", key, value)
        self.commit("main", "feat: begin", "A.cs")
        release.git("tag", "v1.0.0")
        release.git("push", "-q", "origin", "main", "main:develop", "v1.0.0")
        self.calls, self.open, self.runs, self.jobs = [], [], [], []

    def commit(self, branch, title, file, push=False):
        if push:
            release.git("fetch", "-q", "origin")
            release.git("checkout", "-q", "--detach", f"origin/{branch}")
        path = self.root / file
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(title)
        release.git("add", "-A")
        release.git("commit", "-q", "-m", title)
        if push:
            release.git("push", "-q", "origin", f"HEAD:{branch}")

    def tip(self, branch):
        return release.git("ls-remote", "origin", f"refs/heads/{branch}").split()[0]

    def api(self, path, method="GET", **fields):
        if method != "GET":
            self.calls.append((method, fields))
        if method == "POST":
            self.open = [{"number": 7, "title": fields["title"], "body": fields["body"]}]
            return self.open[0]
        if method == "PATCH":
            self.open[0].update(fields)
        return {"jobs": self.jobs} if path.endswith("/jobs") else {"workflow_runs": self.runs} if path.startswith("actions") else self.open

    def refresh(self):
        self.calls = []
        release.git("reset", "-q", "--hard")  # Every run of the workflow starts with a fresh copy.
        release.git("clean", "-fdq")
        reason = release_pr.sync()
        release_pr.move_notes(self.api)
        return release_pr.update(reason, self.api)

    def test_develop_without_own_commits_is_fast_forwarded(self):
        self.commit("main", "docs: words", "B.md", push=True)
        self.assertIsNone(self.refresh())
        self.assertEqual((self.tip("develop"), self.calls), (self.tip("main"), []))

    def test_both_branches_are_merged(self):
        self.commit("main", "fix: urgent", "B.cs", push=True)
        self.commit("develop", "feat: new", "C.cs", push=True)
        self.assertEqual(self.refresh(), 7)
        self.assertEqual((self.tip("develop"), release_pr.behind()), (release.git("rev-parse", "HEAD").strip(), 0))
        self.assertEqual(release.git("show", "-s", "--format=%s|%an").strip(), "Merge main into develop|github-actions[bot]")

    def test_a_conflict_is_reported_and_develop_stays(self):
        self.commit("main", "fix: urgent", "A.cs", push=True)
        self.commit("develop", "feat: new", "A.cs", push=True)
        before = self.tip("develop")
        self.refresh()
        self.assertEqual((self.tip("develop"), release.git("status", "--short")), (before, ""))
        self.assertIn("> develop lacks 1 commit of main and could not be updated: both branches changed `A.cs`. Merge", self.open[0]["body"])

    def test_a_refused_push_is_reported(self):
        self.commit("main", "docs: words", "B.md", push=True)
        hook = self.remote / "hooks/pre-receive"
        hook.write_text("#!/bin/sh\nexit 1\n")
        hook.chmod(0o755)
        self.assertIn("refused the push", release_pr.sync())

    def test_a_rewritten_history_is_no_problem(self):
        self.commit("develop", "feat: new", "C.cs", push=True)
        self.refresh()
        release.git("commit", "-q", "--amend", "-m", "feat: better words")
        release.git("push", "-q", "--force", "origin", "HEAD:develop")
        after = self.tip("develop")
        self.assertEqual((self.refresh(), self.tip("develop")), (7, after))

    def test_the_pull_request_is_a_draft_and_opens_once(self):
        self.assertIsNone(self.refresh())
        self.commit("develop", "feat: new", "C.cs", push=True)
        self.refresh()
        method, fields = self.calls[0]
        self.assertEqual((method, fields["title"], fields["draft"], fields["head"], fields["base"]), ("POST", "Release 1.1.0", True, "develop", "main"))
        self.refresh()
        self.assertEqual(self.calls, [])

    def test_saved_notes_alone_open_nothing(self):
        self.commit("develop", "docs(release): save the notes of 1.0.0", "Docs/ReleaseNotes/1.0.0/notes.md", push=True)
        self.assertIsNone(self.refresh())

    def test_the_title_follows_the_version_unless_a_person_changed_it(self):
        self.commit("develop", "docs: words", "B.md", push=True)
        self.refresh()
        self.assertEqual(self.open[0]["title"], "Next release")
        self.commit("develop", "fix: bug", "C.cs", push=True)
        self.refresh()
        self.assertEqual(self.open[0]["title"], "Release 1.0.1")
        self.open[0]["title"] = "The big one"
        self.commit("develop", "feat: new", "D.cs", push=True)
        self.refresh()
        self.assertEqual(self.open[0]["title"], "The big one")

    def test_the_title_takes_the_heading_of_the_notes(self):
        self.commit("develop", "feat(arms): add settings", "C.cs", push=True)
        self.refresh()
        self.assertEqual(self.open[0]["title"], "Release 1.1.0")
        for heading in ("Better arms", "Arms, belts and storage"):
            self.commit("develop", f"## {heading}\n\nArms do more.\n", "Docs/ReleaseNotes/1.1.0/notes.md", push=True)
            self.refresh()
            self.assertEqual(self.open[0]["title"], f"Release 1.1.0 — {heading}")
        self.refresh()
        self.assertEqual(self.calls, [])
        self.commit("develop", "feat!: drop old saves", "D.cs", push=True)
        self.refresh()
        self.assertEqual(self.open[0]["title"], "Release 2.0.0 — Arms, belts and storage")

    def test_saved_notes_follow_the_number_of_the_version(self):
        files = lambda: release.git("ls-tree", "-r", "--name-only", self.tip("develop"), "Docs/ReleaseNotes").split()
        self.commit("develop", "fix: bug", "C.cs", push=True)
        self.commit("develop", "## Better arms\n\nArms do more.\n", "Docs/ReleaseNotes/1.0.1/notes.md", push=True)
        self.commit("develop", "feat: new", "D.cs", push=True)
        run = {"event": "workflow_dispatch", "status": "in_progress", "conclusion": None, "html_url": "run", "head_branch": "main", "head_sha": self.tip("main")}
        before = self.tip("develop")
        for path in (release_pr.NOTES, release_pr.BUILD):
            self.runs = [run | {"path": path}]
            self.refresh()
            self.assertEqual(self.tip("develop"), before)
        self.assertIn("/1.0.1/notes.md", self.open[0]["body"])
        self.runs = [run | {"path": release_pr.NOTES, "status": "completed"}, run | {"path": release_pr.BUILD, "head_branch": "develop"}]
        self.refresh()
        self.assertEqual(files(), ["Docs/ReleaseNotes/1.1.0/notes.md"])
        self.assertEqual(release.git("log", "-1", "--format=%s|%an", self.tip("develop")).strip(), "docs(release): move the notes of 1.0.1 to 1.1.0|github-actions[bot]")
        self.assertIn("/1.1.0/notes.md", self.open[0]["body"])
        self.assertNotIn("1.0.1", self.open[0]["body"])
        after = self.tip("develop")
        self.refresh()
        self.assertEqual((self.tip("develop"), self.calls), (after, []))

    def test_words_of_people_stay(self):
        self.commit("develop", "feat: new", "C.cs", push=True)
        self.refresh()
        self.open[0]["body"] = "Before\r\n" + self.open[0]["body"] + "\r\nAfter"
        self.runs = [{"event": "push", "status": "completed", "conclusion": "success", "html_url": "https://run", "path": release_pr.BUILD, "head_branch": "develop"}]
        self.refresh()
        body = self.open[0]["body"]
        self.assertTrue(body.startswith("Before\n<!--") and body.endswith("-->\nAfter"))
        self.assertIn("| Build and tests | ✅ [Passed](https://run) |\n| Website | ⏳ [Not started](", body)

    def test_the_website_is_checked_before_the_release(self):
        self.commit("develop", "feat: new", "Core/C.cs", push=True)
        run = lambda sha: {"id": 5, "event": "push", "status": "in_progress", "conclusion": None, "html_url": "run", "head_sha": sha, "path": release_pr.SITE}
        build = run("0" * 40) | {"path": release_pr.BUILD}
        job = lambda conclusion: {"name": "site / build", "status": "completed" if conclusion else "in_progress", "conclusion": conclusion}
        row = lambda *jobs: release_pr.site_state([build, run(checked)], lambda number: [{"name": "version", "status": "completed", "conclusion": "success"}, *jobs])
        checked = release.git("rev-parse", "HEAD").strip()
        self.assertEqual(row(), "⏳ [Running](run)")
        self.assertEqual(row(job(None)), "⏳ [Running](run)")
        self.assertEqual(row(job("success")), "✅ [Ready for this version](run)")
        self.assertEqual(row(job("failure")), "❌ [**Cannot follow this version yet**](run)")
        self.assertEqual(row(job("cancelled")), "⚠️ [**Not checked**](run)")
        self.commit("develop", "docs(release): save the notes", "Docs/ReleaseNotes/1.1.0/notes.md")
        self.assertEqual(row(job("success")), "✅ [Ready for this version](run)")
        self.commit("develop", "fix: repair", "Core/D.cs")
        self.assertEqual(row(job("success")), "⚠️ [**Changed since the last check**](run)")
        checked = "0123456789" * 4
        self.assertEqual(row(job("success")), "⚠️ [**Changed since the last check**](run)")

    def test_the_buttons_come_from_the_commit_that_changed_them(self):
        self.commit("develop", "ci: draw buttons", ".github/buttons/run-checks.svg", push=True)
        drawn = self.tip("develop")
        self.commit("develop", "feat: new", "C.cs", push=True)
        self.refresh()
        self.assertIn(f"@{drawn}/.github/buttons/run-checks.svg", self.open[0]["body"])

    @mock.patch.object(site_pages, "download", side_effect=OSError("503"))
    def test_the_rows_of_the_texts(self, _):
        self.commit("develop", "# Arms", "Docs/Gamers/Arms.md", push=True)
        self.commit("develop", "feat(arms): add settings", "C.cs", push=True)
        release_pr.sync()
        folder = Folder("1.1.0", self.root / "Docs/ReleaseNotes")
        see = lambda: release_pr.notes_state("1.1.0", "v1.0.0", "HEAD", folder)
        self.assertEqual(see(), ("⏳ Not written yet", "⏳ Waiting for the English text", ""))
        player_notes.update(folder, "v1.0.0", "HEAD", lambda changes, earlier: (GOOD, {"profile": "big", "model": "big-model", "date": "2027-01-02", "cost": 0}))
        folder.write("translations/german.md", f"<!-- English text {fingerprint(folder.notes())}. Warning: Achtung -->\nText")
        place = "https://github.com/umanamente/rimfactory-evolved/%s/develop/Docs/ReleaseNotes/1.1.0/%s"
        self.assertEqual(see(), (f"✅ Up to date, written by big-model · [Read]({place % ('blob', 'notes.md')})",
                                 f"⚠️ 1 of 29 up to date · [Read]({place % ('tree', 'translations')})", player_notes.table(folder, "v1.0.0", "HEAD")))
        self.commit("develop", "fix(arms): keep a stack", "D.cs")
        self.assertRegex(see()[0], r"^⚠️ \*\*Out of date\*\*: \[1 commit behind\]\(\S+/commit/\w+\), written by big-model · \[Read\]")
        self.assertIn(f"| ⭐ [big]({place % ('blob', 'drafts/big.md')}), **in&nbsp;use** | ⚠️ [1 commit behind](", release_pr.summary(*see(), "✅ [Passed](run)", "run", "✅ [Ready for this version](run)"))
        folder.write("commits.md", "The text knows the commits from v1.0.0 to 0123456789.")
        self.assertIn("does not match the history", see()[0])
        folder.write("notes.md", "Only words")
        self.assertIn("Cannot be published", see()[0])
        renamed = Folder("2.0.0", folder.path.parent)
        self.assertIn("/1.1.0/notes.md", release_pr.notes_state("2.0.0", "v1.0.0", "HEAD", renamed)[0])
        self.assertEqual(release_pr.notes_state(None, "v1.0.0", "HEAD")[1], "Not needed")


class Build(unittest.TestCase):
    def test_a_run_started_by_hand_does_not_count(self):
        run = lambda event, status, conclusion: {"event": event, "status": status, "conclusion": conclusion, "html_url": "run"}
        see = lambda *runs: release_pr.build_state(runs, "checks")
        self.assertEqual(see(), ("⏳ [Not started for the last commit](checks)", "checks"))
        self.assertEqual(see(run("workflow_dispatch", "completed", "success")), ("⏳ [Not started for the last commit](checks)", "checks"))
        self.assertEqual(see(run("pull_request", "completed", "action_required")), ("⏳ [**Waiting for your approval**](run)", "run"))
        self.assertEqual(see(run("pull_request", "in_progress", None), run("pull_request", "completed", "failure")), ("⏳ [Running](run)", "run"))
        self.assertEqual(see(run("pull_request", "completed", "failure")), ("❌ [**Failed**](run)", "run"))


if __name__ == "__main__":
    unittest.main()
