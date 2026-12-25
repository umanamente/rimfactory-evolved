import copy
import tempfile
import unittest
from pathlib import Path

from note_files import Folder, fingerprint, hints, markdown, parse


def entry(text, name="", developers="", pages=(), picture="", sources=()):
    return {"name": name, "text": text, "developers": developers, "pages": list(pages), "picture": picture, "sources": list(sources)}


NOTES = {
    "title": "Better arms", "summary": "Arms do more.", "warning": [entry("Check 2 limits.")],
    "highlights": [entry('Open "Arm settings".', "New jobs", "`Arm` is new.", ["guide/arms", "decisions/arm-jobs"], "live/scenes/arms.webp", ["abc1234", "def5678"]), entry("Belts turn.", "Belts", pages=["devices/logistics/conveyors"])],
    "also_new": [entry("Arms wait.", "Arms", "Saved as `rfeArm`."), entry("Belts wait.")],
    "fixed": [entry("Arms no longer drop items.", "Arms", pages=["help/troubleshooting"])], "good_to_know": [],
    "internal": [{"text": "Faster `Arm`.", "sources": ["fed8765"]}, {"text": "Smaller.", "sources": []}],
    "for_translators": [{"phrase": 'the "Arm settings" window', "meaning": "A window: it has buttons."}], "left_out": [], "corrections": [],
}


class Text(unittest.TestCase):
    def test_a_saved_text_can_be_read_again(self):
        self.assertEqual(parse(markdown(NOTES)), NOTES | {"for_translators": []})

    def test_people_may_break_lines_as_they_like(self):
        text = markdown(NOTES)
        for old, new in (("**\\\n", "**\n"), ("**\\\n", "**\n\n"), ("\n\n- ", "\n- "), ("\n\n  > ", "\n  > "), ("\n", "\r\n"), ("Arms do", "Arms\ndo"), ("Saved as", "Saved\n  > as"), ("## Better", "\ufeff## Better"), ("Check 2", "Check\n> 2")):
            self.assertIn(old, text)
            self.assertEqual(parse(text.replace(old, new)), NOTES | {"for_translators": []}, old)

    def test_own_formatting_stays(self):
        text = markdown(NOTES).replace("Arms do more.", "Arms do **more**, see [this film](https://youtu.be/x).").replace("Belts wait.", "Now belts wait, **always**.")
        self.assertEqual(markdown(parse(text)), text)

    def test_a_text_without_a_place_is_refused(self):
        for text, reason in (("Only words", "belongs to no entry"), ("## Title", "title and a summary"), ("## T\n\nS\n\n### Magic", "line 5: unknown heading"),
                             ("## T\n\nS\n\n### Fixed\n\nWords", "line 7"), ("## T\n\nS\n\n> Note", "below an entry")):
            with self.assertRaisesRegex(ValueError, reason):
                parse(text)


class Files(unittest.TestCase):
    def setUp(self):
        place = tempfile.TemporaryDirectory()
        self.addCleanup(place.cleanup)
        self.root = Path(place.name)
        self.folder = Folder("1.1.0", self.root)

    def test_the_folder_holds_everything_that_is_needed(self):
        self.assertIsNone(self.folder.notes())
        self.folder.save(NOTES)
        self.assertEqual(self.folder.notes(), NOTES)
        self.assertEqual(self.folder.read("for-translators.md"), hints(NOTES))

    def test_the_list_of_commits_is_readable(self):
        self.folder.save_commits("v1.0.0", "abc1234567", [("1111111", "feat(arms): add settings (#3)\n\nBody"), ("2222222", "fix: keep a stack"), ("3333333", "docs: words")])
        self.assertEqual(self.folder.read("commits.md"), "The text knows the commits from v1.0.0 to abc1234567.\n\n### New\n\n- Add settings (#3) 1111111\n\n"
                         "### Fixed and improved\n\n- Keep a stack 2222222\n\n### Not noticeable for players\n\n- docs: words 3333333\n")
        self.assertEqual(self.folder.known(), "abc1234567")

    def test_a_translation_is_outdated_when_players_read_something_else(self):
        self.assertTrue(self.folder.outdated("german", NOTES))
        self.folder.write("translations/german.md", f"<!-- English text {fingerprint(NOTES)}. Warning: Achtung -->\nText")
        self.assertFalse(self.folder.outdated("german", NOTES))
        other = copy.deepcopy(NOTES)
        other["also_new"][0]["developers"] = "Saved elsewhere."
        self.assertFalse(self.folder.outdated("german", other))
        other["also_new"][0]["text"] = "Arms wait longer."
        self.assertTrue(self.folder.outdated("german", other))

    def test_a_draft_follows_the_number_of_the_version(self):
        self.folder.save(NOTES)
        self.folder.write("translations/german.md", "*[English](https://umanamente.github.io/rfe/releases/1.1.0/)*\n\nRimFactory Evolved 1.1.0\n\nText")
        Folder("1.0.0", self.root).save(NOTES)
        following = Folder("2.0.0", self.root)
        self.assertEqual(following.rename_draft(["0.9.0", "1.0.0"]), "1.1.0")
        self.assertEqual(following.read("translations/german.md"), "*[English](https://umanamente.github.io/rfe/releases/2.0.0/)*\n\nRimFactory Evolved 2.0.0\n\nText")
        self.assertEqual(sorted(path.name for path in self.root.iterdir()), ["1.0.0", "2.0.0"])
        self.assertIsNone(following.rename_draft(["1.0.0"]))


if __name__ == "__main__":
    unittest.main()
