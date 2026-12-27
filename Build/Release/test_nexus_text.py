import unittest

from nexus_text import nexus_text

NOTES = """## Better arms

Arms do more.

> [!WARNING]
> Save first.

*The notes with a line on the left are for developers.*

### Highlights

**Arm settings**\\
![Arm settings](https://umanamente.github.io/rfe/live/scenes/arms.webp)\\
Open "Arm settings" to choose a job. [Live demo](https://umanamente.github.io/rfe/guide/arms/)

> `ArmRule` holds the job. abc1234

### Also new

- **Belts** wait for a full stack.

### Fixed

- **Arms** no longer lose a stack.

  > `Arm` forgot it. def5678

### Only for developers

- Tests are faster. fed8765
"""


class NexusText(unittest.TestCase):
    def test_every_change_is_one_plain_line(self):
        self.assertEqual(nexus_text("1.1.0", NOTES), """Better arms.
Arms do more.
Warning: Save first.
New: Arm settings. Open "Arm settings" to choose a job.
New: Belts wait for a full stack.
Fixed: Arms no longer lose a stack.
Pictures and translations: https://umanamente.github.io/rfe/releases/1.1.0/""")

    def test_commit_titles_replace_missing_notes(self):
        self.assertEqual(nexus_text("1.1.1", "### New\n\n- Add a `crane`\n\n### Fixed and improved\n\n- Close the window\n"), """New: Add a crane
Fixed and improved: Close the window
Pictures and translations: https://umanamente.github.io/rfe/releases/1.1.1/""")

    def test_a_release_without_changes_keeps_its_sentence(self):
        self.assertTrue(nexus_text("1.1.1", "Maintenance update.").startswith("Maintenance update.\n"))


if __name__ == "__main__":
    unittest.main()
