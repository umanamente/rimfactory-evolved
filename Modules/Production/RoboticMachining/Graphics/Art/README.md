# Robotic machining table

Edit the shared deck, glass, wrench and scanner in the `defs` section of
`TableRobotics.svg`. Each direction has a separate group for the visible cabinet
face. Keep the group origins aligned with the rectangles in `export.cjs`.
The recessed edge faces the operator. The table occupies three cells and the
interaction cell is beside the middle one. The 3.5 × 1.5 draw size includes
padding at 128 units per cell.

| Rotation | Operator | PNG dimensions |
| --- | --- | --- |
| North | South | 448 × 192 |
| East | West | 192 × 448 |
| South | North | 448 × 192 |
| West | East | 192 × 448 |

`TableRoboticsIcon.svg` simplifies the working view for the construction button.
Its 224 × 96 canvas has the same proportions as the north texture.

## Display

The base artwork shows the powered-down glass. During work,
`CompMachiningDisplay` adds a 185 × 74 plane centred at (217.5, 87) relative
to the north drawing. The deck rotates around (224, 91). If the scanner moves,
adjust the cutout in `Shaders/Map/RFE_MachiningDisplay.frag.glsl` to match.
The shader uses game time for one round trip every 216 ticks.

For a fixed product, the display looks up `Textures/Common/TablePart_<defName>.png`.
The export uses the same source illustrations in `Modules/Components/Graphics/Art/Sources/inserts` as
the boxed items. It removes the packing liner and adds a light rim for the
display only. To add a new insert, extend the `parts` map in `export.cjs`.
Check the resulting alpha channel, particularly for white parts and openings.

A missing display texture falls back to the product icon and then the recipe
icon. Recipes with no single product may specify an icon thing or an icon path.
The screen stays dark without an icon or an active job.

## Export

Run from the repository root with Node.js 24 and `sharp` 0.35.5 available to
Node. The first command writes four views and the construction icon to the
RoboticMachining module's Graphics/Textures directory, and nine display
textures to Modules/Components/Graphics/Textures. The packaged destinations
are all under Textures/Common. The second command checks the dimensions and
decoded RGBA pixels without writing files.

```sh
node Modules/Production/RoboticMachining/Graphics/Art/Scripts/export.cjs
node Modules/Production/RoboticMachining/Graphics/Art/Scripts/export.cjs --check
```
