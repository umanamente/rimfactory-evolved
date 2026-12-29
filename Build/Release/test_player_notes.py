import contextlib
import copy
import io
import json
import os
import re
import subprocess
import tempfile
import unittest
from pathlib import Path
from unittest import mock

import note_backends
import player_notes
import release
import site_pages
from note_backends import Meter
from note_files import Folder, fingerprint, hints, markdown, parse
from player_notes import Changes, Writer, problems, update, write_with_first
from steam_text import change_note, steam_text

FILES = {
    "Docs/Gamers/Arms.md": "Open **Arm settings** and press On.",
    "Docs/maintainers/ADR/ArmJobs.md": "How arms learned new jobs",
    "Modules/Arms/Code/Arm.cs": "class Arm {}",
    "Modules/Arms/Localization/English/Keyed.xml": "<A>Arm settings</A>",
    "Modules/Arms/Localization/German/Keyed.xml": "<A>Armeinstellungen</A>",
    "Tests/Arm.cs": "class ArmTest {}",
}
SITE = [{"page": "guide/arms", "title": "Arms", "about": "Try the arms.", "picture": "live/scenes/arms.webp", "source": "guide/arms.md"},
        {"page": "decisions/arm-jobs", "title": "Old title", "about": "Old", "picture": "library/covers/arm-jobs.webp", "source": "Docs/maintainers/ADR/ArmJobs.md"}]
LOG = "abc1234\nfeat(arms): add settings\n\nBody\n\nCo-Authored-By: X <x@y>\n\0def5678\nfix(arms): keep a stack\0fed8765\ndocs: words"


def git(*args):
    if args[0] == "log":
        return LOG
    if args[0] == "diff":
        return "\0".join(FILES) + "\0" if "--name-only" in args else f"diff {args[-1]}\n+{FILES.get(args[-1], '')}"
    if args[0] == "show":
        path = args[1].split(":", 1)[1]
        if path not in FILES:
            raise subprocess.CalledProcessError(128, "git")
        return FILES[path]
    if "-E" in args:
        return ("new:Docs/Gamers/Arms.md:# Transfer **arms**\nnew:Docs/Gamers/Arms.md:Arms move [items](Items.md). They are fast.\n"
                "new:Docs/maintainers/ADR/ArmJobs.md:# New jobs\nnew:Docs/maintainers/ADR/ArmJobs.md:<!-- summary: Why arms count: a short story. -->\n"
                "new:Docs/maintainers/ADR/ArmJobs.md:In 2020 nobody counted.\nnew:Docs/maintainers/ADR/README.md:# Decisions")
    text = args[args.index("-e") + 1].lower()
    return "\n".join(f"new:{path}:1:{body}" for path, body in FILES.items() if text in body.lower())


def entry(text, *sources, name="", pages=(), picture="", developers=""):
    return {"name": name, "text": text, "developers": developers, "pages": list(pages), "picture": picture, "sources": list(sources)}


def internal(text, *sources):
    return {"text": text, "sources": list(sources)}


GOOD = {
    "title": "Better arms", "summary": "Arms do more.", "warning": [],
    "highlights": [entry('Open "Arm settings" to choose a job.', "abc1234", "Docs/Gamers/Arms.md", name="Arm settings", pages=["guide/arms", "decisions/arm-jobs"], picture="live/scenes/arms.webp")],
    "also_new": [], "fixed": [entry("Arms no longer lose a stack.", "def5678", name="Arms", developers="`Arm` forgot it.")], "good_to_know": [],
    "internal": [internal("Tests are faster.", "fed8765")], "left_out": [], "corrections": [],
    "for_translators": [{"phrase": "a stack", "meaning": "Items of one kind in one cell."}],
}


def changed(**values):
    return {**copy.deepcopy(GOOD), **values}


class FakeBackend:
    """Gives prepared answers: notes, a tool call as a tuple, or an error."""

    errors = (ConnectionError,)

    def __init__(self, *answers, price=0.0):
        self.answers, self.price, self.chats = list(answers), price, []
        self.meter = Meter({}, 0)

    def estimate(self, model, system, text):
        return self.price

    def chat(self, model, system, schema, tools, files, task):
        backend = self

        class Chat:
            def __init__(self):
                self.model, self.files, self.task, self.heard = model, files, task, []

            def next(self):
                answer = backend.answers.pop(0)
                if isinstance(answer, Exception):
                    raise answer
                return ([("t1", *answer)], None) if isinstance(answer, tuple) else ([], copy.deepcopy(answer))

            reply = say = lambda self, value: self.heard.append(value)

        self.chats.append(Chat())
        return self.chats[-1]


BEST = {"name": "Big", "writer": "big", "max_cost": 2.0}
ECONOMY = {"name": "Small", "writer": "big", "scout": "small", "max_cost": 2.0}


def setUpModule():
    offline = mock.patch.object(site_pages, "download", lambda name: {"pages.json": json.dumps(SITE), "guide/arms.md": "# Arms\n\nOpen the panel."}[name])
    offline.start()
    unittest.addModuleCleanup(offline.stop)


def write(backend, profile=BEST, changes=None):
    return Writer(backend, changes or Changes("old", "new", git), profile).write("1.1.0")


class Packet(unittest.TestCase):
    def test_guides_texts_and_code_are_always_sent(self):
        changes = Changes("old", "new", git)
        packet = changes.packet()
        self.assertEqual(changes.sent, ["Docs/Gamers/Arms.md", "Modules/Arms/Localization/English/Keyed.xml", "Modules/Arms/Code/Arm.cs"])
        self.assertIn("Body", packet)
        for hidden in ("Co-Authored-By", "Armeinstellungen", "ArmTest"):
            self.assertNotIn(hidden, packet)

    def test_files_that_do_not_fit_are_listed(self):
        limit, player_notes.PACKET_LIMIT = player_notes.PACKET_LIMIT, 0
        self.addCleanup(setattr, player_notes, "PACKET_LIMIT", limit)
        changes = Changes("old", "new", git)
        self.assertIn("did not fit", changes.packet())
        self.assertEqual(changes.sent, [])


class Checks(unittest.TestCase):
    def check(self, expected, **values):
        found = problems(changed(**values), Changes("old", "new", git))
        self.assertTrue(any(expected in p for p in found), found)

    def test_good_notes_pass(self):
        self.assertEqual(problems(GOOD, Changes("old", "new", git)), [])

    def test_a_forgotten_commit_is_found(self):
        self.check("def5678 is neither", fixed=[])

    def test_a_commit_may_be_left_out_with_a_reason(self):
        notes = changed(fixed=[], for_translators=[], left_out=[{"commit": "def5678", "reason": "Not visible"}])
        self.assertEqual(problems(notes, Changes("old", "new", git)), [])

    def test_an_invented_source_is_found(self):
        self.check("Not a commit", also_new=[entry("Arms are new.", "abc1234", "Docs/No.md")])

    def test_an_invented_button_is_found(self):
        self.check("do not contain", summary='Press "Magic".')

    def test_a_long_entry_is_found(self):
        self.check("Shorten it to 180", also_new=[entry("word " * 41, "abc1234")])
        self.check("Shorten it to 280", summary="word " * 61)

    def test_the_parts_have_limits(self):
        self.check("at most 4", good_to_know=[entry("Arms move.", "abc1234")] * 5)
        self.check("at most 1", warning=[entry("Arms move.", "abc1234")] * 2)

    def test_names_and_pages_are_checked(self):
        self.check("must begin with its name", fixed=[entry("Arms move.", "def5678", name="Belts")])
        self.check("needs a name", highlights=[entry("Arms move.", "abc1234")])
        for page in ("guide/belts", "Docs/Gamers/Arms.md", "https://x.y/z"):
            self.check("Not in the list of pages", highlights=[entry("Arms move.", "abc1234", name="Arms", pages=[page])])
        self.check("at most 0 pages", warning=[entry("Arms move.", "abc1234", pages=["help/arms"])])
        self.check("at most 1 pages", also_new=[entry("Arms move.", "abc1234", pages=["help/arms", "guide/arms"])])
        self.check("only once: guide/arms", also_new=[entry("Arms move.", "abc1234", pages=["guide/arms"])])

    def test_a_site_that_does_not_answer_breaks_nothing(self):
        with mock.patch.object(site_pages, "download", side_effect=OSError("503")):
            changes = Changes("old", "new", git)
            self.assertEqual(problems(GOOD, changes), [])
            self.assertEqual(sorted(changes.pages), ["decisions/arm-jobs", "help/arms"])

    def test_the_notes_for_developers_are_checked(self):
        for text, expected in (("Uses `Magic`.", "name `Magic`"), ("See #12", "plain text"), ("A **bold** word", "plain text"), ("word " * 70, "Shorten it to 300")):
            self.check(expected, internal=[internal(text, "abc1234")])
            self.check(expected, also_new=[entry("Arms move.", "abc1234", developers=text)])
        self.check("Not a commit", internal=[internal("Faster.", "Docs/No.md")])
        self.check("at most 8", internal=[internal("Faster.", "abc1234")] * 9)

    def test_code_may_have_signs(self):
        self.assertEqual(problems(changed(internal=[internal("Now `class Arm {}`.", "abc1234")]), Changes("old", "new", git)), [])

    def test_a_commit_only_for_developers_is_forgotten(self):
        self.check("def5678 is neither", fixed=[], internal=[internal("Faster.", "def5678")])

    def test_hints_belong_to_the_text(self):
        self.check("does not contain the phrase", for_translators=[{"phrase": "a belt", "meaning": "A machine."}])
        self.check("A hint must have", for_translators=[{"phrase": "a stack", "meaning": ""}])

    def test_many_hints_are_kept_with_a_warning(self):
        notes, heard = changed(for_translators=GOOD["for_translators"] * 51), []
        self.assertEqual(problems(notes, Changes("old", "new", git)), [])
        player_notes.many_hints(notes, heard.append)
        player_notes.many_hints(GOOD, heard.append)
        self.assertEqual(heard, ["There are 51 hints for translators, more than the usual 50. All of them are used"])

    def test_shouting_is_refused(self):
        self.check("exclamation", summary="Arms do more!")
        self.check("emoji", summary="Arms do more \U0001f680")

    def test_formatting_is_refused(self):
        self.check("plain text", summary="See #12")
        self.check("plain text", summary="A **bold** word")


class Scenario(unittest.TestCase):
    def test_draft_and_review_share_the_files(self):
        backend = FakeBackend(GOOD, changed(title="Checked"))
        self.assertEqual(write(backend)["title"], "Checked")
        first, second = backend.chats
        self.assertEqual(first.files, second.files)
        self.assertIn("Better arms", second.task)

    def test_the_model_can_open_other_files(self):
        backend = FakeBackend(("read_file", {"path": "Tests/Arm.cs"}), GOOD, GOOD)
        write(backend)
        self.assertEqual(backend.chats[0].heard, [[("t1", "class ArmTest {}", False)]])

    def test_the_model_can_look_at_the_previous_release(self):
        asked = []
        changes = Changes("old", "new", lambda *args: asked.append(args) or git(*args).replace("new:", f"{args[6]}:") if args[0] == "grep" else git(*args))
        self.assertEqual(changes.tool("search_before", {"text": "arm settings"})[0].splitlines()[0], "Docs/Gamers/Arms.md:1:Open **Arm settings** and press On.")
        self.assertIn("old", asked[0])

    def test_the_model_chooses_pages_and_the_program_adds_the_picture(self):
        answer = changed(highlights=[{k: v for k, v in GOOD["highlights"][0].items() if k != "picture"} | {"pages": ["/guide/arms/", "decisions/arm-jobs"]}])
        backend = FakeBackend(("read_page", {"page": "guide/arms"}), ("read_page", {"page": "help/arms"}), ("read_page", {"page": "x"}), answer, answer)
        self.assertEqual(write(backend), GOOD)
        self.assertIn("help/arms | Transfer arms | Arms move items. They are fast.\ndecisions/arm-jobs | New jobs | Why arms count: a short story.\n", backend.chats[0].files)
        self.assertEqual([(heard[0][1][:20], heard[0][2]) for heard in backend.chats[0].heard], [("# Arms\n\nOpen the pan", False), ("Open **Arm settings*", False), ("Cannot read it. Chec", True)])
        self.assertNotIn("picture", backend.chats[1].task)

    def test_only_a_live_demo_gives_its_picture(self):
        notes = changed(highlights=[GOOD["highlights"][0] | {"pages": ["decisions/arm-jobs"]}])
        self.assertEqual(player_notes.with_pictures(notes, Changes("old", "new", git).pages)["highlights"][0]["picture"], "")

    def test_a_picture_that_a_person_removed_does_not_return(self):
        earlier = changed(highlights=[GOOD["highlights"][0] | {"picture": ""}])
        self.assertEqual(player_notes.with_pictures(copy.deepcopy(GOOD), Changes("old", "new", git).pages, earlier)["highlights"][0]["picture"], "")

    def test_the_scout_puts_aside_only_files_it_was_given(self):
        seen = lambda path, noticeable: {"path": path, "change": "Renamed", "noticeable": noticeable}
        answer = {"files": [seen("Modules/Arms/Code/Arm.cs", False), seen("Docs/Gamers/Arms.md", False)]}
        backend, changes = FakeBackend(answer, GOOD, GOOD), Changes("old", "new", git)
        write(backend, ECONOMY, changes)
        self.assertEqual([c.model for c in backend.chats], ["small", "big", "big"])
        self.assertNotIn("Docs/Gamers", backend.chats[0].files)
        self.assertEqual(list(changes.minor), ["Modules/Arms/Code/Arm.cs"])
        self.assertIn("Docs/Gamers/Arms.md", changes.sent)
        self.assertIn("Arm.cs: Renamed", backend.chats[1].files)

    def test_a_file_the_scout_forgets_stays(self):
        changes = Changes("old", "new", git)
        write(FakeBackend({"files": []}, GOOD, GOOD), ECONOMY, changes)
        self.assertIn("Modules/Arms/Code/Arm.cs", changes.sent)

    def test_a_report_replaces_the_code_and_only_the_code(self):
        told = {"files": [{"path": "Modules/Arms/Code/Arm.cs", "change": "Holds 7 stacks", "check": True}]}
        backend, helper, changes = FakeBackend(GOOD, GOOD), FakeBackend(told), Changes("old", "new", git)
        Writer(backend, changes, BEST, (helper, "free")).write("1.1.0")
        self.assertIn("Arm.cs CHECK: Holds 7 stacks", backend.chats[0].files)
        self.assertNotIn("class Arm {}", backend.chats[0].files)
        self.assertIn("Open **Arm settings**", backend.chats[0].files)

    def test_without_the_report_the_writer_reads_everything(self):
        backend = FakeBackend(GOOD, GOOD)
        Writer(backend, Changes("old", "new", git), BEST, (FakeBackend(ConnectionError("503")), "free")).write("1.1.0")
        self.assertIn("class Arm {}", backend.chats[0].files)

    def test_problems_are_sent_back_twice(self):
        backend = FakeBackend(changed(fixed=[]), GOOD, GOOD)
        write(backend)
        self.assertIn("def5678", backend.chats[0].heard[0])
        with self.assertRaises(RuntimeError):
            write(FakeBackend(changed(fixed=[]), changed(fixed=[]), changed(fixed=[])))

    def test_every_answer_is_kept_with_its_mistakes(self):
        with tempfile.TemporaryDirectory() as place:
            folder = Path(place) / "attempts"
            backend = FakeBackend(changed(fixed=[]), GOOD, *[changed(title="Worse", fixed=[])] * 3)
            with self.assertRaises(RuntimeError):
                Writer(backend, Changes("old", "new", git), BEST, attempts=folder / "glm").write("1.1.0")
            files = {path.name: path.read_text(encoding="utf-8") for path in folder.iterdir()}
        self.assertEqual(sorted(files), ["glm-1-text.md", "glm-2-text.md", "glm-3-review.md", "glm-4-review.md", "glm-5-review.md"])
        self.assertIn("Sent back because of these mistakes:\n\n- Commit def5678 is neither used nor left out\n", files["glm-1-text.md"])
        self.assertIn("Accepted.\n\n---\n\n## Better arms\n", files["glm-2-text.md"])
        self.assertIn('- "a stack": Items of one kind in one cell.', files["glm-2-text.md"])
        self.assertIn("Given up because", files["glm-5-review.md"])
        self.assertIn("## Worse", files["glm-5-review.md"])

    def test_the_model_learns_how_much_is_too_long(self):
        size = player_notes.length(GOOD)
        self.assertIn(f"The parts for players have {size} characters, 7 more than allowed", player_notes.wrong_texts(GOOD, Changes("old", "new", git), size - 7)[0])


def later(*args):
    """The same history, but the text knows everything before the fix."""
    if args[0] == "log" and "--format=%h" in args:
        return "def5678\n"
    if args[0] == "diff" and "--name-only" in args and "known" in args:
        return "Modules/Arms/Code/Arm.cs\0"
    return git(*args)


class Completion(unittest.TestCase):
    EARLIER = parse(markdown(changed(fixed=[], for_translators=[], also_new=[entry("Arms turn, as I wrote.", "abc1234")])))

    def complete(self, *answers, earlier=EARLIER):
        changes, backend = Changes("old", "new", later, "known"), FakeBackend(*answers)
        return Writer(backend, changes, BEST).write("1.1.0", earlier), backend.chats[0], changes

    def test_only_later_changes_are_sent(self):
        notes = self.EARLIER | {"fixed": GOOD["fixed"]}
        result, chat, changes = self.complete(notes, notes)
        self.assertEqual(result, notes)
        self.assertEqual((changes.must_mention(), changes.sent), (["def5678"], ["Modules/Arms/Code/Arm.cs"]))
        self.assertIn("def5678 NEW", chat.files)
        self.assertIn("## abc1234\nfeat(arms): add settings\n\n", chat.files)
        self.assertIn("as I wrote", chat.task)
        self.assertIn("Leave the finished entries", chat.heard[0])

    def test_words_of_a_person_are_asked_back(self):
        wrong = self.EARLIER | {"fixed": GOOD["fixed"], "also_new": [entry("Arms rotate.", "abc1234")]}
        chat = self.complete(wrong, wrong)[1]
        self.assertIn("letter by letter, except where the new commits make them wrong:\n- Arms turn, as I wrote.", chat.heard[0])

    def test_the_new_commit_must_appear(self):
        with self.assertRaises(RuntimeError):
            self.complete(*[self.EARLIER] * 4)


ORIGIN = {"profile": "big", "model": "big-model", "date": "2027-01-02", "cost": 1.5}


class Saved(unittest.TestCase):
    """The folder of a version in a real repository."""

    def setUp(self):
        place = tempfile.TemporaryDirectory()
        self.addCleanup(place.cleanup)
        self.root = Path(place.name)
        self.enterContext(mock.patch.object(release, "ROOT", self.root))
        release.git("init", "-q", "-b", "main")
        for key, value in (("user.name", "x"), ("user.email", "x@y"), ("commit.gpgsign", "false")):
            release.git("config", key, value)
        (self.root / "Docs/Gamers").mkdir(parents=True)
        (self.root / "Docs/Gamers/Arms.md").write_text("# Arms\n")
        self.commit("feat: begin")
        release.git("tag", "v1.0.0")
        self.commit("feat(arms): add settings")
        self.folder = Folder("1.1.0", self.root / "Docs/ReleaseNotes")

    def commit(self, title, file="Arm.cs"):
        (self.root / file).write_text(title)
        release.git("add", "-A")
        release.git("commit", "-q", "-m", title)

    def update(self, notes=GOOD, **options):
        self.asked = []
        return update(self.folder, "v1.0.0", "HEAD", lambda changes, earlier: self.asked.append((changes, earlier)) or (notes, ORIGIN), **options)

    def draft(self, again=False, **texts):
        """Writes drafts. The keywords are profiles with their notes, or None when the model fails."""
        self.asked = {}

        def write(profile, changes, earlier):
            self.asked[profile] = changes, earlier
            return texts[profile] and (texts[profile], ORIGIN | {"profile": profile, "model": f"big-{profile}"})
        return player_notes.write_drafts(self.folder, "v1.0.0", "HEAD", list(texts), write, again)

    def test_a_finished_text_is_kept(self):
        self.assertEqual(self.update(), "written")
        text = self.folder.read("notes.md").replace("Arms do more.", "Arms do what I say.")
        self.folder.write("notes.md", text)
        self.commit("docs: explain arms")
        self.assertEqual((self.update(), self.asked, self.folder.read("notes.md")), ("kept", [], text))

    def test_a_later_feature_completes_it(self):
        self.update()
        self.commit("fix(arms): keep a stack")
        self.assertEqual(self.update(), "completed")
        changes, earlier = self.asked[0]
        self.assertEqual((len(changes.commits), len(changes.must_mention()), earlier["title"]), (2, 1, "Better arms"))
        self.assertIn("### Fixed and improved\n\n- Keep a stack", self.folder.read("commits.md"))
        self.assertEqual(self.update(), "kept")

    def test_the_draft_follows_the_text_until_a_person_corrects_it(self):
        self.update()
        self.commit("fix(arms): keep a stack")
        self.update(changed(title="Safer arms"))
        origin = self.folder.drafts()["big"]
        self.assertEqual((self.folder.draft("big")["title"], origin["commit"], origin["cost"]), ("Safer arms", self.folder.known(), 3.0))
        self.folder.save(changed(title="My arms"))
        self.commit("fix(arms): keep two stacks")
        self.assertEqual(self.update(changed(title="Other arms")), "completed")
        self.assertEqual(self.folder.draft("big")["title"], "Safer arms")

    def test_the_status_costs_nothing(self):
        see = lambda: player_notes.status(self.folder, "v1.0.0", "HEAD")
        self.assertEqual((see()["text"], len(see()["translations"]["missing"])), ("missing", 29))
        self.update()
        self.folder.write("translations/german.md", f"<!-- English text {fingerprint(self.folder.notes())}. Warning: Achtung -->\nText")
        self.folder.write("translations/french.md", "By hand")
        self.commit("fix(arms): keep a stack")
        found = see()
        self.assertEqual((found["version"], found["text"], len(found["new_commits"])), ("1.1.0", "outdated", 1))
        self.assertEqual((found["translations"]["finished"], found["translations"]["outdated"], len(found["translations"]["missing"])), (["german"], ["french"], 27))

    def test_a_text_without_a_list_of_commits_is_finished(self):
        self.folder.write("notes.md", "## By hand\n\nI wrote this.\n\n### Fixed\n- One.\n- Two.")
        self.assertEqual(self.update(), "kept")
        self.assertIn("- One.\n\n- Two.\n", self.folder.read("notes.md"))

    def test_it_can_be_written_again(self):
        self.update()
        self.assertEqual((self.update(again=True), self.asked[0][1]), ("written", None))

    def test_the_author_is_known(self):
        self.update()
        self.assertEqual(self.folder.authors(), ["Written by big-model, profile big, 2027-01-02."])
        self.assertEqual((self.folder.draft("big"), self.folder.drafts()["big"]["model"]), (self.folder.notes(), "big-model"))
        self.commit("fix(arms): keep a stack")
        self.update()
        self.assertEqual(self.folder.authors()[1:], ["Completed by big-model, profile big, 2027-01-02."])

    def test_every_model_has_its_own_draft(self):
        self.assertEqual(self.draft(one=GOOD, two=changed(title="Other arms"), three=None), {"one": "written", "two": "written", "three": "failed"})
        self.assertEqual((self.folder.notes(), list(self.folder.drafts())), (None, ["one", "two"]))
        self.assertIn("\n*A draft of big-two, 2027-01-02, $1.50. It knows the commits up to ", self.folder.read("drafts/two.md"))
        self.assertEqual(self.draft(one=GOOD, three=GOOD), {"one": "kept", "three": "written"})
        self.assertEqual(list(self.asked), ["three"])
        self.assertEqual(self.draft(one=GOOD, again=True), {"one": "written"})
        self.commit("fix(arms): keep a stack")
        self.assertEqual(self.table().count("| ⚠️ [1 commit behind]("), 3)
        self.assertEqual(self.draft(two=changed(title="More arms")), {"two": "completed"})
        self.assertEqual((self.asked["two"][1]["title"], self.folder.drafts()["two"]["cost"]), ("Other arms", 3.0))

    def table(self):
        return player_notes.table(self.folder, "v1.0.0", "HEAD")

    def test_the_table_compares_the_drafts(self):
        self.assertEqual(self.table(), "")
        self.draft(glm=changed(title="Other arms"), openai=changed(summary="Arms do `more`."))
        self.folder.save_draft("glm", self.folder.drafts()["glm"] | {"cost": 0}, self.folder.draft("glm"))
        player_notes.take(self.folder, "v1.0.0", "HEAD", "glm")
        place = "https://github.com/umanamente/rimfactory-evolved/blob/develop/Docs/ReleaseNotes/1.1.0/drafts"
        first, second = self.table().splitlines()[2:]
        self.assertTrue(first.startswith(f"| ⭐ [GLM 5.3]({place}/glm.md), **in&nbsp;use** | ✅ Up to date"))
        self.assertRegex(first, r" \| free \| \d+&nbsp;characters \| Jan&nbsp;2 \|$")
        self.assertTrue(second.startswith(f"| [OpenAI GPT-6.3 Astra]({place}/openai.md) | ✅ Up to date<br>"))
        self.assertIn("⚠️ Only plain text is allowed: Arms do `more`.", second)
        self.assertIn(" | $1.50 | ", second)
        self.folder.write("notes.md", self.folder.read("notes.md").replace("Arms do more.", "Arms do what I say."))
        self.folder.write("drafts/openai.md", self.folder.read("drafts/openai.md").replace("### Highlights", "### Magic | tricks"))
        self.commit("fix(arms): keep a stack")
        self.commit("feat(arms): add a crane")
        first, second = self.table().splitlines()[2:]
        self.assertIn("**in&nbsp;use**, changed since | ⚠️ [2 commits behind](https://github.com/umanamente/rimfactory-evolved/compare/", first)
        self.assertIn("| ❌ Cannot be used, line ", second)
        self.assertIn("### Magic \\| tricks | $1.50 |  | Jan&nbsp;2 |", second)
        self.folder.save_draft("openai", ORIGIN | {"commit": "0123456789"}, GOOD)
        self.assertIn("| ⚠️ Older than the present history", self.table())

    def test_a_draft_becomes_the_text(self):
        self.update()
        self.draft(one=changed(title="Other arms"))
        self.commit("fix(arms): keep a stack")
        player_notes.take(self.folder, "v1.0.0", "HEAD", "one")
        notes = self.folder.notes()
        self.assertEqual((notes["title"], notes["for_translators"], self.folder.authors()), ("Other arms", GOOD["for_translators"], ["Written by big-one, profile one, 2027-01-02."]))
        self.assertEqual(len(player_notes.status(self.folder, "v1.0.0", "HEAD")["new_commits"]), 1)
        with self.assertRaisesRegex(ValueError, "no draft of two. There are: big, one"):
            player_notes.take(self.folder, "v1.0.0", "HEAD", "two")
        self.folder.save_draft("one", ORIGIN | {"commit": "0123456789"}, GOOD)
        self.assertRaisesRegex(ValueError, "history has changed", player_notes.take, self.folder, "v1.0.0", "HEAD", "one")

    def test_a_new_draft_can_become_the_text_at_once(self):
        warnings = []
        use = lambda done: player_notes.take_new(self.folder, "v1.0.0", "HEAD", done, warnings.append)
        self.update()
        use(self.draft(one=None))
        self.assertEqual((self.folder.notes()["title"], warnings), ("Better arms", []))
        use(self.draft(one=changed(title="Other arms")))
        self.assertEqual((self.folder.notes()["title"], self.folder.authors()), ("Other arms", ["Written by big-one, profile one, 2027-01-02."]))
        self.assertIn("**in&nbsp;use** |", self.table().splitlines()[2])
        use(self.draft(two=changed(title="More arms"), three=changed(title="New arms")))
        self.assertEqual(self.folder.notes()["title"], "Other arms")
        self.assertRegex(*warnings, "none of them is used")

    def test_the_page_of_the_run_compares_the_drafts(self):
        done = self.draft(one=GOOD, two=None)
        page = player_notes.compared(self.folder, "v1.0.0", "HEAD", done, {"one": "Two requests"})
        self.assertIn("\n\nThis run: one written, two failed.\n\n", page)
        self.assertIn("<b>one</b>: Better arms</summary>\n\n## Better arms\n", page)

    def test_an_unknown_history_does_not_hurt(self):
        self.update()
        self.folder.write("commits.md", "The text knows the commits from v1.0.0 to 0123456789.")
        self.assertEqual(self.update(), "kept")

    def test_a_rewritten_history_is_compared_by_titles(self):
        self.commit("docs: explain arms")
        self.update()
        release.git("switch", "-q", "--detach", "v1.0.0")
        for title in ("feat(arms): add settings", "docs: explain arms", "feat: add a crane"):
            self.commit(title, f"{title[-5:].strip()}.cs")
        self.assertEqual(self.update(), "completed")
        changes = self.asked[0][0]
        self.assertEqual([text for sha, text in changes.commits if sha in changes.new], ["feat: add a crane"])

    def test_a_squashed_release_is_finished(self):
        self.update()
        release.git("switch", "-q", "--detach", "v1.0.0")
        self.commit("feat: release 1.1.0")
        self.assertEqual(self.update(), "kept")

    def test_the_version_comes_from_the_tags(self):
        self.assertEqual(player_notes.span(), ("1.1.0", "v1.0.0", "HEAD"))
        release.git("switch", "-q", "-c", "develop")
        release.git("switch", "-q", "main")
        release.git("commit", "-q", "--allow-empty", "-m", "Merge develop")
        release.git("tag", "v1.1.0")
        release.git("switch", "-q", "develop")
        self.assertIsNone(player_notes.span()[0])  # The tag stands on main, but its commits are released.
        self.commit("fix: more")
        self.assertEqual(player_notes.span(), ("1.1.1", "v1.1.0", "HEAD"))
        self.assertEqual(player_notes.span("1.1.0"), ("1.1.0", "v1.0.0", "v1.1.0"))

    @mock.patch.dict(os.environ, {"GITHUB_BASE_REF": "main"})
    def test_mistakes_of_a_person_are_found(self):
        def found():
            heard = []
            player_notes.check(self.folder, "v1.0.0", "HEAD", heard.append)
            return heard
        self.assertEqual(found(), [])
        self.update()
        self.folder.write("notes.md", self.folder.read("notes.md").replace("Arms do more", 'Press "Magic"'))
        self.commit("fix(arms): keep a stack")
        heard = "\n".join(found())
        self.assertIn("do not contain the name", heard)
        self.assertIn("does not know the commit", heard)
        with mock.patch.dict(os.environ, {"GITHUB_BASE_REF": "develop"}):
            self.assertNotIn("does not know the commit", "\n".join(found()))
        for text in ("## T\n\nS\n\n### Magic\n\n- A", "S", "## T\n\n" + "ж" * 4000):
            self.folder.write("notes.md", text)
            self.assertRaises(ValueError, found)


class Profiles(unittest.TestCase):
    def run_all(self, **backends):
        settings = {"profiles": {n: BEST for n in backends}, "prices": {}}
        connect = lambda settings, name, keys, prices: backends[name]
        return write_with_first(settings, list(backends), {}, Changes("old", "new", git), "1.1.0", connect)

    def test_the_next_profile_takes_over(self):
        name, _, notes, failed = self.run_all(
            nokey=None, empty=FakeBackend(ConnectionError("credit balance is too low")),
            large=FakeBackend(price=1.5), good=FakeBackend(GOOD, GOOD), unused=FakeBackend())
        self.assertEqual((name, notes), ("good", GOOD))
        for part, reason in zip(("nokey: no key", "too low", "too large"), failed, strict=True):
            self.assertIn(part, reason)

    def test_nothing_is_written_when_all_fail(self):
        self.assertIsNone(self.run_all(empty=FakeBackend(ConnectionError("down")))[2])

    def test_the_settings_are_complete(self):
        settings = json.loads(player_notes.SETTINGS.read_text(encoding="utf-8"))
        self.assertIn(settings["use"], settings["modes"])
        self.assertNotIn("claude-subscription", settings["modes"]["claude-api"])
        for name in {n for names in (*settings["modes"].values(), settings["drafts"]) for n in names}:
            profile = settings["profiles"][name]
            self.assertIn(profile["provider"], settings["providers"])
            if profile["max_cost"]:
                for model in filter(None, (profile["writer"], profile["translator"], profile.get("scout"))):
                    self.assertIn(model, settings["prices"])

    def test_the_form_offers_modes_that_exist(self):
        settings = json.loads(player_notes.SETTINGS.read_text(encoding="utf-8"))
        form = (player_notes.SETTINGS.parents[2] / ".github/workflows/release-notes.yml").read_text(encoding="utf-8")
        first, *options = re.findall(r"(?m)^ +- (.+)$", form.split("      writer:\n")[1].split("      version:")[0])
        modes = json.loads(re.search(r"fromJSON\('(\{.+?\})'\)", form, re.DOTALL)[1])
        self.assertEqual(list(modes), options)
        self.assertNotIn(first, modes)
        self.assertEqual({label for label, mode in modes.items() if mode == "all"}, {"All of them, only for drafts"})
        self.assertLessEqual(set(modes.values()) - {"all"}, set(settings["modes"]))
        for label, mode in modes.items():
            if mode != "all":  # The table of the drafts has the same names.
                self.assertEqual(label, "{name}, {pays}".format_map(settings["profiles"][mode]))
        for provider in settings["providers"].values():
            self.assertEqual(form.count(f"          {provider['key']}: ${{{{ secrets.{provider['key']} }}}}\n"), 3)

    def test_no_paid_model_steps_in_for_a_free_one(self):
        settings = json.loads(player_notes.SETTINGS.read_text(encoding="utf-8"))
        free = {"gemini", "openrouter"}
        for mode, names in settings["modes"].items():
            self.assertEqual(note_backends.order(settings, mode)[0], mode)  # A draft is named after the first profile.
            if settings["profiles"][mode]["provider"] in free:
                self.assertEqual({settings["profiles"][name]["provider"] for name in names}, free)
        self.assertEqual(note_backends.order(settings, "claude-api-economy"), ["claude-api-economy"])
        self.assertRaises(SystemExit, note_backends.order, settings, "all")

    def test_the_meter_stops_at_the_limit(self):
        meter = Meter({"big": {"input": 4.0, "output": 20.0}}, max_cost=0.02)
        meter.start()
        meter.add("big", input=1000, output=1000, cache_read=None)
        self.assertAlmostEqual(meter.cost, 0.024)
        self.assertRaises(RuntimeError, meter.start)


class OpenAi(unittest.TestCase):
    """The package of OpenAI is replaced, so these tests cost nothing."""

    def write(self, *answers):
        self.requests = []

        def create(**request):
            self.requests.append(copy.deepcopy(request))
            events = answers[len(self.requests) - 1]
            stream = mock.MagicMock()
            stream.__enter__.return_value = events if isinstance(events, list) else [mock.Mock(spec=["type"], type="response.output_text.delta"), events]
            return stream

        package = mock.Mock(OpenAIError=ConnectionError)
        package.OpenAI.return_value.responses.create = create
        settings = json.loads(player_notes.SETTINGS.read_text(encoding="utf-8"))
        with mock.patch.dict("sys.modules", openai=package):
            return write_with_first(settings, ["openai"], {"OPENAI_API_KEY": "key\n"}, Changes("old", "new", git), "1.1.0")

    @staticmethod
    def answer(notes=None, *calls, status="completed", reason=None):
        output = [mock.Mock(type="reasoning"), *(mock.Mock(type="function_call", call_id=f"c{i}", arguments=json.dumps(values)) for i, (_, values) in enumerate(calls))]
        for item, (name, _) in zip(output[1:], calls):
            item.name = name
        for item in output:
            item.model_dump.return_value = {"type": item.type}
        details = mock.Mock(cached_tokens=8000, cache_write_tokens=1000)
        response = mock.Mock(output=output, output_text=json.dumps(notes) if notes else "", status=status, incomplete_details=reason and mock.Mock(reason=reason),
                             usage=mock.Mock(input_tokens=10000, output_tokens=500, input_tokens_details=details))
        return mock.Mock(type=f"response.{status}", response=response)

    def test_the_files_are_marked_for_the_cache_and_every_token_is_paid_once(self):
        name, writer, notes, _ = self.write(self.answer(GOOD), self.answer(GOOD))
        self.assertEqual((name, notes), ("openai", GOOD))
        first, second = (request["input"][0]["content"] for request in self.requests)
        self.assertEqual(first[0], second[0])
        self.assertIn("class Arm {}", first[0]["text"])
        self.assertIn("prompt_cache_breakpoint", first[0])
        self.assertAlmostEqual(writer.backend.meter.cost, 2 * (1000 * 8 + 1000 * 10 + 8000 * 0.4 + 500 * 40) / 1e6)

    def test_an_opened_file_follows_the_thoughts_of_the_model(self):
        self.write(self.answer(None, ("read_file", {"path": "Tests/Arm.cs"})), self.answer(GOOD), self.answer(GOOD))
        thought, call, result = self.requests[1]["input"][1:]
        self.assertEqual([thought["type"], call["type"], result["call_id"]], ["reasoning", "function_call", "c0"])
        self.assertIn("class ArmTest {}", result["output"])

    def test_a_missing_answer_is_a_reason_to_go_on(self):
        broken = mock.Mock(type="response.failed", response=mock.Mock(usage=None, error=mock.Mock(message="server is busy")))
        for answer, reason in ((self.answer(status="incomplete", reason="max_output_tokens"), "max_output_tokens"), (self.answer(), "refused"), (broken, "busy"),
                               ([], "connection ended"), ([mock.Mock(type="error", message="no credits")], "no credits")):
            _, _, notes, failed = self.write(answer)
            self.assertIsNone(notes)
            self.assertIn(reason, failed[0])


class Free(unittest.TestCase):
    def write(self, *answers, names=("glm",)):
        busy, overloaded = (type(name, (ConnectionError,), {}) for name in ("RateLimitError", "InternalServerError"))
        silent = type("APIConnectionError", (ConnectionError,), {})
        package = mock.Mock(OpenAIError=ConnectionError, RateLimitError=busy, InternalServerError=overloaded, APIConnectionError=silent)
        notes = mock.Mock(finish_reason="stop", message=mock.Mock(content=json.dumps(GOOD), tool_calls=None))
        package.OpenAI.return_value.chat.completions.create.side_effect = [{"503": overloaded, "silent": silent}.get(a, busy)(a) if isinstance(a, str) else mock.Mock(choices=[notes], usage=mock.Mock(prompt_tokens=9, completion_tokens=9)) for a in answers]
        settings = json.loads(player_notes.SETTINGS.read_text(encoding="utf-8"))
        self.create = package.OpenAI.return_value.chat.completions.create
        self.waited = 0

        def sleep(seconds):
            self.waited += seconds

        with mock.patch.dict("sys.modules", openai=package), mock.patch("time.sleep", sleep), mock.patch("time.monotonic", lambda: self.waited), \
                contextlib.redirect_stderr(io.StringIO()) as self.log:
            return write_with_first(settings, names, {"OPENROUTER_API_KEY": "key"}, Changes("old", "new", git), "1.1.0", patience=3600)

    def test_it_waits_for_a_busy_model(self):
        self.assertEqual(self.write("busy", "503", "silent", GOOD, GOOD)[2], GOOD)
        self.assertEqual(self.waited, 30 + 60 + 120)
        self.assertIn("GLM 5.3 is busy, retry in 30 s, 60 min left\nGLM 5.3 writes the text\n", self.log.getvalue())
        self.assertIn("GLM 5.3 does not answer, retry in 2 min, 58 min left\nGLM 5.3 does not answer, retry in 1 min", self.log.getvalue())

    def test_it_waits_longer_when_nobody_steps_in(self):
        self.assertIsNone(self.write(*["busy"] * 99)[2])
        self.assertEqual(self.waited, 3600)
        self.assertIsNone(self.write(*["busy"] * 99, names=["glm", "intellect"])[2])
        self.assertEqual(self.waited, 450 + 3600)

    def test_it_thinks_as_long_as_the_provider_is_told(self):
        self.write(GOOD, GOOD)
        self.assertEqual(self.create.call_args.kwargs["reasoning_effort"], "high")

    def test_it_does_not_wait_for_the_next_day(self):
        for limit in "free-models-per-day", "GenerateRequestsPerDayPerProjectPerModel-FreeTier":
            self.assertIn(limit, self.write(limit)[3][0])
            self.assertEqual(self.waited, 0)


class Subscription(unittest.TestCase):
    """Claude Code itself is replaced, so these tests use no limits."""

    def write(self, *answers):
        self.runs = []

        def run(command, **options):
            self.runs.append((command, options))
            answer = answers[len(self.runs) - 1]
            return mock.Mock(stdout=json.dumps(answer) if answer else "", stderr="no login", returncode=1)

        settings = json.loads(player_notes.SETTINGS.read_text(encoding="utf-8"))
        with mock.patch.dict(os.environ, {"ANTHROPIC_API_KEY": "paid"}), mock.patch("shutil.which", return_value="claude"), \
                mock.patch("subprocess.run", run):
            return write_with_first(settings, ["claude-subscription"], {"CLAUDE_CODE_OAUTH_TOKEN": "token\n"}, Changes("old", "new", git), "1.1.0")

    @staticmethod
    def answer(notes, *calls):
        return {"session_id": "s1", "usage": {"input_tokens": 9000}, "structured_output": {
            "open": [{"tool": tool, "value": value} for tool, value in calls], "answer": notes}}

    def test_it_uses_the_token_and_never_the_paid_key(self):
        name, writer, notes, _ = self.write(self.answer(None), self.answer(GOOD), self.answer(GOOD))
        self.assertEqual((name, notes, writer.backend.meter.cost), ("claude-subscription", GOOD, 0))
        env = self.runs[0][1]["env"]
        self.assertEqual(env["CLAUDE_CODE_OAUTH_TOKEN"], "token")
        self.assertNotIn("ANTHROPIC_API_KEY", env)

    def test_files_are_opened_in_the_same_conversation(self):
        self.write(self.answer(None), {**self.answer(None, ("read_file", "Tests/Arm.cs")), "session_id": "s2"}, self.answer(GOOD), self.answer(GOOD))
        self.assertEqual(self.runs[2][0][-2:], ["--resume", "s2"])
        self.assertIn("class ArmTest {}", self.runs[2][1]["input"])

    def test_the_files_are_sent_once(self):
        self.write(self.answer(None), self.answer(GOOD), self.answer(GOOD))
        self.assertEqual(["class Arm {}" in run[1]["input"] for run in self.runs], [True, False, False])
        self.assertNotIn("--resume", self.runs[0][0])
        for run in self.runs[1:]:
            self.assertEqual(run[0][-3:], ["--resume", "s1", "--fork-session"])

    def test_a_used_up_limit_is_a_reason_to_go_on(self):
        for answers, reason in (([{"is_error": True, "result": "You've hit your session limit"}], "session limit"), ([None], "no login"),
                                ([self.answer(None), self.answer(None)], "neither notes")):
            _, _, notes, failed = self.write(*answers)
            self.assertIsNone(notes)
            self.assertIn(reason, failed[0])


class Text(unittest.TestCase):
    FULL = changed(warning=[entry("Check the limits.", "abc1234")], also_new=[entry("One.", "abc1234"), entry("Two.", "abc1234")])

    def test_markdown(self):
        self.assertEqual(markdown(self.FULL), """## Better arms

Arms do more.

> [!WARNING]
> Check the limits.

*The notes with a line on the left are for developers.*

### Highlights

**Arm settings**\\
![Arm settings](https://umanamente.github.io/rfe/live/scenes/arms.webp)\\
Open "Arm settings" to choose a job. [Live demo](https://umanamente.github.io/rfe/guide/arms/) · [Behind the scenes](https://umanamente.github.io/rfe/decisions/arm-jobs/)

### Also new

- One.

- Two.

### Fixed

- **Arms** no longer lose a stack.

  > `Arm` forgot it. def5678

### Only for developers

- Tests are faster. fed8765
""")

    def test_steam_has_no_notes_for_developers(self):
        self.assertEqual(steam_text(markdown(self.FULL)), """[h1]Better arms[/h1]

Arms do more.

[b]Warning[/b]
Check the limits.

[h2]Highlights[/h2]

[b]Arm settings[/b]
Open "Arm settings" to choose a job. [url=https://umanamente.github.io/rfe/guide/arms/]Live demo[/url] · [url=https://umanamente.github.io/rfe/decisions/arm-jobs/]Behind the scenes[/url]

[h2]Also new[/h2]

[list]
[*]One.
[*]Two.
[/list]

[h2]Fixed[/h2]

[list]
[*][b]Arms[/b] no longer lose a stack.
[/list]
""")

    def test_steam_shows_only_the_small_pictures_of_a_release(self):
        notes = copy.deepcopy(self.FULL)
        notes["highlights"][0]["picture"], notes["fixed"][0]["picture"] = "live/scenes/arms.webp", "releases/1.1.0/arms.jpg"
        self.assertEqual(parse(markdown(notes))["fixed"][0]["picture"], "releases/1.1.0/arms.jpg")
        text = steam_text(markdown(notes))
        self.assertEqual(text.count("[img]"), 1)
        self.assertIn("lose a stack.\n  [img]https://umanamente.github.io/rfe/releases/1.1.0/arms.jpg[/img]\n[/list]", text)

    def test_a_chosen_picture_stays_when_the_notes_are_completed(self):
        earlier = copy.deepcopy(self.FULL)
        earlier["fixed"][0]["picture"] = "releases/1.1.0/arms.jpg"
        self.assertEqual(player_notes.with_pictures(copy.deepcopy(self.FULL), {}, earlier)["fixed"][0]["picture"], "releases/1.1.0/arms.jpg")

    def test_the_change_note_leads_to_the_translations(self):
        note = change_note("1.1.0", markdown(GOOD))
        self.assertTrue(note.startswith("RimFactory Evolved 1.1.0\n[url=https://umanamente.github.io/rfe/releases/#1.1.0]Deutsch · "), note)
        self.assertIn("\n\n[h1]Better arms[/h1]", note)

    def test_hints_are_not_published(self):
        self.assertNotIn("one cell", markdown(GOOD))
        self.assertEqual(hints(GOOD), '- "a stack": Items of one kind in one cell.\n')

    def test_the_guide_reaches_the_model(self):
        self.assertIn("## Warnings", player_notes.system())


if __name__ == "__main__":
    unittest.main()
