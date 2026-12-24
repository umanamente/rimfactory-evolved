# Component packaging

The component series uses original Project RimFactory Revived graphics as visual references, including the drone, robotic arm and advanced AI core. See [artwork credits](../../../../CREDITS.md#artwork-references) and [license notices](../../../../THIRD_PARTY_NOTICES.md#artwork). The illustrations and their exports are covered by the [project license](../../../../LICENSE), which does not allow reuse in other works.

[ComponentBox.svg](Sources/ComponentBox.svg) supplies the shared cardboard, opening and
folds. The SVG previews the basic AI chip. Each PNG in `inserts/` contains one
part and its fitted liner. The exporter combines these layers into the 256 × 256
textures used on the map and in the interface.

| Box | Base market value in silver | Contents |
| --- | --- | --- |
| Grey | Below 400 | Fish food, robotic arm, basic AI chip, small frame |
| Blue | 400 to below 1,000 | Drone module, data reel, medium frame |
| Orange | 1,000 and above | Large frame, advanced AI core, qubit processor |

The assignments in [export.cjs](Scripts/export.cjs) are fixed at export time. The
packed module has its own texture so flying drones keep using
`Common/DroneModule`. The reel mask restricts the random color to its clip.
Fish food uses the existing fishing compatibility patch.

The map drawing scale is 0.75. The reciprocal icon scale keeps the full size
in bill menus, storage and trade.

To regenerate or check the exports, use Node.js 24 with `sharp` 0.35.6
available to Node. Run from the repository root.

```sh
node Modules/Components/Graphics/Art/Scripts/export.cjs
node Modules/Components/Graphics/Art/Scripts/export.cjs --check
```

The check compares the dimensions and decoded RGBA pixels without writing files.
