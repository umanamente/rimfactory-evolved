# Cultivators and sprinklers

Each `Cultivator*.svg` is a standalone drawing. The game uses the corresponding PNG in `Textures/Farm` for the map and the construction menu. The dropdown uses `Placed`. Keep the status lights visible above the button captions when changing icon scale or offset.

With Node.js 24 and `sharp` 0.35.5 available to Node, run from the repository root.

```sh
node Modules/Agriculture/Cultivation/Graphics/Art/Scripts/export-cultivators.cjs
node Modules/Agriculture/Cultivation/Graphics/Art/Scripts/export-cultivators.cjs --check
```

The exporter rasterizes at four times the target resolution. The check compares dimensions and decoded RGBA pixels without writing files.

| Drawing | Model | Canvas |
| --- | --- | --- |
| Cultivator, CultivatorII, CultivatorIII | Drone Mk.I, Mk.II and Mk.III | 300 × 300 |
| CultivatorWithSunLamp | Drone Mk.II with sun lamp | 350 × 350 |
| Cultivator2, CultivatorB18, CultivatorXL | Nano, nano with sun lamp and nano Mk.II | 300 × 300 |
| CultivatorTools_Sprinkler, CultivatorTools_SprinklerSpacer | Sprinklers Mk.I and Mk.II | 320 × 320 |

## Drone artwork coordinates

The dock shader samples the closed artwork twice to move the doors. In local dock coordinates, the opening spans x = 25…275 and y = 50…238, with a corner radius of 33. The central seam is at x = 150. Each half travels 45 units. The sun lamp translates this same drawing 25 units right on the larger canvas, leaving 50 units below for the lamp.

Keep the five Mk.III indicator slots on the right door. The other three models have one or two fixed slots on the bottom sill. The shader lights them as drones return. The nano covers are static.
