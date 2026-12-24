import shutil
import tempfile
import unittest
from pathlib import Path

import release


class Versions(unittest.TestCase):
    def next(self, version, *messages, forced="auto"):
        return release.plan(version, messages, forced)[0]

    def test_a_feature_raises_the_middle_number(self):
        self.assertEqual(self.next("1.4.2", "feat(belts): add a bridge"), "1.5.0")

    def test_a_fix_raises_the_last_number(self):
        for title in ("fix(storage): keep a stack", "perf: draw less", "revert: add a bridge"):
            self.assertEqual(self.next("1.4.2", title), "1.4.3")

    def test_the_largest_change_decides_once(self):
        self.assertEqual(self.next("1.4.2", "fix: a", "feat: b", "feat: c", "fix: d"), "1.5.0")

    def test_a_breaking_change_raises_the_first_number(self):
        self.assertEqual(self.next("1.4.2", "feat!: drop old saves"), "2.0.0")
        self.assertEqual(self.next("1.4.2", "fix: rename\n\nBREAKING CHANGE: saves"), "2.0.0")

    def test_the_first_full_version_is_chosen_by_hand(self):
        self.assertEqual(self.next("0.4.2", "feat!: drop old saves"), "0.5.0")
        self.assertEqual(self.next("0.4.2", forced="major"), "1.0.0")

    def test_other_commits_make_no_release(self):
        self.assertIsNone(self.next("1.4.2", "docs: a", "chore: b", "test: c", "ci: d", "Merge branch x", "feat(promo): film", ""))

    def test_notes_list_only_changes_of_the_mod(self):
        notes = release.plan("1.0.0", ["fix(ui): close the window", "docs: x", "feat: add a crane"])[1]
        self.assertEqual(notes, "### New\n\n- Add a crane\n\n### Fixed and improved\n\n- Close the window")


class Files(unittest.TestCase):
    def test_stamp_changes_both_files_and_nothing_else(self):
        with tempfile.TemporaryDirectory() as folder:
            folder = Path(folder)
            for name in ("About.xml", "Manifest.xml"):
                shutil.copy(release.ABOUT / name, folder)
            release.stamp("7.8.9", folder)
            for name, tag in (("About.xml", b"modVersion"), ("Manifest.xml", b"version")):
                line = b"<%s>%%s</%s>" % (tag, tag)
                self.assertEqual((folder / name).read_bytes(), (release.ABOUT / name).read_bytes().replace(line % b"0.0.0", line % b"7.8.9"))
                self.assertIn(line % b"7.8.9", (folder / name).read_bytes())

    def test_steam_receives_only_files_and_notes(self):
        item = release.steam("/tmp/mod", 'Fix "quotes" \\ and 5" lines\n- b')
        self.assertIn('"changenote" "Fix “quotes” / and 5\' lines\n- b"', item)
        for key in ("visibility", "title", "description", "previewfile"):
            self.assertNotIn(f'"{key}"', item)


if __name__ == "__main__":
    unittest.main()
