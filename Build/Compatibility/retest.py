#!/usr/bin/env python3
"""Tests the mods of the tested list again in the game and offers a pull request with the results.

    retest.py                 tests every mod whose build on Steam differs from the build of its last test
    retest.py --all           tests every mod of the list, for example after a release of Evolved or of RimWorld
    retest.py ID...           tests the mods with these Workshop IDs
    retest.py --add ID        tests a mod that the list does not have yet and adds it with the result
                              [--category NAME] [--relationship NAME] [--description TEXT]

It runs on a computer with RimWorld 1.7, steamcmd, dotnet and git. Nothing is typed into the game:

1. steamcmd downloads the present builds without a Steam account: the mods, the mods that they require, Harmony
   and the released Evolved. --checkout tests the checkout instead of the release and records nothing.
2. The test runner starts private copies of the game. A mod with a "testProfile" in the list runs that profile of
   the compatibility matrix. Every other mod gets the general check: the test factory of Evolved next to the mod,
   a new colony, a save and a load of it, with no error in the log.
3. A mod that passes gets a new entry at the end of its tests in mods.json, and the table of the guide is
   written again. A mod that fails changes nothing: read its log, then record the result by hand.
4. The script shows the results and asks. Only after "y" it commits the two files on a new branch, pushes it and
   opens a pull request to develop. This needs a checkout at the tip of develop and a signed in "gh". A person
   merges the pull request.

Other options: --steamcmd FILE (or the variable STEAMCMD), --game DIR, --timeout SECONDS.
"""
import argparse
import datetime
import json
import os
import re
import shutil
import subprocess
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

import mod_watch
from mod_watch import LIST, REPOSITORY, RESULTS, ROOT

APP, EVOLVED_ITEM, HARMONY_ITEM = "294100", "3861838116", "2009463077"
EVOLVED, HARMONY = "umanamente.rimfactoryevolved", "brrainz.harmony"
# Evolved stands in for the first two. The game brings the rest itself.
PROVIDED = ("spdskatr.projectrimfactory", "zymex.prf.lite", EVOLVED, HARMONY)
TABLE = "Docs/Gamers/Compatibility.md"
CACHE = "artifacts/compat-retest"
PAGE = "https://steamcommunity.com/sharedfiles/filedetails/?id="
GENERAL = ["The game started a new colony with the mod, saved it and loaded the save with no error in the log.",
           "A test factory of Evolved kept working next to the mod after the load."]
OLD_VERSION = "The mod does not name RimWorld 1.7 among its supported versions."
CHECKS = {"feature": "Scenario", "smoke": "Load and save"}


class Stop(Exception):
    """Something that ends the script with a message and no trace."""


def run(command, **options):
    return subprocess.run(command, cwd=ROOT, capture_output=True, text=True, encoding="utf-8", errors="replace", **options)


def about(folder):
    """What About.xml tells: package ID, version and the mods that this one requires."""
    root = ET.parse(Path(folder) / "About/About.xml").getroot()
    version = root.findtext("modVersion")
    manifest = Path(folder) / "About/Manifest.xml"
    if not version and manifest.is_file():
        version = ET.parse(manifest).getroot().findtext("version")
    needs = []
    for item in root.findall("modDependencies/li") + root.findall("modDependenciesByVersion/v1.7/li"):
        package = (item.findtext("packageId") or "").strip().lower()
        if package and package not in PROVIDED and not package.startswith("ludeon.rimworld") and package not in [need["package"] for need in needs]:
            link = re.search(r"(?:[?&]id=|CommunityFilePage/)(\d+)", (item.findtext("steamWorkshopUrl") or "") + (item.findtext("downloadUrl") or ""))
            needs.append({"package": package, "name": (item.findtext("displayName") or package).strip(), "id": link[1] if link else None})
    return {"package": (root.findtext("packageId") or "").strip(), "version": (version or "").strip() or None, "needs": needs}


def builds(text):
    """Workshop ID to build, from the appworkshop file that steamcmd keeps."""
    return dict(re.findall(r'"(\d+)"\s*\{[^{}]*?"manifest"\s*"(\d+)"', text.split('"WorkshopItemsInstalled"')[-1].split('"WorkshopItemDetails"')[0]))


def download(ids, steamcmd, cache, run=run):
    """Downloads the present builds. Returns folder and build of each mod that arrived."""
    command = [steamcmd, "+force_install_dir", str(cache), "+login", "anonymous"]
    for mod in ids:
        command += ["+workshop_download_item", APP, mod]
    run(command + ["+quit"])  # The exit code of steamcmd says nothing. The files do.
    state = cache / f"steamapps/workshop/appworkshop_{APP}.acf"
    found = builds(state.read_text(encoding="utf-8", errors="replace")) if state.is_file() else {}
    folders = {mod: cache / f"steamapps/workshop/content/{APP}/{mod}" for mod in ids}
    return {mod: (folder, found[mod]) for mod, folder in folders.items() if mod in found and (folder / "About/About.xml").is_file()}


def fetch(ids, steamcmd, cache, download=download):
    """Downloads the mods and, level by level, the mods that they require. Returns the downloads, and for each
    asked mod either the list of the Workshop IDs it requires or the text of what is missing."""
    have, needs, asked, wanted = {}, {}, {}, list(ids)
    while wanted:
        have.update(download(wanted, steamcmd, cache))
        following = []
        for mod in wanted:
            if mod not in have:
                needs[mod] = "Steam did not give the mod to steamcmd without an account"
                continue
            asked[mod] = about(have[mod][0])["needs"]
            missing = [need["name"] for need in asked[mod] if not need["id"]]
            needs[mod] = f"It requires {', '.join(missing)}, and gives no Workshop link for it" if missing else [need["id"] for need in asked[mod]]
            following += [need for need in needs[mod] if need not in have and need not in following] if not missing else []
        wanted = following

    # An old link can lead to another mod. A downloaded mod with the required package ID takes its place.
    packages = {about(folder)["package"].lower(): mod for mod, (folder, _) in have.items()}
    for mod, found in asked.items():
        for place, need in enumerate(found if isinstance(needs[mod], list) else []):
            linked = needs[mod][place]
            if linked in have and about(have[linked][0])["package"].lower() != need["package"]:
                if need["package"] not in packages:
                    needs[mod] = f"It requires {need['name']}, and its Workshop link leads to another mod"
                    break
                needs[mod][place] = packages[need["package"]]

    def closure(mod, seen):
        if isinstance(needs[mod], str):
            return needs[mod]
        for need in needs[mod]:
            if need not in seen:
                seen.append(need)
                if isinstance(problem := closure(need, seen), str):
                    return problem
        return seen

    return have, {mod: closure(mod, []) for mod in ids}


def profile(mod, package):
    return mod.get("testProfile") or "mod-" + package.lower()


def game(arguments, show=print):
    """Starts the test runner, passes its lines on and returns its run folder."""
    process = subprocess.Popen(["dotnet", "run", "--project", "Tests/Runner", "-c", "Release", "--", *arguments], cwd=ROOT,
                               stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, encoding="utf-8", errors="replace")
    folder = None
    for line in process.stdout:
        show("  " + line.rstrip())
        if line.startswith("Run: "):
            folder = Path(line[5:].strip())
    process.wait()
    if not folder or not (folder / "result.json").is_file():
        raise Stop("The test runner gave no result. Its lines above tell why.")
    return folder


def entry(mod, outcome, packages, build, info, needs, today):
    """The new entry for the tests of a mod, or the text of why there is none."""
    last = mod["tests"][-1] if mod["tests"] else None
    if outcome["Status"] not in ("PASS", "LIMITED"):
        return f"{outcome['Status']}: {(outcome['Failures'] or ['see the log'])[0]}"
    if last and last["status"] not in ("compatible", "limited"):
        return f"It passed the check, but its last result is \"{RESULTS[last['status']]}\". Read the log and decide by hand"
    feature = bool(mod.get("testProfile"))
    scenario = next((test for test in reversed(mod["tests"]) if test.get("coverage", "feature") == "feature"), None)
    if feature and not scenario:
        return "It has a test profile and no earlier entry with the features that the profile checks. Write the first entry by hand"

    def version(package):
        found = packages.get(package.lower(), {}).get("Version")
        return None if found in (None, "unknown") else found

    test = {"testedAt": today, "rimWorldVersion": packages["ludeon.rimworld"]["Version"], "rfeVersion": version(EVOLVED),
            "modVersion": info["version"], "workshopManifestId": build,
            "status": "compatible" if outcome["Status"] == "PASS" else "limited", "testMethod": "automated",
            "coverage": "feature" if feature else "smoke", "dlcs": [], "loadOrder": "after_rfe",
            "dependencies": [{"name": "Harmony", "version": version(HARMONY)}] +
                            [{"name": need["name"], "version": version(need["package"]), "steamUrl": PAGE + need["id"], "workshopManifestId": need["build"]} for need in needs],
            "testedFeatures": list(scenario["testedFeatures"]) if feature else list(GENERAL)}
    if test["status"] == "limited":
        test["limitations"] = [OLD_VERSION]
    # The general check of a build adds nothing to a scenario of the same build.
    kind = last.get("coverage", "feature") if last else None
    if last and kind in ("feature", test["coverage"]) and all(last[key] == test[key] for key in ("rimWorldVersion", "rfeVersion", "workshopManifestId", "status")):
        return f"The list already has this result for the same build, Evolved and RimWorld{'' if kind == test['coverage'] else ', and from a scenario'}"
    return test


def write(data, root=ROOT):
    path = root / LIST
    ending = "\r\n" if b"\r\n" in path.read_bytes() else "\n"
    path.write_text(json.dumps(data, indent=2, ensure_ascii=False) + "\n", encoding="utf-8", newline=ending)


def summary(done, failed):
    """The table for the console and for the pull request."""
    lines = ["| Mod | Build on Steam | Result | Checked by |", "|---|---|---|---|"]
    for mod, test, before in done:
        result = RESULTS[test["status"]] + (f" (was {RESULTS[before].lower()})" if before and before != test["status"] else "" if before else " (new in the list)")
        name = mod["name"].replace("|", "\\|").replace("[", "\\[").replace("]", "\\]")
        lines.append(f"| [{name}]({mod['steamUrl']}) | {test['workshopManifestId']} | {result} | {CHECKS[test['coverage']]} |")
    text = "\n".join(lines) if done else ""
    if failed:
        text += ("\n\n" if done else "") + "Not recorded:\n\n" + "\n".join(f"- {name}: {reason}." for name, reason in failed)
    return text


def publish(done, failed, versions, now, run=run, tools=shutil.which):
    """Commits the list and the table on a new branch, pushes it and opens the pull request. Returns what to tell."""
    branch = f"compat/retest-{now:%Y%m%d-%H%M}"
    title = "docs: record the retest of " + (done[0][0]["name"] if len(done) == 1 else f"{len(done)} tested mods")
    text = f"The retest script checked these mods in the game with {versions}.\n\n{summary(done, failed)}\n"

    def git(*command):
        answer = run(["git", *command])
        if answer.returncode:
            raise Stop(f"git {command[0]} failed: {answer.stderr.strip() or answer.stdout.strip()}\nThe results are on the branch {branch} or in the working tree.")
        return answer.stdout.strip()

    start = git("rev-parse", "--abbrev-ref", "HEAD")
    git("switch", "-c", branch)
    git("add", LIST, TABLE)
    git("commit", "-m", title)
    git("push", "-u", "origin", branch)
    link = f"https://github.com/{REPOSITORY}/compare/develop...{branch}?expand=1"
    if start != "HEAD":
        git("switch", start)
    if not tools("gh") or run(["gh", "auth", "status"]).returncode:
        return f"The branch {branch} is on GitHub. \"gh\" is not signed in here, so open the pull request yourself: {link}"
    answer = run(["gh", "pr", "create", "--repo", REPOSITORY, "--base", "develop", "--head", branch, "--title", title, "--body", text])
    if answer.returncode:
        return f"The branch {branch} is on GitHub, but the pull request was not opened: {answer.stderr.strip()}\nOpen it yourself: {link}"
    return f"Pull request: {answer.stdout.strip().splitlines()[-1]}\nMerge it after a look at the results."


def ready(run=run):
    """Why no pull request can be offered from this checkout, or None."""
    if run(["git", "status", "--porcelain", "--untracked-files=no"]).stdout.strip():
        return "the checkout has changes that are not committed"
    if run(["git", "fetch", "--quiet", "origin", "develop"]).returncode:
        return "git could not fetch develop"
    if run(["git", "rev-parse", "HEAD"]).stdout != run(["git", "rev-parse", "origin/develop"]).stdout:
        return "the checkout is not at the tip of develop"
    return None


def main(arguments=None, ask=input, show=print):
    parser = argparse.ArgumentParser(usage=__doc__)
    parser.add_argument("ids", nargs="*")
    parser.add_argument("--all", action="store_true")
    parser.add_argument("--add", action="append", default=[])
    parser.add_argument("--category")
    parser.add_argument("--relationship")
    parser.add_argument("--description")
    parser.add_argument("--checkout", action="store_true")
    parser.add_argument("--steamcmd", default=os.environ.get("STEAMCMD") or shutil.which("steamcmd"))
    parser.add_argument("--game")
    parser.add_argument("--timeout", default="600")
    options = parser.parse_args(arguments)
    if not all(mod.isdigit() for mod in options.ids + options.add) or (options.all and options.ids):
        raise Stop(__doc__)
    if not options.steamcmd or not shutil.which(options.steamcmd):
        raise Stop("steamcmd was not found. Name it with --steamcmd or the variable STEAMCMD. It needs no Steam account:\nhttps://developer.valvesoftware.com/wiki/SteamCMD")
    blocked = "--checkout records nothing" if options.checkout else ready()
    if blocked:
        show(f"No pull request will be offered: {blocked}.")

    data = json.loads((ROOT / LIST).read_text(encoding="utf-8"))
    known = {mod["workshopId"]: mod for mod in data["mods"]}
    if unknown := [mod for mod in options.ids if mod not in known]:
        raise Stop(f"Not in the list: {', '.join(unknown)}. Use --add for a new mod.")
    if listed := [mod for mod in options.add if mod in known]:
        raise Stop(f"Already in the list: {', '.join(listed)}.")
    if options.ids or options.all:
        chosen = options.ids or [mod for mod in known if known[mod]["tests"]]
    elif options.add:
        chosen = []
    else:
        mods = mod_watch.tested()
        rows = mod_watch.changed(mods, mod_watch.steam([mod["id"] for mod in mods])) if mods else []
        chosen = [row["id"] for row in rows if row["build"]]
        for row in rows:
            show(f"{row['name']}: " + (f"new build of {row['updated']}" if row["build"] else "hidden or removed on Steam, it cannot be tested"))
        if not chosen and not rows:
            show(f"All {len(mods)} tested mods have the build of their last test. Nothing to do.")
    if options.add:
        pages = mod_watch.steam(options.add)
        for mod in options.add:
            if pages[mod].get("result") != 1 or str(pages[mod].get("consumer_app_id")) != APP:
                raise Stop(f"{mod} is not a public RimWorld mod on Steam.")
            extra = {key: getattr(options, key) for key in ("category", "relationship", "description") if getattr(options, key)}
            known[mod] = {"name": pages[mod]["title"].strip(), "packageId": None, "workshopId": mod, "steamUrl": PAGE + mod, **extra, "tests": []}
        chosen += options.add
    if not chosen:
        return

    cache = ROOT / CACHE / "steam"
    cache.mkdir(parents=True, exist_ok=True)
    show(f"Downloading {len(chosen)} mod{'s' if len(chosen) > 1 else ''} and what they require with steamcmd...")
    base = [HARMONY_ITEM] + ([] if options.checkout else [EVOLVED_ITEM])
    have, needs = fetch(chosen + base, options.steamcmd, cache)
    if lost := [mod for mod in base if isinstance(needs[mod], str)]:
        raise Stop(f"steamcmd did not download {', '.join(lost)} (Harmony {HARMONY_ITEM}, Evolved {EVOLVED_ITEM}).")

    failed, runs = [], {}
    for mod in chosen:
        if isinstance(needs[mod], str):
            failed.append((known[mod]["name"], needs[mod]))
            continue
        info = about(have[mod][0])
        if known[mod]["packageId"] is None:
            known[mod]["packageId"] = info["package"]
        if info["package"].lower() != known[mod]["packageId"].lower():
            failed.append((known[mod]["name"], f"Its package ID is now {info['package']}"))
            continue
        runs[mod] = info
    if runs:
        command = ["--compatibility", "--harmony", str(have[HARMONY_ITEM][0]), "--timeout", options.timeout]
        command += [] if options.checkout else ["--package", str(have[EVOLVED_ITEM][0])]
        command += ["--game", options.game] if options.game else []
        for folder in dict.fromkeys(have[item][0] for mod in runs for item in [*needs[mod], mod]):
            command += ["--mod-dir", str(folder)]
        for name in dict.fromkeys(profile(known[mod], info["package"]) for mod, info in runs.items()):
            command += ["--profile", name]
        show("Starting the game tests. Each mod takes about a minute.")
        folder = game(command, show)
        result = json.loads((folder / "result.json").read_text(encoding="utf-8-sig"))
        if "Profiles" not in result:
            raise Stop(f"The test runner stopped before the game started. See {folder / 'summary.md'}")
        outcomes = {row["Name"]: row for row in result["Profiles"]}
        packages = {key.lower(): value for key, value in json.loads((folder / "manifest.json").read_text(encoding="utf-8-sig"))["Packages"].items()}

    done, now = [], datetime.datetime.now(datetime.timezone.utc)
    for mod, info in runs.items():
        named = {need["package"]: need for item in [*needs[mod], mod] for need in about(have[item][0])["needs"]}
        required = [{**named[about(have[item][0])["package"].lower()], "id": item, "build": have[item][1]} for item in needs[mod]]
        test = entry(known[mod], outcomes[profile(known[mod], info["package"])], packages, have[mod][1], info, required, now.date().isoformat())
        if isinstance(test, str):
            failed.append((known[mod]["name"], test))
            continue
        before = known[mod]["tests"][-1]["status"] if known[mod]["tests"] else None
        known[mod]["tests"].append(test)
        if known[mod] not in data["mods"]:
            data["mods"].append(known[mod])
        done.append((known[mod], test, before))

    show("\n" + summary(done, failed))
    if runs:
        show(f"\nLogs and evidence of every trial: {folder / 'summary.md'}")
    if not done or options.checkout:
        return 0
    write(data)
    table = run(["dotnet", "run", "--project", "Tests/Runner", "-c", "Release", "--", "--docs", "--write"])
    if table.returncode:
        raise Stop(f"The list is written, but the table of the guide was not:\n{table.stdout}{table.stderr}")
    show(f"\nWritten: {LIST} and the table in {TABLE}.")
    if blocked:
        show(f"No pull request is offered, because {blocked}. The two files stay changed in the working tree.")
        return 0
    try:
        answer = ask("Open a pull request to develop with these results? [y/N] ")
    except EOFError:
        answer = ""
    if answer.strip().lower() not in ("y", "yes"):
        show("No pull request. The two files stay changed in the working tree: commit them yourself, or drop them with \"git restore Docs\".")
        return 0
    versions = f"Evolved {done[0][1]['rfeVersion']} and RimWorld {done[0][1]['rimWorldVersion']}"
    show(publish(done, failed, versions, now))
    return 0


if __name__ == "__main__":
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    try:
        sys.exit(main())
    except (Stop, RuntimeError) as error:
        sys.exit(str(error))
