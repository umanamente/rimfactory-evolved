<p align="center">
  <img src="Docs/images/banner.jpg" alt="RimFactory Evolved" width="100%">
</p>

<p align="center">
  <b>Conveyors, robotic arms, digital storage and drones for RimWorld 1.7</b>
</p>

<p align="center">
  <a href="https://steamcommunity.com/sharedfiles/filedetails/?id=3861838116"><b>Subscribe on Steam Workshop</b></a>
</p>

<p align="center">
  <a href="https://umanamente.github.io/rfe/guide/">Live demos</a> ·
  <a href="https://umanamente.github.io/rfe/help/getting-started/">Build your first line</a> ·
  <a href="https://umanamente.github.io/rfe/devices/">Device catalog</a> ·
  <a href="https://umanamente.github.io/rfe/help/">Player guide</a> ·
  <a href="https://umanamente.github.io/rfe/help/troubleshooting/">Troubleshooting</a> ·
  <a href="Docs/maintainers/README.md">For developers</a>
</p>

RimFactory Evolved lets a colony run its own workshops. Goods travel by belt, storage hands them out through ports, machines work at your benches and drones look after the fields. It is an independent project based on Project RimFactory Revived 3.0.0 and maintained by Umanamente.

![A colony with a sorting line, digital storage, workshops and drone fields](Docs/images/colony.jpg)

## What you can build

<table>
  <tr>
    <td width="50%"><img src="Docs/images/sorting.jpg" alt="A turntable sends wood, stone blocks and steel to different stores"><br><b><a href="https://umanamente.github.io/rfe/guide/belts/">Conveyors</a></b> move and sort items on the floor, in walls and underground. <a href="https://umanamente.github.io/rfe/guide/pullers/">Transfer arms</a> load and unload them.</td>
    <td width="50%"><img src="Docs/images/storage.jpg" alt="A digital storage unit receives goods from an express belt"><br><b><a href="https://umanamente.github.io/rfe/guide/ports/">Digital storage</a></b> keeps hundreds of stacks in one building and serves them through ports.</td>
  </tr>
  <tr>
    <td><img src="Docs/images/production.jpg" alt="An assembler makes components from steel that arrives through a tunnel"><br><b><a href="https://umanamente.github.io/rfe/guide/assemblers/">Automatic production</a></b> works at your benches or runs learned recipes without a colonist.</td>
    <td><img src="Docs/images/fields.jpg" alt="Drones harvest corn and rice"><br><b><a href="https://umanamente.github.io/rfe/guide/drones/">Drones</a></b> farm, haul, clean and fight fires.</td>
  </tr>
  <tr>
    <td><img src="Docs/images/mining.jpg" alt="A pulse drill sends steel slag to a furnace"><br><b><a href="https://umanamente.github.io/rfe/guide/drills/">Drills</a></b> and furnaces turn the ground below into metal.</td>
    <td><img src="Docs/images/research.jpg" alt="A colonist works at a research terminal"><br><b><a href="https://umanamente.github.io/rfe/help/research/">Research</a></b> opens the next step, from a first belt to a large factory.</td>
  </tr>
</table>

[Construction wagons](https://umanamente.github.io/rfe/guide/wagons/) carry materials to building sites. Kitchens and animal stations complete the set. Every device has an article with settings, an example and common problems. The [live demos](https://umanamente.github.io/rfe/guide/) run the mod's own code in your browser, so you can try the machines before you build them.

## Getting started

1. Subscribe to [RimFactory Evolved on Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3861838116) and to [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077), which it requires.
2. Enable both in the game's mod list, with Harmony first. Disable Project RimFactory Revived and Lite.
3. Build a [first production line](https://umanamente.github.io/rfe/help/getting-started/).

The package ID is `umanamente.rimfactoryevolved`. DLC are optional. See the [installation guide](https://umanamente.github.io/rfe/help/installation/) for more details.

## Switching from Revived

Keep only RimFactory Evolved enabled. Installed but disabled copies of Revived and Lite trigger no warning. If either is active alongside Evolved, RimWorld 1.7 loads only Evolved's conflict dialog and translations.

Choose **Disable Revived and restart** to back up the active profile's `ModsConfig.xml`, remove only Revived from the active list and restart RimWorld. Other mods keep their order. Look for `ModsConfig.xml.rfe-*.bak` beside the original file. If the game stays open after a successful change, quit and start it again.

If the button is unavailable, choose **Open mod list**. Check add-on compatibility and load order, disable Revived and Lite, and restart. A legacy dependency can work with Evolved even when automatic migration has not been verified. For a mod list set with `-mod`, change the launch arguments instead.

Turn off automatic save loading before switching. Developer autostart and `-quicktest` can enter a map before the dialog appears. Quit without saving if that happens. If the game cannot reach the menu, close it and use your mod manager to disable Revived and Lite. Keep your original save and test the change on a copy.

<details>
<summary><b>Add-ons that require Revived</b></summary>


Keep Revived and Lite disabled. Start RimWorld with Evolved enabled, then enable the add-ons and use the in-game mod manager's sort command before restarting. Once loaded, Evolved offers itself as an alternative for active add-ons that require Revived. It respects other active providers, declared incompatibilities and load order constraints. Changes are applied in memory.

For legacy add-ons that directly require Revived, Evolved also handles top-level `MayRequire` and `MayRequireAnyOf` conditions in Defs. It leaves explicit Evolved branches alone. Earlier folder selection, external managers, version warnings and direct C# checks for Revived are unaffected. A satisfied dependency alone cannot guarantee compatibility with a particular add-on or save.

For Project RimFactory - Materials, load Evolved first. Evolved adapts legacy XML for material sounds, glass wall placement, assembler bills and the standing lamp cost.

</details>

The [compatibility page](https://umanamente.github.io/rfe/help/compatibility/) lists devices that appear with other mods.

## Documentation

| For | Start here |
|---|---|
| Players | [Player guide](https://umanamente.github.io/rfe/help/), [live demos](https://umanamente.github.io/rfe/guide/) and [device catalog](https://umanamente.github.io/rfe/devices/) |
| Curious readers | [Behind the Scenes](https://umanamente.github.io/rfe/decisions/), the stories of how the mod was made |
| Developers and translators | [Maintainer documentation](Docs/maintainers/README.md) |
| AI agents | [Instructions for agents](Docs/AI/README.md) |

## Build and test

Use Git and .NET SDK 10. Run the following commands at the root of a fresh checkout. The SDK restores package dependencies automatically. No files from earlier revisions or game installations are needed.

```powershell
dotnet build Build/ProjectRimFactory.csproj -c Release
dotnet build Build/ProjectRimFactory.csproj -c Release -t:Package
dotnet test Tests/Projects/Unit/ProjectRimFactory.Tests.csproj -c Release
dotnet test Tests/Projects/Performance/ProjectRimFactory.PerformanceTests.csproj -c Release
dotnet run --project Tests/Runner -c Release -- --catalogs
```

The Package target assembles the runtime under `artifacts/package/RimFactoryEvolved/`. The [packaging guide](Docs/maintainers/Packaging/README.md) lists what has to stay in the package.

On Windows with RimWorld 1.7 and Harmony installed, `dotnet run --project Tests/Runner -c Release` checks machines inside a private copy of the game. The [test runner guide](Docs/maintainers/Testing/README.md) describes every option.

Core contains the common runtime. Modules group gameplay code, data, graphics, localization and tests. Compatibility groups integrations by provider. See the [module development guide](Docs/maintainers/Modules/README.md).

## Localization

The mod includes English, Russian, Simplified Chinese, Traditional Chinese, Korean, Brazilian Portuguese, Ukrainian, Italian, Finnish, French, German, Spanish (Spain) and Spanish (Latin America). The translations cover the active mod, conflict dialog and conditional add-on catalogs. See the [translator guide](Docs/maintainers/Localization/Translators.md) for terminology and English source notes.

## Credits and licenses

RimFactory Evolved is source-available under the [RimFactory Evolved License](LICENSE). It is not open source. You may read the code, play with the mod, change it for yourself, propose changes and publish add-ons that contain no project code or artwork. Free retexture packs that require the mod may include its textures, models and shaders, changed or not, and free tools for making such packs may include what they need. Otherwise you may not publish forks or reuse the artwork. If a new RimWorld version breaks the mod and it gets no update for a year, the license allows unofficial forks on the conditions it lists. By submitting a change, you accept section 6 of the license.

The original Project RimFactory was created by spdskatr. Project RimFactory Revived was developed by zymex22, Sn1p3rr3c0n and contributors. Their work is acknowledged in [Credits](CREDITS.md), the original [MIT licenses](THIRD_PARTY_NOTICES.md#mit-components) and [third-party notices](THIRD_PARTY_NOTICES.md). The original maintainers have no responsibility for this edition.

We used original Project RimFactory and Project RimFactory Revived images as references for the new artwork. See the [artwork credits](CREDITS.md#artwork-references) and [license notices](THIRD_PARTY_NOTICES.md#artwork).

Portions of the materials used to create this content/mod are trademarks and/or copyrighted works of Ludeon Studios Inc. All rights reserved by Ludeon. This content/mod is not official and is not endorsed by Ludeon.
