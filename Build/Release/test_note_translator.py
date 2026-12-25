import copy
import re
import unittest

from note_files import LANGUAGES, texts
from note_translator import DEVICES, GAME, Names, numbers, page, problems, renewed, translate
from steam_text import steam_text

FILES = {
    "Modules/Arms/Localization/English/Arms/Keyed.xml":
        "<LanguageData>\n<!-- Translators: Button on an arm. -->\n<A_Arm_Title>Arm settings</A_Arm_Title>\n<A_Arm_Off>Off</A_Arm_Off>\n<B_Other>Other</B_Other></LanguageData>",
    "Modules/Arms/Localization/Russian/Arms/Keyed.xml":
        "\ufeff<LanguageData><A_Arm_Title>Настройки руки</A_Arm_Title><A_Arm_Off>Выкл.</A_Arm_Off><B_Other>Другое</B_Other></LanguageData>",
}


def git(*args):
    if args[0] == "ls-tree":
        return "\n".join(FILES)
    if args[0] == "show":
        return FILES[args[1].split(":", 1)[1]]
    if "defName" in args[3]:
        return "<defName>Arm1</defName>\n<label>transfer arm Mk.I</label>\n<defName>Rock</defName>\n<label>rock saw</label>"
    return "<Arm1.label>рука Mk.I</Arm1.label>\n<Rock.label>пила</Rock.label>"


def entry(text, name="", pages=(), picture=""):
    return {"name": name, "text": text, "developers": "`Arm` is new.", "pages": list(pages), "picture": picture, "sources": ["abc1234"]}


NOTES = {
    "title": "Better arms", "summary": "Arms do more.", "warning": [entry("Check 2 limits.")],
    "highlights": [entry('Open "Arm settings".', "New jobs", ["guide/arms", "decisions/arm-jobs"], "live/scenes/arms.webp")], "also_new": [],
    "fixed": [entry("Arms no longer drop items.", "Arms")], "good_to_know": [], "internal": [{"text": "Faster.", "sources": []}],
    "for_translators": [{"phrase": "Arms", "meaning": "Machines."}], "left_out": [], "corrections": [],
}
RUSSIAN = {
    "title": "Руки стали лучше", "summary": "Руки умеют больше.", "warning.0": "Проверьте 2 лимита.", "highlights.0.name": "Новая работа",
    "highlights.0": "Откройте «Настройки руки».", "fixed.0": "**Руки** больше не роняют предметы.",
    "word.warning": "Внимание", "word.highlights": "Главное", "word.fixed": "Исправлено",
}


def language(code):
    return LANGUAGES[code] | {"code": code}


class FakeBackend:
    def __init__(self, *answers):
        self.answers, self.heard = list(answers), []

    def chat(self, model, system, schema, tools, files, task):
        self.system, self.files = system, files
        return self

    def next(self):
        return [], {"texts": [{"id": key, "text": text} for key, text in self.answers.pop(0).items()], "corrections": ["Shorter"]}

    def say(self, text):
        self.heard.append(text)


class Translation(unittest.TestCase):
    names = Names(git, "v1", language("russian"))

    def test_every_text_of_the_players_is_translated(self):
        self.assertEqual(set(texts(NOTES)), set(RUSSIAN))

    def test_the_result_has_no_notes_for_developers(self):
        backend = FakeBackend(RUSSIAN, RUSSIAN)
        notes, words, corrections = translate(backend, "small", NOTES, self.names)
        self.assertEqual(corrections, ["Shorter"])
        text = page(notes, words, self.names.language, "1.1.0", NOTES)
        self.assertNotIn("> `Arm`", text)
        self.assertEqual(steam_text(text), """[i]Переведено с английского. Если что-то непонятно, посмотрите [url=https://umanamente.github.io/rfe/releases/1.1.0/]английскую версию[/url].[/i]

RimFactory Evolved 1.1.0

[h1]Руки стали лучше[/h1]

Руки умеют больше.

[b]Внимание[/b]
Проверьте 2 лимита.

[h2]Главное[/h2]

[b]Новая работа[/b]
Откройте «Настройки руки». [url=https://umanamente.github.io/rfe/guide/arms/]Живая демонстрация[/url] · [url=https://umanamente.github.io/rfe/decisions/arm-jobs/]Как это сделано[/url]

[h2]Исправлено[/h2]

[list]
[*][b]Руки[/b] больше не роняют предметы.
[/list]
""")

    def test_new_links_need_no_new_translation(self):
        notes, words, _ = translate(FakeBackend(RUSSIAN, RUSSIAN), "small", NOTES, self.names)
        old = page(notes, words, self.names.language, "1.1.0", NOTES).replace("умеют", "теперь умеют")
        self.assertEqual(renewed(old, self.names.language, "1.1.0", NOTES), old)
        english = copy.deepcopy(NOTES)
        english["highlights"][0] |= {"pages": [], "picture": ""}
        english["fixed"][0]["pages"] = ["help/arms"]
        new = renewed(old, self.names.language, "1.1.0", english)
        self.assertIn("**Новая работа**\\\nОткройте «Настройки руки».\n", new)
        self.assertIn("- **Руки** больше не роняют предметы. [Подробнее](https://umanamente.github.io/rfe/help/arms/)", new)
        self.assertIn("Руки теперь умеют больше.", new)

    def test_the_model_gets_the_names_and_hints(self):
        packet = self.names.packet(texts(NOTES))
        self.assertIn('"Arm settings" = Настройки руки (Button on an arm.)', packet)
        self.assertIn("transfer arm mk.i = рука Mk.I", packet)
        self.assertIn("Off = Выкл.", packet)
        self.assertIn("- colonist = поселенец", self.names.packet({"a": "Colonists move."}))
        self.assertIn('"Sett" = not a name of its own. Other texts of the mod with it: "Arm settings" = "Настройки руки"', self.names.packet({"a": '"Sett"'}))
        self.assertNotIn("пила", packet)
        self.assertNotIn("Другое", packet)
        backend = FakeBackend(RUSSIAN, RUSSIAN)
        translate(backend, "small", NOTES, self.names)
        self.assertIn('"Arms": Machines.', backend.files)

    def test_an_earlier_translation_is_shown_to_the_model(self):
        backend = FakeBackend(RUSSIAN, RUSSIAN)
        translate(backend, "small", NOTES, self.names, "Руки стали добрее")
        self.assertIn("# Earlier translation", backend.files)
        self.assertIn("Руки стали добрее", backend.files)

    def test_formatting_of_a_person_may_stay(self):
        source = {"a": "See [this](https://x.y)."}
        answer = {"texts": [{"id": "a", "text": "Смотрите [это](https://x.y)."}]}
        self.assertEqual(problems(source, answer, self.names)[0], [])
        self.assertTrue(problems({"a": "See this one here."}, answer, self.names)[0])

    def test_a_renamed_button_keeps_its_old_name(self):
        old = {path.replace("Keyed", "Old/Keyed"): text.replace("A_Arm_Title", "A_Old_Title").replace("Arm settings", "Extraction").replace("Настройки руки", "Извлечение") for path, text in FILES.items()}
        both = lambda *args: "\n".join(old) if args[0] == "ls-tree" and args[-1] == "v0" else old[args[1][3:]] if args[0] == "show" and args[1].startswith("v0") else git(*args)
        names = Names(both, "v1", language("russian"), "v0")
        self.assertEqual((names.shown("Extraction"), names.shown("Arm settings")), ({"Извлечение"}, {"Настройки руки"}))

    def test_a_language_without_the_mod_keeps_the_english_buttons(self):
        names = Names(git, "v1", language("polish"), "v0")
        source = {"a": 'Arms have "Arm settings" and "Do forever".'}
        packet = names.packet(source)
        self.assertIn('"Arm settings" = Arm settings', packet)
        self.assertIn('"Do forever" = rób bez końca', packet)
        self.assertIn("transfer arm = ramię", packet)
        answer = lambda text: {"texts": [{"id": "a", "text": text}]}
        self.assertEqual(problems(source, answer("Ramiona mają „Arm settings” i „rób bez końca”."), names)[0], [])
        self.assertTrue(problems(source, answer("Ramiona mają „Ustawienia” i „rób bez końca”."), names)[0])
        backend = FakeBackend(*[RUSSIAN | {"highlights.0": 'เปิด "Arm settings"'}] * 2)
        translate(backend, "small", NOTES, Names(git, "v1", language("thai"), "v0"))
        self.assertIn("RimWorld has no official Thai translation", backend.system)
        self.assertEqual(Names(git, "v1", language("thai"), "v0").shown("Do forever"), {"Do forever"})

    def test_every_language_of_steam_is_complete(self):
        self.assertEqual(len(LANGUAGES), 29)
        self.assertEqual(len({l["number"] for l in LANGUAGES.values()}), 29)
        for code, about in LANGUAGES.items():
            self.assertEqual(len(re.findall(r"\[[^\]]+\]", about["note"])), 1, code)
            self.assertTrue(about["game"] in GAME["silver"] if about["game"] else not about["mod"], code)
            for term, words in DEVICES.items():
                self.assertEqual(code in words, not about["mod"], f"{term}, {code}")

    def test_numbers_do_not_depend_on_separators(self):
        for text in ("10,000 stacks and 2.5 s", "10 000 Stapel und 2,5 s", "10.000 y 2.5", "2,5 と 10000"):
            self.assertEqual(numbers(text), ["10000", "2", "5"])

    def test_mistakes_are_found(self):
        for key, text, expected in (("highlights.0", "Откройте «Параметры».", "Настройки руки"), ("warning.0", "Проверьте лимиты.", "numbers"),
                                    ("fixed.0", "Руки не роняют предметы.", "use **"), ("fixed.0", "**Руки (все)**не роняют предметы.", "a bracket"), ("summary", "Руки умеют больше!", "exclamation"),
                                    ("title", "", "Missing id"), ("summary", "слово " * 30, "too long")):
            answer = {"texts": [{"id": k, "text": t} for k, t in (RUSSIAN | {key: text}).items()]}
            found = problems(texts(NOTES), answer, self.names)[0]
            self.assertTrue(any(expected in p for p in found), found)

    def test_mistakes_are_sent_back(self):
        wrong = RUSSIAN | {"title": ""}
        backend = FakeBackend(RUSSIAN, wrong, RUSSIAN)
        translate(backend, "small", copy.deepcopy(NOTES), self.names)
        self.assertIn("Missing id: title", backend.heard[-1])
        with self.assertRaises(RuntimeError):
            translate(FakeBackend(*[wrong] * 4), "small", NOTES, self.names)


if __name__ == "__main__":
    unittest.main()
