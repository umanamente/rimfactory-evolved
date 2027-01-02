<!-- draft {"profile": "claude-subscription", "model": "claude-opus-5-6", "date": "2027-01-02", "cost": 0.0, "commit": "472691304c"} -->
*A draft of claude-opus-5-6, 2027-01-02, no charge. It knows the commits up to 472691304c.*

## Fish farms and furnaces work with more mods

Your fish farms, furnaces and fermenting tanks now work with FishIndustry (Continued), Vanilla Iron and Steel (Continued) and Medieval 2. Belts can also fill the wall ports of the add-on Compact.

> [!WARNING]
> Fish farms disappear if only the original FishIndustry adds them to your game. Replace it with FishIndustry (Continued) before you load your save.

*The notes with a line on the left are for developers.*

### Also new

- **Fermenting tanks** make wine from must and mead from honey with Vanilla Factions Expanded - Medieval 2. Fridge I/O ports accept its must.

  > The recipes `Brew_VFEM_Wine` and `Brew_VFEV_Mead` now also exist for Medieval 2 and use `VFEM2_Must` and `VFEM2_Honey`. They keep the names of the recipes for the older Medieval and Vikings mods. 0e1e5e7

- **Retexture packs** can also change the look of fish food and of machine parts, such as robotic arms, chips and frames.

  > There are nine new `MachineLookDef` entries in the new group `Parts`, and `FishFood` in `Agriculture`. The `TablePart_*` pictures show the same items on the display of the robotic machining table. Layers do not work on items. 5dd598e

- **A compatibility list** on the website shows how 39 other mods did in tests with RimFactory Evolved. [Read more](https://umanamente.github.io/rfe/help/compatibility/)

  > `Docs/Gamers/Compatibility/mods.json` records the exact Steam builds, tested features and limitations. The listed tests ran with version 1.4.0, so Compact still has the result "Patch required". 524a71a, ee9462b, 5946a42, 4726913

### Fixed

- **Fish farms** now appear with FishIndustry (Continued) even without Odyssey. They then give the meat of its fish, and the saltwater farm also gives oysters.

  > The patches looked for the mod name `FishIndustry` and the ID `Rikiki.FishIndustry`. They now expect `FishIndustry (Continued)` and `Mlie.FishIndustry`. The fish of this mod are animals, so the farms yield `Meat_Seasnake` and others. With Odyssey they give the fish of the game. 0e1e5e7

- **Wall ports** of the add-on Project RimFactory - Compact take items from belts. The items used to stay on the belt.

  > Compact patches `RefreshInput` on `Building_StorageUnitIOPort`, but only the base class had that method. The class now overrides it, so Harmony finds it. 16600db

- **Furnaces** can forge the iron of Vanilla Iron and Steel (Continued) into steel. You also need a mod that adds coal.

  > The patch looked for the old mod name `Vanilla Iron and Steel`. `PRF_FurnaceI` gets the recipe `NECForgeSteel`, the other two furnaces get `NECForgeSteelBulk`. 0e1e5e7

- **Breakers** from the mod RT Fuse have an upright picture and animation when they stand vertically. In a row, the front one now covers the one behind it.

  > The vertical view was the horizontal picture turned by 90 degrees. It now uses `Breaker30kMotionVertical` and `Breaker300kMotionVertical`, which retexture packs can replace. `addTopAltitudeBias` and `Canvas.Biased` sort adjacent breakers. c5d1c5d, bca92fb

- **Meat grinders and growzone pullers** overlap correctly too: the machine in front covers the one behind it.

  > Both are drawn each frame and extend over their cells. Their graphics now set `addTopAltitudeBias`. A new test finds machines that lack it. 0b01cf0

### Good to know

- The "Create a pack" button is gone from "Machine looks". To make a retexture pack, use Pack Studio, a separate program for your computer.

  > `NewPackWindow` and its texts are removed. `PackMaker` stays, because Pack Studio uses it. The original pictures and shaders are in the folders `Textures` and `Shaders` of the mod. c52737c

### Only for developers

- `Seam` and `Share` moved from `TallTop` to `SpriteRows`, because the website and Pack Studio list the files that they compile and a new file stopped both. eb6d60a

- One command retests the listed mods, and an automatic check watches them for new builds on Steam. Many supported mods now have test scenarios of their own. 881fb03, 57b0b3e, ee9462b, 5946a42

- The overlap tests and the storage cooling tests were missing from the project and never ran. They run now, and another test keeps the list of tests complete. 0b01cf0

### For translators

- "must": A noun: pressed grape juice that ferments into wine. It is an item of the mod Medieval 2, not the verb "must".
- "Medieval 2": Short name of the mod Vanilla Factions Expanded - Medieval 2. Keep the names of mods in English.
- "the original FishIndustry": The older mod named FishIndustry. FishIndustry (Continued) is a different mod that replaces it. Keep both names in English.
- "Replace it with FishIndustry (Continued)": "It" is the original FishIndustry mod, not the fish farm. The player changes the mod list.
- "Fermenting tanks": A machine of this mod that ferments drinks without a colonist. Use its name from the game.
- "the meat of its fish": "Its" refers to the mod FishIndustry (Continued). The farms give fish meat, not whole fish.
- "Breakers": Electrical circuit breakers that protect a power grid from short circuits.
- "In a row, the front one now covers the one behind it.": This is about how the pictures overlap on the map. The front one is closer to the bottom of the screen.
- "Wall ports": Storage ports built into a wall. They come from the add-on Compact, not from this mod.
- "Compact": Short name of the add-on Project RimFactory - Compact. Keep it in English, it is not an adjective here.
- "Retexture packs": Separate mods that replace the pictures of machines.
- "growzone pullers": Machines that collect items lying in a growing zone and move them to one output cell. Use the name from the game.
