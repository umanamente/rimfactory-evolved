import datetime
import io
import json
import tempfile
import unittest
import urllib.error
import urllib.parse
from pathlib import Path

import mod_watch

NOW = datetime.datetime(2027, 1, 2, 6, 23, tzinfo=datetime.timezone.utc)
DRONES = {"id": "11", "name": "Drones", "url": "https://steamcommunity.com/sharedfiles/filedetails/?id=11", "testedAt": "2027-01-01", "rfeVersion": "1.4.0", "workshopManifestId": "500", "status": "compatible"}
PATCH = {**DRONES, "id": "22", "name": "A | B [patch]", "url": "https://steamcommunity.com/sharedfiles/filedetails/?id=22", "workshopManifestId": "600", "status": "patch_required"}


def item(mod, build, result=1, updated=1798800000):
    return {"publishedfileid": mod, "result": result, "hcontent_file": build, "time_updated": updated}


class Answer(io.BytesIO):
    def __enter__(self):
        return self

    def __exit__(self, *_):
        pass


class List(unittest.TestCase):
    def test_reads_the_last_test_of_each_tested_mod(self):
        with tempfile.TemporaryDirectory() as place:
            path = Path(place) / mod_watch.LIST
            path.parent.mkdir(parents=True)
            test = {"testedAt": "2026-12-27", "rfeVersion": "1.3.0", "workshopManifestId": "400", "status": "limited"}
            path.write_text(json.dumps({"mods": [
                {"name": "Drones", "workshopId": "11", "steamUrl": DRONES["url"], "tests": [test, {**test, "testedAt": "2027-01-01", "rfeVersion": "1.4.0", "workshopManifestId": "500", "status": "compatible"}]},
                {"name": "Untested", "workshopId": "33", "steamUrl": "x", "tests": []}]}), encoding="utf-8")
            self.assertEqual(mod_watch.tested(Path(place)), [DRONES])

    def test_the_list_of_the_repository_can_be_read(self):
        mods = mod_watch.tested()
        self.assertTrue(mods)
        self.assertEqual(len({mod["id"] for mod in mods}), len(mods))


class Steam(unittest.TestCase):
    def test_asks_about_every_mod_in_one_request(self):
        asked = []

        def open(request, timeout):
            asked.append(urllib.parse.parse_qs(request.data.decode()))
            return Answer(json.dumps({"response": {"publishedfiledetails": [item("11", "500"), item("22", "601")]}}).encode())

        found = mod_watch.steam(["11", "22"], open=open)
        self.assertEqual(asked, [{"itemcount": ["2"], "publishedfileids[0]": ["11"], "publishedfileids[1]": ["22"]}])
        self.assertEqual(found["22"]["hcontent_file"], "601")

    def test_asks_again_after_a_refusal_and_gives_up_with_the_reason(self):
        calls = []

        def open(request, timeout):
            calls.append(1)
            if len(calls) == 1:
                raise urllib.error.URLError("busy")
            return Answer(json.dumps({"response": {"publishedfiledetails": [item("11", "500")]}}).encode())

        self.assertIn("11", mod_watch.steam(["11"], pause=0, open=open))
        with self.assertRaisesRegex(RuntimeError, "lacks some of the mods"):
            mod_watch.steam(["11", "22"], attempts=2, pause=0, open=open)


class Changes(unittest.TestCase):
    def test_only_another_build_counts(self):
        found = {"11": item("11", "500", updated=1900000000), "22": item("22", "601")}
        rows = mod_watch.changed([DRONES, PATCH], found)
        self.assertEqual([(row["id"], row["build"], row["updated"]) for row in rows], [("22", "601", "2027-01-01")])

    def test_a_hidden_or_removed_mod_is_reported(self):
        rows = mod_watch.changed([DRONES], {"11": {"publishedfileid": "11", "result": 9}})
        self.assertEqual([(row["build"], row["updated"]) for row in rows], [(None, None)])
        self.assertIn("**Hidden or removed**", mod_watch.body(rows, NOW))


class Issue(unittest.TestCase):
    def setUp(self):
        self.issues, self.calls = [], []

    def api(self, path, method="GET", **fields):
        if method == "GET":
            return self.issues
        if path == "labels":
            raise RuntimeError("already_exists")
        self.calls.append((method, path, fields))
        if method == "POST" and path == "issues":
            self.issues = [{"number": 5, "html_url": "page/5", **fields}]
            return self.issues[0]
        if method == "PATCH":
            self.issues[0].update(fields)
        return {}

    def rows(self, *builds):
        return mod_watch.changed([DRONES, PATCH], {"11": item("11", builds[0]), "22": item("22", builds[1])})

    def test_nothing_happens_while_every_build_is_the_tested_one(self):
        self.assertIn("Every tested mod", mod_watch.update(self.rows("500", "600"), NOW, self.api))
        self.assertEqual(self.calls, [])

    def test_the_first_change_opens_one_issue_with_a_table(self):
        mod_watch.update(self.rows("500", "601"), NOW, self.api)
        (method, path, fields), = self.calls
        self.assertEqual((method, path, fields["labels"]), ("POST", "issues", [mod_watch.LABEL]))
        self.assertIn("| [A \\| B \\[patch\\]](https://steamcommunity.com/sharedfiles/filedetails/?id=22) | New build of 2027-01-01 | 2027-01-01 | Evolved 1.4.0 | Patch required |", fields["body"])
        self.assertNotIn("Drones", fields["body"])
        self.assertIn("Last check: 2027-01-02 06:23 UTC", fields["body"])

    def test_the_next_day_renews_the_text_without_a_comment(self):
        mod_watch.update(self.rows("500", "601"), NOW, self.api)
        self.issues[0]["body"] = self.issues[0]["body"].replace("\n", "\r\n") + "\r\n\r\nA note of the owner."
        self.calls = []
        mod_watch.update(self.rows("500", "601"), NOW + datetime.timedelta(days=1), self.api)
        (method, _, fields), = self.calls
        self.assertEqual(method, "PATCH")
        self.assertIn("Last check: 2027-01-03", fields["body"])
        self.assertTrue(fields["body"].endswith("A note of the owner."))
        self.assertEqual(fields["body"].count(mod_watch.MARK), 1)

    def test_another_mod_or_a_newer_build_is_announced_once(self):
        mod_watch.update(self.rows("500", "601"), NOW, self.api)
        self.calls = []
        mod_watch.update(self.rows("501", "602"), NOW, self.api)
        comments = [fields["body"] for method, path, fields in self.calls if path.endswith("/comments")]
        self.assertEqual(len(comments), 1)
        self.assertIn("Drones", comments[0])
        self.assertIn("A | B [patch]", comments[0])
        self.calls = []
        mod_watch.update(self.rows("501", "602"), NOW, self.api)
        self.assertEqual([path for _, path, _ in self.calls], ["issues/5"])

    def test_the_issue_closes_when_every_mod_was_tested_again(self):
        mod_watch.update(self.rows("500", "601"), NOW, self.api)
        self.calls = []
        self.assertEqual(mod_watch.update(self.rows("500", "600"), NOW, self.api), "Closed page/5")
        self.assertEqual([(method, fields.get("state")) for method, _, fields in self.calls], [("POST", None), ("PATCH", "closed")])

    def test_issues_of_people_with_the_same_label_are_left_alone(self):
        self.issues = [{"number": 3, "html_url": "page/3", "body": "Please test my mod"}, {"number": 4, "html_url": "page/4", "body": None, "pull_request": {}}]
        self.assertIn("Every tested mod", mod_watch.update([], NOW, self.api))
        self.assertEqual(self.calls, [])


class Days(unittest.TestCase):
    def test_a_scheduled_run_works_every_given_number_of_days(self):
        week = [datetime.date(2027, 1, 1) + datetime.timedelta(days=n) for n in range(14)]
        self.assertEqual(sum(mod_watch.due(day, 1) for day in week), 14)
        self.assertEqual(sum(mod_watch.due(day, 7) for day in week), 2)
        self.assertTrue(mod_watch.due(week[0], 0))


if __name__ == "__main__":
    unittest.main()
