import datetime
import json
import tempfile
import unittest
from pathlib import Path
from types import SimpleNamespace

import retest

ACF = '''"AppWorkshop"
{
	"WorkshopItemsInstalled"
	{
		"11"
		{
			"size"		"5"
			"manifest"		"900"
		}
		"12"
		{
			"manifest"		"901"
		}
	}
	"WorkshopItemDetails"
	{
		"11"
		{
			"manifest"		"777"
		}
	}
}'''
PACKAGES = {"ludeon.rimworld": {"Version": "1.7.1 rev2"}, retest.EVOLVED: {"Version": "1.5.0"}, retest.HARMONY: {"Version": "3.0.5.0"},
            "author.base": {"Version": "unknown"}}
LAST = {"testedAt": "2027-01-01", "rimWorldVersion": "1.7.1 rev2", "rfeVersion": "1.4.0", "modVersion": None, "workshopManifestId": "800",
        "status": "compatible", "testMethod": "automated", "dlcs": [], "testedFeatures": ["Drones hauled 8 gold."]}


def mod(root, item, package, version=None, needs=""):
    folder = Path(root) / item / "About"
    folder.mkdir(parents=True)
    (folder / "About.xml").write_text(f"<ModMetaData><packageId>{package}</packageId>{f'<modVersion>{version}</modVersion>' if version else ''}"
                                      f"<modDependencies>{needs}</modDependencies></ModMetaData>", encoding="utf-8")
    return folder.parent


def need(package, link="", name=None):
    return f"<li><packageId>{package}</packageId><displayName>{name or package}</displayName>{f'<steamWorkshopUrl>{link}</steamWorkshopUrl>' if link else ''}</li>"


class Files(unittest.TestCase):
    def test_reads_the_builds_that_steamcmd_installed(self):
        self.assertEqual(retest.builds(ACF), {"11": "900", "12": "901"})

    def test_reads_the_mods_that_a_mod_requires(self):
        with tempfile.TemporaryDirectory() as root:
            needs = need("brrainz.harmony") + need("Ludeon.RimWorld.Royalty") + need("spdskatr.projectrimfactory") + \
                need("spdskatr.projectrimfactory.drones", "steam://url/CommunityFilePage/2037491557", "Drones") + \
                need("Author.Base", "https://steamcommunity.com/sharedfiles/filedetails/?id=12") + need("author.lost")
            info = retest.about(mod(root, "11", "Author.Bridge", "2.1", needs))
            self.assertEqual((info["package"], info["version"]), ("Author.Bridge", "2.1"))
            self.assertEqual(info["needs"], [{"package": "spdskatr.projectrimfactory.drones", "name": "Drones", "id": "2037491557"},
                                             {"package": "author.base", "name": "Author.Base", "id": "12"},
                                             {"package": "author.lost", "name": "author.lost", "id": None}])
            (Path(root) / "13/About").mkdir(parents=True)
            (Path(root) / "13/About/Manifest.xml").write_text("<Manifest><version>0.3</version></Manifest>")
            mod(root, "14", "a.b")
            (Path(root) / "14/About/Manifest.xml").write_text("<Manifest><version>0.3</version></Manifest>")
            self.assertEqual(retest.about(Path(root) / "14")["version"], "0.3")

    def test_downloads_the_required_mods_level_by_level(self):
        with tempfile.TemporaryDirectory() as root:
            store = {"11": mod(root, "11", "a.bridge", needs=need("a.base", "https://x/?id=12")),
                     "12": mod(root, "12", "a.base", needs=need("a.core", "https://x/?id=13")),
                     "13": mod(root, "13", "a.core"),
                     "14": mod(root, "14", "a.alone", needs=need("a.lost")),
                     "15": mod(root, "15", "a.broken", needs=need("a.gone", "https://x/?id=16"))}
            asked = []

            def download(ids, steamcmd, cache):
                asked.append(ids)
                return {item: (store[item], "9" + item) for item in ids if item in store}

            have, needs = retest.fetch(["11", "14", "15", "17"], "steamcmd", Path(root), download)
            self.assertEqual(asked, [["11", "14", "15", "17"], ["12", "16"], ["13"]])
            self.assertEqual(needs["11"], ["12", "13"])
            self.assertIn("a.lost", needs["14"])
            self.assertIn("without an account", needs["15"])
            self.assertIn("without an account", needs["17"])
            self.assertEqual(have["13"][1], "913")


    def test_an_old_link_gives_way_to_a_download_with_the_required_package(self):
        with tempfile.TemporaryDirectory() as root:
            store = {"21": mod(root, "21", "a.paste", needs=need("A.Core", "https://x/?id=22")),
                     "22": mod(root, "22", "a.old"),
                     "23": mod(root, "23", "a.core"),
                     "24": mod(root, "24", "a.other", needs=need("a.core", "https://x/?id=23")),
                     "25": mod(root, "25", "a.stray", needs=need("a.none", "https://x/?id=22"))}
            (store["22"] / "About/About.xml").write_text("<ModMetaData><name>Old</name></ModMetaData>", encoding="utf-8")
            have, needs = retest.fetch(["21", "24", "25"], "steamcmd", Path(root), lambda ids, steamcmd, cache: {item: (store[item], "9") for item in ids})
            self.assertEqual(needs["21"], ["23"])
            self.assertEqual(needs["24"], ["23"])
            self.assertIn("leads to another mod", needs["25"])


class Entries(unittest.TestCase):
    def entry(self, mod, status="PASS", build="801", needs=(), failures=()):
        return retest.entry(mod, {"Status": status, "Failures": list(failures)}, PACKAGES, build, {"version": "2.0"}, list(needs), "2027-02-03")

    def test_a_general_check_says_so(self):
        test = self.entry({"tests": []}, needs=[{"package": "Author.Base", "name": "Base", "id": "12", "build": "912"}])
        self.assertEqual((test["status"], test["coverage"], test["testedFeatures"]), ("compatible", "smoke", retest.GENERAL))
        self.assertEqual((test["testedAt"], test["rimWorldVersion"], test["rfeVersion"], test["modVersion"], test["workshopManifestId"]),
                         ("2027-02-03", "1.7.1 rev2", "1.5.0", "2.0", "801"))
        self.assertEqual(test["dependencies"], [{"name": "Harmony", "version": "3.0.5.0"},
                                                {"name": "Base", "version": None, "steamUrl": retest.PAGE + "12", "workshopManifestId": "912"}])

    def test_a_profile_keeps_the_features_that_it_checks(self):
        test = self.entry({"testProfile": "drones", "tests": [LAST]})
        self.assertEqual((test["coverage"], test["testedFeatures"]), ("feature", LAST["testedFeatures"]))
        self.assertIsNot(test["testedFeatures"], LAST["testedFeatures"])
        self.assertIn("by hand", self.entry({"testProfile": "drones", "tests": []}))
        self.assertIn("by hand", self.entry({"testProfile": "drones", "tests": [{**LAST, "coverage": "smoke"}]}))

    def test_a_mod_for_an_older_game_is_limited(self):
        test = self.entry({"tests": [LAST]}, "LIMITED")
        self.assertEqual((test["status"], test["limitations"]), ("limited", [retest.OLD_VERSION]))

    def test_a_failure_and_a_known_problem_are_left_to_a_person(self):
        self.assertEqual(self.entry({"tests": [LAST]}, "FAIL", failures=["reload: error"]), "FAIL: reload: error")
        self.assertEqual(self.entry({"tests": [LAST]}, "TIMEOUT"), "TIMEOUT: see the log")
        for status in ("patch_required", "incompatible"):
            self.assertIn("decide by hand", self.entry({"tests": [{**LAST, "status": status}]}))

    def test_the_same_result_is_not_written_twice(self):
        first = self.entry({"tests": []})
        self.assertIn("already", self.entry({"tests": [first]}))
        self.assertIsInstance(self.entry({"tests": [first]}, build="802"), dict)
        self.assertIn("from a scenario", self.entry({"tests": [{**LAST, "rfeVersion": "1.5.0"}]}, build="800"))
        self.assertIsInstance(self.entry({"tests": [LAST]}, build="800"), dict)  # Another version of Evolved.
        self.assertIsInstance(self.entry({"testProfile": "drones", "tests": [LAST, first]}), dict)

    def test_the_list_keeps_its_form(self):
        with tempfile.TemporaryDirectory() as root:
            path = Path(root) / retest.LIST
            path.parent.mkdir(parents=True)
            for ending in (b"\n", b"\r\n"):
                text = b'{' + ending + b'  "mods": [' + ending + b'    "\xe7\x89\xa9"' + ending + b'  ]' + ending + b'}' + ending
                path.write_bytes(text)
                retest.write(json.loads(text), Path(root))
                self.assertEqual(path.read_bytes(), text)


class PullRequest(unittest.TestCase):
    MOD = {"name": "Drones [new] | more", "steamUrl": "https://steam/1"}
    DONE = [(MOD, {"status": "limited", "workshopManifestId": "801", "coverage": "smoke"}, "compatible")]
    NOW = datetime.datetime(2027, 2, 3, 4, 5)

    def test_the_table_names_result_change_and_kind_of_check(self):
        text = retest.summary(self.DONE + [({"name": "New", "steamUrl": "u"}, {"status": "compatible", "workshopManifestId": "5", "coverage": "feature"}, None)],
                              [("Broken", "FAIL: error")])
        self.assertIn("| [Drones \\[new\\] \\| more](https://steam/1) | 801 | Partially compatible (was compatible) | Load and save |", text)
        self.assertIn("| [New](u) | 5 | Compatible (new in the list) | Scenario |", text)
        self.assertTrue(text.endswith("Not recorded:\n\n- Broken: FAIL: error."))
        self.assertEqual(retest.summary([], [("Broken", "x")]), "Not recorded:\n\n- Broken: x.")

    def publish(self, gh=True, signed=0, created=0):
        calls = []

        def run(command):
            calls.append(command)
            if command[:2] == ["git", "rev-parse"]:
                return SimpleNamespace(returncode=0, stdout="develop\n", stderr="")
            if command[:3] == ["gh", "auth", "status"]:
                return SimpleNamespace(returncode=signed, stdout="", stderr="")
            if command[:3] == ["gh", "pr", "create"]:
                return SimpleNamespace(returncode=created, stdout="https://github.com/o/r/pull/9\n", stderr="no access")
            return SimpleNamespace(returncode=0, stdout="", stderr="")

        return retest.publish(self.DONE, [], "Evolved 1.5.0 and RimWorld 1.7", self.NOW, run, lambda tool: "gh" if gh else None), calls

    def test_commits_only_the_two_files_and_opens_the_pull_request_to_develop(self):
        told, calls = self.publish()
        self.assertEqual(calls[1:6], [["git", "switch", "-c", "compat/retest-20270203-0405"], ["git", "add", retest.LIST, retest.TABLE],
                                      ["git", "commit", "-m", "docs: record the retest of Drones [new] | more"],
                                      ["git", "push", "-u", "origin", "compat/retest-20270203-0405"], ["git", "switch", "develop"]])
        create = calls[-1]
        self.assertEqual(create[:3] + create[5:9], ["gh", "pr", "create", "--base", "develop", "--head", "compat/retest-20270203-0405"])
        self.assertIn("Evolved 1.5.0 and RimWorld 1.7", create[-1])
        self.assertNotIn("merge", " ".join(map(str, calls[:-1])))
        self.assertIn("https://github.com/o/r/pull/9", told)

    def test_without_gh_the_branch_is_pushed_and_the_link_is_shown(self):
        for told, calls in (self.publish(gh=False), self.publish(signed=1), self.publish(created=1)):
            self.assertIn("compare/develop...compat/retest-20270203-0405", told)
            self.assertIn(["git", "push", "-u", "origin", "compat/retest-20270203-0405"], calls)

    def test_a_pull_request_needs_a_clean_checkout_at_the_tip_of_develop(self):
        def run(answers):
            return lambda command: SimpleNamespace(returncode=answers.get(command[1], (0, ""))[0], stdout=answers.get(" ".join(command[1:3]), answers.get(command[1], (0, "")))[1])
        self.assertIsNone(retest.ready(run({})))
        self.assertIn("not committed", retest.ready(run({"status": (0, " M file\n")})))
        self.assertIn("fetch", retest.ready(run({"fetch": (1, "")})))
        self.assertIn("tip of develop", retest.ready(run({"rev-parse HEAD": (0, "a"), "rev-parse origin/develop": (0, "b")})))


if __name__ == "__main__":
    unittest.main()
