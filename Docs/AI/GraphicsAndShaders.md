# Graphics and shaders

## Files

| Purpose | Location inside a module |
|---|---|
| Editable source | `Graphics/Art/Sources` |
| Export script | `Graphics/Art/Scripts` |
| Packaged PNG | `Graphics/Textures` |
| Shader definition | `Graphics/Shaders/Defs` |
| GLSL program | `Graphics/Shaders/Map` |
| Embedded mesh | `Graphics/Models` with an `Embed` entry |

Edit the source and run its export script when both exist. Do not retouch an exported PNG. `Module.xml` maps textures to their packaged path, which may differ from the source path.

## When the appearance changes

Check each of these views and update those that no longer match.

1. The building in every rotation, by day and by night, with and without power.
2. Damage, stuff color and the blueprint.
3. The construction button. A small, simplified icon can be set with `uiIconPath`.
4. The object's row in the expanded dropdown. Its `DesignatorDropdownGroupDef` should use `<iconSource>Placed</iconSource>`. The default `Cost` shows a construction material.
5. The minified item and any use of the texture in windows.
6. The fallback appearance when an animated part cannot be drawn.

A shared dropdown setting affects all its entries. Look at the whole menu.

## Retexture packs

Players can replace the pictures and shaders of a machine with a retexture pack. A `MachineLookDef` in `Data/Defs/MachineLookDefs` of the module lists what a pack may replace.

- Add each new machine picture and shader to one look. A unit test fails if one is missing. Buttons, window icons and items are not part of a look and are listed in that test.
- A look, picture or shader name is the name of a folder or file in published packs. Do not rename it. If you must, tell the owner that packs will lose it.
- Keep the proportions of a picture and the inputs of its fragment shader. Packs are drawn for them.
- `<parts>` of a look lists what a pack can hide. The code that draws a part asks `SkinLayers.Of(def)?.Hides("part")`. Describe a new part, property or value in `RetexturePacks/Guide.md`. A unit test compares them.
- Published packs use the format of `Machine.xml`. Only add to it. Do not change the name, meaning or default of a property or value.
- The pack writes its pixels into the texture that the game already loaded. Do not copy the pixels of a machine picture into another texture, because the copy would keep the original look.

[How replacement works](../maintainers/Rendering/README.md#retexture-packs).

## Shaders

- The source is GLSL 450. A `ShaderDef` lists the program stages. A `ShaderTypeDef` makes it available to materials.
- When a definition lists only a fragment stage, the engine supplies the vertex stage. Its outputs must match your inputs.
- Shared code uses `#include`. Changing an included file affects every program that includes it.
- Keep animation in the shader when it depends only on time and a few parameters. Update CPU data when the machine changes state, not each frame.
- Use game time so that the animation stops when the game is paused and follows its speed.
- Static geometry belongs in the map mesh. Mark its section dirty after a visible state change. Many moving copies should use the existing instanced batches in `Modules/Logistics/Shared`.
- Three compute shaders draw aquaculture, the drone dock and port mist. Loading is skipped in headless mode. Preserve the retry and fallback paths.

Keep C# structures and GLSL blocks identical in field order, type and padding. A mismatch can compile and still draw garbage.

## Verify

Unit tests cover motion functions, texture dimensions and shader declarations. They cannot judge the final image. Use the [interface suite](../maintainers/Testing/Interface.md) or a [recorded scenario](../maintainers/Testing/Video.md) for that and inspect the picture. The rendering design is explained in the [maintainer guide](../maintainers/Rendering/README.md).
