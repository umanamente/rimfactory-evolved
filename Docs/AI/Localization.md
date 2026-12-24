# Localization

The mod supports English and 12 other languages. The complete terminology and field notes are in the [translation guide](../maintainers/Localization/Translators.md).

## Where text lives

| Text | English source | Translations |
|---|---|---|
| Interface text used by C# | `Localization/English/Keyed.xml` in the owning module | `Localization/<language>/Keyed.xml` |
| Names and descriptions | The Def itself | `Localization/<language>/<DefType>.xml` |
| Conditional integration | The integration's catalog or Def | `Localization/<language>/<scope>/...` |

## Change text

1. Edit the English source and its `Translators:` comment. State where the text appears and what each argument contains.
2. Keep an existing key when its meaning is unchanged. Use a new key when the meaning or arguments change.
3. Update all 12 translations. Preserve arguments, line breaks and rich-text tags.
4. Use the names from RimWorld's own language files for vanilla items and terms.
5. Search for obsolete uses of an old key before deleting it.
6. Package the mod, run the unit tests and run `--catalogs`.

Never build a sentence from translated fragments. Pass values as named or numbered arguments. Do not hardcode player-facing text in C#.

The catalog audit finds missing keys, placeholders and invalid references. It cannot prove that a translation is accurate. State when a translation was not reviewed by a speaker. The game report `REVIEW` means that no errors were found but some items need a person to look at them.
