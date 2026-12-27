# What a translator needs to know about one line

<!-- summary: A line can have the right number of placeholders and still describe the wrong action. We checked the English source, the controls beside it and the mods that make the target exist. -->

A bill in RimWorld is an order to make something. A recipe describes how to make it. One order can call for several cycles of the same recipe. When we wrote about sharing orders across several assemblers, we needed to keep those distinctions consistent in the code comments, the instructions for the player and the text beside the repeat count.

We chose English for the source, comments, technical guides and public articles. This gives us one place to settle what a setting means before we describe it in the other languages. The setting itself still needs a stable identity so the game can find the right wording for each player.

![The English output menu](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/artwork/decisions/hold-settings.png?raw=true)

*The English output menu. Keep at output and Forbid use describe two different things a colonist can do with the same stack.*

Take **Keep at output**. The command looks up `RFE_OutputKeep` in the interface catalogue. The longer explanation has its own key. We can shorten a button without cutting the explanation of which items are protected. Translations use those same keys in the corresponding language folder.

A machine name follows a different route. Its English label already belongs to the XML definition that creates the building. Copying that label into a second English catalogue would give us two places to edit whenever we renamed it. Other languages supply a replacement for the label field using the definition’s name and type.

We found a problem with our own English while reviewing the first six languages. The portable recipe database warned that moving it would cost the player its learned recipes. Someone following that advice might build a second database just to collect instructions from another bench.

We checked what happens on either side of the moment a recipe finishes. Move the database while it is learning and that work is interrupted. Wait until the recipe is stored and it travels with the machine. We put that distinction in the English description before asking anyone to translate it.

<details>
<summary>Where to change the wording</summary>

| What changes | English source | Where another language supplies the wording |
| --- | --- | --- |
| Button or message | The owning module’s Keyed.xml | The same key in its language folder |
| Building label | The building definition | The corresponding ThingDef field |
| Explanation of a design decision | The project article | Outside the game catalogue |

</details>

As we prepared seven more languages, we tried reading the English files without looking at the windows they described. Nothing in the sentence **Keep {0} of each item at the output** showed that the number would be an editable field with buttons on either side. A translator can move the field to suit the sentence, but it must still appear exactly once.

We started putting a short comment beside the English source, including fields in the building definitions. For the conveyor tool the note explains that the player is drawing a route across the map. For the arm command it explains that the label appears beneath an icon and must be distinguishable from the existing Settings tab.

Some lines needed more space. In the inscription on the memorial printer, a machine prints a smaller copy of itself. A little material appears on the print bed. By morning it has doubled. The reference to [gray goo](https://en.wikipedia.org/wiki/Gray_goo) depends on the second act of copying and on the time it takes.

![The miniature printer from the memorial collection](https://github.com/umanamente/rfe/blob/74f4f1d8fc5e9543bc6eb1a2dda19b38ae31b222/assets/artwork/decisions/print-printer.png?raw=true)

*The miniature printer from the memorial collection. The inscription is part of the artwork’s description in the game.*

We asked for that overnight doubling to survive translation even where the allusion would be implicit. The dedication to Thornsworth, artist and developer on Project RimFactory Revived, stays in its own paragraph.

We could check the wording of an optional recipe just as carefully and still get a warning on startup. If the player had never installed the mod that created the recipe, there would be no field to translate. Sorting the catalogue by language alone could make a missing dependency look like a spelling mistake.

The brewing integration gave us two closely related examples. `Brew_VBE_Ambrandy` belongs to Vanilla Brewing Expanded. Our three translated fields for `Brew_VBE_Cider` require Vanilla Plants Expanded as well.

<!-- decision-widget: cider -->

| Active add-ons | Ambrandy translation | Cider translation |
| --- | --- | --- |
| Neither | Off | Off |
| Plants alone | Off | Off |
| Brewing alone | On | Off |
| Brewing and Plants | On | Name, description and job text |

<!-- /decision-widget -->

The module declares the combination once. The package audit can predict which folders match the player’s selection. In the game we can check that the recipes exist and the fields actually changed. A missing cider target deserves investigation when both add-ons are active. With neither one installed the correct result is to leave those fields out.

We finished the review of the existing languages first. At that point each main catalogue contained 1,141 interface entries. We checked another 453 fields on game objects separately, including their names and descriptions. Then we added Finnish, French, German, Italian, Ukrainian and the two Spanish variants.

The game now has English and twelve translated catalogues, including separate Spanish and Latin American Spanish entries. We kept the site’s articles in English for this stage. Adding a game language requires the labels, descriptions and messages that appear in the game. It leaves the documentation and the identifiers used by existing saves alone.
