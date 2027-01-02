# Retexture packs

A retexture pack is a separate mod that changes the look of machines and their parts in RimFactory Evolved. The list of packs in this folder comes with the mod, and the game shows it in **Machine looks** > **Find packs**. A new pack appears there with the next update of the mod.

## Make a pack

1. Download [Pack Studio](https://github.com/umanamente/rfe-pack-studio) and create a pack. It runs on your computer and shows the machines at work without the game.
2. Enter a name and an author, and select the machines. They start with the pictures of [Classic Look](https://github.com/umanamente/rfe-classic-look).
3. Change the pictures. The [guide](Guide.md) explains the files, and how to add moving layers and texts without a shader.
4. Put the pack in the `Mods` folder of the game, enable it and restart the game. Open **Machine looks** with the palette button in the panel of a machine or in the mod settings, and select the pack. A picture that you save while this window is open appears on the map.
5. Add an [icon](Guide.md#add-an-icon).
6. Publish the pack in the Steam Workshop from the mod list of the game.

Without Pack Studio, start with the [template](https://github.com/umanamente/rfe-pack-template).

A free pack may contain our pictures, models and shaders, changed or not, but not the logo. You may not use them in other mods or projects. [Section 2.1 of the license](../LICENSE) lists the conditions.

## Add a pack to the list

The pack must be in the Steam Workshop and have an [icon](Guide.md#add-an-icon). Open a pull request that adds one picture to this folder and one entry to [catalog.json](catalog.json). If you do not use Git, [open an issue](https://github.com/umanamente/rimfactory-evolved/issues/new) with the link to the pack and the picture.

```json
{
  "name": "Copper Works",
  "author": "Your name",
  "description": "Every drill in old copper.",
  "machines": 5,
  "packageId": "yourname.rfe.copperworks",
  "steam": "1234567890",
  "picture": "copper-works.jpg"
}
```

| Field | Rule |
|---|---|
| `name`, `author` | Up to 60 characters |
| `description` | One sentence in English, up to 160 characters |
| `machines` | The number that **Machine looks** shows for the pack |
| `packageId` | The ID from `About.xml` of the pack |
| `steam` | The number at the end of the Workshop link. Players install the pack from there |
| `picture` | A PNG or JPG file in this folder, about 850 × 225 pixels and up to 300 KB. It shows machines of the pack in the game |

The author can ask us to remove a pack at any time.
