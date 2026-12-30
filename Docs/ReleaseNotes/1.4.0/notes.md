## Choose the look of your machines

Retexture packs can now give your machines a new look. Choose one pack for the whole factory or a different one for each type of machine.

*The notes with a line on the left are for developers.*

### Highlights

**A look for each machine**\
Open "Machine looks" in the mod settings and choose a retexture pack for all machines or for each type. Such a pack is a separate mod with new pictures, which you first enable in the mod list. A drill can use a pack while your belts keep the original look, and you need no restart to switch.

> A `SkinPackDef` with format 1 marks a mod as a pack. `MachineLookDef` lists the pictures and shaders that a pack may replace. The choices are in the mod settings under `RFE_MachineLooks`, not in saves. A faulty file keeps the original, and the log names it. 2fe756d

**Draw your own pack**\
Use "Create a pack" in "Machine looks", and the game makes a mod folder and copies the original pictures as samples. Draw over them, save them in the pack folder, enable the pack and restart the game. Then choose your pack, and each picture you save appears on the map while "Machine looks" is open.

> `PackMaker` writes the pack to the Mods folder. The samples go beside the saves, so that the pack holds only the pictures that you change. Only packs in the Mods folder update while the window is open. `RetexturePacks/Guide.md` links the Pack Studio, a preview without the game. 2fe756d

### Also new

- **Published packs** appear under "Find packs", where you can install them from Steam. The first one is Classic Look, which draws the machines like Project RimFactory Revived.

  > The list is `RetexturePacks/catalog.json` in the mod, and the game loads nothing from the internet for it. To add a pack from the Steam Workshop, open a pull request with an entry and a picture. It appears with the next update of the mod. 2fe756d

- **Packs** can also add moving pictures, bars and texts to batteries and machines with bills, for example the progress of a job.

  > Layers are described in `Machine.xml`, without a shader. `<hide>` switches off parts that the mod draws, such as `screen` or `animation`. If a pack hides `arm`, stacks jump from cell to cell. `RetexturePacks/Guide.md` lists all properties, values and parts. 2fe756d

### Fixed

- **Large bases** slow the game down less while many machines wait for power. The game used to search all machines for them all the time. Now it usually stops at the seventh.

  > A transpiler on `PowerNet.PowerNetTick` ends the search at seven waiting consumers, except in every 30th tick, when the game uses the full list. Machines restart as before. If the game method looks different, it stays unchanged and the log has a warning. 74fee95

### Good to know

- **Chosen looks** apply to all your saves, not only to the current one.

- **Free retexture packs** may now contain the mod's pictures, changed or not. You may not use them in other mods or projects.

  > Section 2.1 of the license lists all conditions. They also cover models, shaders, the logo and the required link to the mod. Section 2.2 allows free tools for making packs to include the parts of the mod that they need. The owner may list a published pack in the catalog and removes it if its author asks. 2fe756d

### Only for developers

- The arm signs `Transit/ArmClockwise`, `Transit/ArmCounter` and `Transit/ArmThrough` are gone. Each arm now has its own, such as `Transit/Arm1Clockwise` or `Transit/ArmWallThrough`. Mods that replace these textures must use the new names. 2fe756d

- `SkinTextures` writes the pixels of a pack into the texture that is already loaded. When a pack first replaces a picture, it patches `Graphic.TryGetTextureAtlasReplacementInfo`, so that the static atlas does not show the original. 2fe756d

- Packs can replace the fragment stage of a shader. A file that does not compile or fit the vertex stage is not used, and the log names the reason. 2fe756d

- The offline tests can measure code coverage with `--coverage`. 8429f78
