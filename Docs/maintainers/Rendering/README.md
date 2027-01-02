# Rendering

## Choose a method

| Content | Method | Example |
|---|---|---|
| Does not move | Map mesh | Machine body, floor, lamp |
| A few moving parts | Property block and a shader clock | Terminal chart, cooker display |
| Many identical moving copies | Instanced batch | Belts, items on belts, transfer arms |
| Image generated for one device | Compute shader | Aquaculture water, drone dock |

Static bodies cost almost nothing per frame because they are part of the section mesh. After a visible state change, mark that section dirty. Do not redraw a static body every frame to animate one small part.

### Overlap

What stands closer to the player covers what stands behind it. Keep a machine in the `Building` layer, where the game already draws the southern neighbor in front. A machine in a higher layer cuts off the top of a crate in front of it.

The game sorts only printed buildings this way. A `RealtimeOnly` building whose sprite hangs over its footprint needs `addTopAltitudeBias` in its `graphicData`, and its moving parts need the same slope. [OverlapTests](../../../Core/Tests/Unit/OverlapTests.cs) fails without it.

A sprite that reaches past the back edge of its building needs [CompTallTop](../../../Core/Framework/Components/CompTallTop.cs). It prints that top again above belts, ports and displays, and below items and pawns.

## Belts and arms

[SectionLayer_Transit](../../../Modules/Logistics/Shared/Code/Rendering/SectionLayer_Transit.cs) owns the drawing of one map section.

1. A belt or arm registers a [TransitEntry](../../../Modules/Logistics/Shared/Code/Rendering/TransitEntry.cs).
2. When it changes state, the entry writes origin, route, start tick, progress, rate, size and tint.
3. [TransitBatch](../../../Modules/Logistics/Shared/Code/Rendering/TransitBatch.cs) groups records by mesh and material and uploads them only after a change.
4. Every frame the mod publishes one global clock. The vertex shader calculates the current position from the clock and record.

A moving item therefore needs no CPU update between two belts. `TransitInstance` in C# matches the block in [RFE_Transit.glsl](../../../Modules/Logistics/Shared/Graphics/Shaders/RFE_Transit.glsl), which is seven vectors of four floats. The clock wraps at 10,000 ticks and carries a wrap counter. Both sides use it, so that animation stays precise in an old colony.

The simulation finishes a belt's job, waits one tick and only then hands the stack over. The picture does not show this wait. `CargoMotion` in [TransitMotion.cs](../../../Modules/Logistics/Shared/Code/Logic/TransitMotion.cs) plans the way to the exact tick of the handoff, and the next belt continues it at the same speed. The record changes only when this goal changes:

- If the next cell will still be occupied, the stack slows down and waits a third of the way along its belt. If this is known too late, it rolls out softly and moves back slowly.
- When the cell becomes free, the stack leaves from wherever it is and arrives at the new handoff tick.
- If a handoff is late for another reason, the stack slows down just past the border instead of stopping.

`cargoTravel` in [RFE_TransitPath.glsl](../../../Modules/Logistics/Shared/Graphics/Shaders/RFE_TransitPath.glsl) repeats the same formula. Change both together.

An item texture that needs its own renderer falls back to ordinary drawing. Buffers rotate through several slots, because the GPU can still be reading the previous one. An empty item batch goes to a [TransitPool](../../../Modules/Logistics/Shared/Code/Logic/TransitPool.cs) with a byte budget and waits before another texture can reuse it.

## Shaders

A `ShaderDef` names the GLSL stages. A `ShaderTypeDef` with the path `Map/<name>` exposes the shader to materials. The engine compiles GLSL 450 for its own renderer. These are not OpenGL programs, and the camera and lighting blocks come from the engine.

Uniforms in `set=2,binding=0` receive material and property block values. Textures follow from binding 1. Shared functions live in `Graphics/Shaders` without a stage suffix and are included by name.

| Clock | Use |
|---|---|
| Game ticks | Transfers and work. Pauses with the game and follows its speed |
| Real time | Interface and short warnings that must finish during a pause |

Fold large tick numbers before they reach a shader. A float loses single ticks after about 16.7 million.

[AnimationKernel](../../../Core/Graphics/Code/AnimationKernel.cs) loads a compute shader. Headless mode skips it. If loading fails, the first draw tries again and the device keeps a static appearance.

## Artwork

Edit the file in `Graphics/Art/Sources` and run its exporter. The exported PNG in `Graphics/Textures` is what the game loads. The [module guide](../Modules/README.md#graphics) lists the exporters with a check mode. Record new sources, authors and licenses in [the credits](../../../CREDITS.md) and [notices](../../../THIRD_PARTY_NOTICES.md).

The list of views to inspect after a change is in the [agent guide](../../AI/GraphicsAndShaders.md#when-the-appearance-changes) and applies to people as well.

## Retexture packs

A pack is a separate mod with a `SkinPackDef` and this folder:

```text
Skin/Machines/<look>/<picture>.png
Skin/Machines/<look>/<ShaderDef>.frag.glsl
Skin/Machines/<look>/Machine.xml
Skin/Fonts/<font>.rfefont
```

The game does not load `Skin` itself, so a pack takes no video memory until the player selects it. [SkinManager](../../../Core/Graphics/Code/Skins/SkinManager.cs) applies the choice from the mod settings. The change is visible at once, also on a running map.

- **Pictures.** [SkinTextures](../../../Core/Graphics/Code/Skins/SkinTextures.cs) writes the new pixels into the loaded texture. Materials, icons and static fields keep their reference. `Texture2D.Compress` would store the pixels in the disk cache of the original, so the code compresses in place.
- **Items.** A `MachineLookDef` can also name an item, such as a machine frame. The group `Parts` holds the items that machines are built from.
- **Atlases.** The game copies small building pictures into an atlas at startup. Packs are applied after that, and a replaced picture is drawn from its own texture.
- **Shaders.** [SkinShaders](../../../Core/Graphics/Code/Skins/SkinShaders.cs) gives the engine another fragment file and requests a shader reload. The vertex stage holds the motion and cannot change.
- **Errors.** The sides of a machine change only together. A picture must keep its proportions, and a shader must compile and match the vertex stage. A file that fails keeps the original, and the log names the pack and the file.
- **Layers.** `Machine.xml` adds pictures and texts and hides parts of the machine. [SkinLayers](../../../Core/Graphics/Code/Skins/SkinLayers.cs) sets the uniforms once, and one shader computes the bars, digits and motions from the job and the clock. [LayerProperties](../../../Core/Graphics/Code/Skins/Layout/LayerProperties.cs) is the only description of the format, and a test compares it with the [guide for authors](../../../RetexturePacks/Guide.md).
- **Wagon pictures.** A pack that hides `model` shows the wagon as a flat picture. `RFE_WagonPicture` finds its sides in a second picture with heights. The model stays in the window of the wagon.
- **3D models.** The subfolder `Skin/Machines/<look>/Model` is reserved for a model that mods with a 3D view can show in place of ours. Nothing reads it yet, and this mod ignores subfolders. A separate mod will draw the models and hold the code for each 3D mod, so a pack never contains code.
- **New packs.** [Pack Studio](https://github.com/umanamente/rfe-pack-studio) creates them with our [PackMaker](../../../Core/Graphics/Code/Skins/PackMaker.cs). The game has no button for it.
- **Published packs.** [The catalog](../../../RetexturePacks/README.md) and its pictures ship with the mod. The game reads nothing from the internet, so a new pack appears with the next release.

The palette button in the panel of a machine ([LookButton](../../../Core/Graphics/Code/Skins/LookButton.cs)) and the mod settings open **Machine looks**. While it is open, packs in the `Mods` folder are checked once a second, and a saved picture appears at once.

An original without its own PNG file cannot be restored, so such a picture is not replaced.

## Reuse outside the game

The project website is planned to play these shaders in a browser. See [the decision index](../ADR/README.md). WebGL 2 has no storage buffers in vertex shaders, so instance records must become attributes or textures. A shader that depends only on its inputs and a clock is easier to move than one that reads engine buffers.

## Check the result

- Compare paused, normal and fast speed.
- Check the picture at each zoom level, in the dark and in each rotation.
- Load a save during the animation.
- Force the fallback path and confirm that the device remains visible.
- Use the [interface](../Testing/Interface.md) and [video](../Testing/Video.md) suites, then look at the images. Passing tests cannot confirm that a picture is right.
