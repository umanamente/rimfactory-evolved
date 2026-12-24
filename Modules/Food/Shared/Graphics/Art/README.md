# Cooking and brewing artwork

The SVGs are the editable housings. RimWorld loads their transparent PNG exports from `Textures/SAL3`. The game draws the recipe, blue grid, percentage, steam, flames and oven glow separately.

| Model | Source | Glass center (x, y) | Glass size | Map size |
| --- | --- | --- | --- | --- |
| I · Steamer | [cooker1.svg](../../../Cooking/Graphics/Art/Sources/cooker1.svg) | 620, 654 | 744 × 600 | 2 × 2 |
| II · Gas range | [cooker2.svg](../../../Cooking/Graphics/Art/Sources/cooker2.svg) | 450, 466 | 700 × 672 | 3 × 3 |
| III · Oven | [SpacerCooker.svg](../../../Cooking/Graphics/Art/Sources/SpacerCooker.svg) | 625, 463 | 666 × 518 | 3 × 3 |
| Meat grinder | [smart_butcher.svg](../../../Preparation/Graphics/Art/Sources/smart_butcher.svg) | 603, 462 | 688 × 492 | 2 × 2 |
| Fermenting tank | [brewer.svg](../../../Fermentation/Graphics/Art/Sources/brewer.svg) | 566, 249 | 266 × 216 | 1 × 1 |
| Food processor | [smart_prepper.svg](../../../Preparation/Graphics/Art/Sources/smart_prepper.svg) | 627, 451 | 715 × 636 | 2 × 2 |

The processor uses its idle kettle for both build icons. [The processor shader](../../../Preparation/Graphics/Shaders/Map/RFE_Prepper.frag.glsl) rotates the paddle and stirs the contents under fixed glass. The [animation atlas](../../../Preparation/Graphics/Art/Sources/smart_prepper_working.svg) includes a hop cone for wort. For other recipes the front panel shows up to two distinct ingredient icons from the current order. This keeps packaging out of the kettle. The processor still mixes a plain batch when no usable icon is available.

The steel tank draws at 1.8 × 1.8 cells. The idle housing supplies both build icons. [The fermenter shader](../../../Fermentation/Graphics/Shaders/Map/RFE_Fermenter.frag.glsl) draws the illuminated rim, liquid, foam, bubbles, lamps and outlet. The window shows the current batch or any finished beer waiting for delivery. A green tap indicates queued product. A red tap and red lamp indicate a full buffer. Loss of power extinguishes all lights without emptying the tank.

The meat grinder draws at 2.1 × 2.1 cells. Its idle housing also supplies the build button and dropdown icon. [The animation atlas](../../../Preparation/Graphics/Art/Sources/smart_butcher_working.svg) contains the rotor, meat, diced pieces, reflections, lamp and meter. Keep their coordinates aligned with [the grinder shader](../../../Preparation/Graphics/Shaders/Map/RFE_Grinder.frag.glsl). The drive runs across order boundaries and deferred ingredient searches. Only the meter resets when the next order starts.

Run these commands from the repository root to export and verify the files.

```shell
python -m pip install resvg-py==0.5.0
python Modules/Food/Shared/Graphics/Art/Scripts/export.py
python Modules/Food/Shared/Graphics/Art/Scripts/export.py --check
```

The check compares the exported bytes without writing files. Commit the source and its matching PNG together.

Coordinates are in pixels from the top left of a 1254 × 1254 canvas. Keep the padding and the dark glass behind the overlay. When moving a display, update [CookerGlass.cs](../../../Cooking/Code/CookerGlass.cs) so the recipe travels toward the correct output cell. When moving a vent, burner or oven window, also check [CookerGraphics.cs](../../../Cooking/Code/CookerGraphics.cs) and [the heat shader](../../../Cooking/Graphics/Shaders/Map/RFE_CookerHeat.frag.glsl).
