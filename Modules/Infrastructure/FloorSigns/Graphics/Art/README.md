# Floor signs

The Evolved signs were drawn with the 21 Project RimFactory Revived signs
as visual references. See the [floor sign credits](../../../../../CREDITS.md#floor-signs)
and [third-party license notices](../../../../../THIRD_PARTY_NOTICES.md#floor-sign-references)
for the original artwork and its sources.

Each SVG covers one rotatable map cell. Its 128 × 128 transparent PNG in
`Textures/Misc` also supplies the build button and dropdown icon. Keep the
filename and case aligned with the `texPath` in
[Lighting_FloorLamp.xml](../../Data/Defs/ThingDefs_Buildings/Lighting_FloorLamp.xml).

The shared `uiIconScale` and `uiIconOffset` leave room for multi-line labels on
the main button. The `Placed` icon source uses the sign texture for each menu
entry. Keep both settings separate from the map drawing size.

Run from the repository root to export the textures and check them.

```shell
python -m pip install resvg-py==0.5.0
python Modules/Infrastructure/FloorSigns/Graphics/Art/Scripts/export.py
python Modules/Infrastructure/FloorSigns/Graphics/Art/Scripts/export.py --check
```

The check compares the PNG bytes without writing files. Keep each SVG and its
matching export together. Check small icons on light and dark floors and in
the expanded Industrial menu at normal UI scale.
