# Mine shaft artwork

Each SVG contains one complete view. The `stone` group receives the construction material tint. The `fixed` group covers the timber, lanterns, track and tunnel. Keep these two group IDs and their painting order when editing the artwork. The exporter derives each red-channel mask from the same paths.

The direction suffix follows the building rotation. The interaction cell sits one cell behind that direction. RimWorld uses the north texture for the construction button.

| Rotation | Approach | Texture size |
| --- | --- | --- |
| North | South, front | 448 × 192 |
| South | North, overhead | 448 × 192 |
| East | West, left edge | 192 × 448 |
| West | East, right edge | 192 × 448 |

To rebuild the PNGs in `Textures/Industry`, use Node.js 24 with `sharp` 0.35.6 available to Node. Run these commands from the repository root.

```shell
node Modules/Mining/MineShaft/Graphics/Art/Scripts/export.cjs
node Modules/Mining/MineShaft/Graphics/Art/Scripts/export.cjs --check
```

The check compares decoded RGBA values. To export standalone vector masks as well, append `--svg-masks=path/to/folder` to the first command.
