import contextlib
import io
import json
import os
import unittest
from unittest import mock

import note_status

GITHUB = {"STATUS_COMMIT": "abc", "GITHUB_REPOSITORY": "o/r", "GITHUB_SERVER_URL": "https://github.com", "GITHUB_API_URL": "https://api", "GITHUB_RUN_ID": "7"}


class Status(unittest.TestCase):
    def setUp(self):
        note_status.now.clear()
        self.sent = []
        for patch in (mock.patch.dict(os.environ, GITHUB), mock.patch.object(note_status, "TOKEN", "token"),
                      mock.patch("urllib.request.urlopen", self.open), contextlib.redirect_stderr(io.StringIO())):
            self.enterContext(patch)

    def open(self, request, timeout):
        self.sent.append((request.full_url, json.loads(request.data)))
        return mock.Mock()

    def test_the_line_names_every_model_that_works(self):
        note_status.tell("Gemini", "writes the text")
        note_status.tell("GLM", "is busy")
        self.assertEqual(self.sent[1], ("https://api/repos/o/r/statuses/abc", {
            "state": "pending", "context": "Release notes", "description": "Gemini writes the text · GLM is busy", "target_url": "https://github.com/o/r/actions/runs/7"}))
        note_status.finish("Gemini")
        note_status.tell("GLM", "x" * 200)
        self.assertEqual(len(self.sent[2][1]["description"]), 140)
        self.assertTrue(self.sent[2][1]["description"].startswith("GLM x"))

    def test_github_accepts_every_end(self):
        for state, text in note_status.ENDS.values():
            self.assertIn(state, ("success", "failure"))
            self.assertLessEqual(len(text), note_status.LIMIT)

    def test_a_failed_request_does_not_stop_the_work(self):
        with mock.patch("urllib.request.urlopen", side_effect=OSError("403")):
            note_status.tell("Gemini", "writes the text")

    def test_nothing_is_sent_outside_github(self):
        with mock.patch.object(note_status, "TOKEN", ""):
            note_status.tell("Gemini", "writes the text")
        self.assertEqual(self.sent, [])


if __name__ == "__main__":
    unittest.main()
