<!-- draft {"profile": "gemini", "model": "gemini-3.8-flash", "date": "2026-12-25", "cost": 0.0, "commit": "d3ee73f678"} -->
*A draft of gemini-3.8-flash, 2026-12-25, no charge. It knows the commits up to d3ee73f678.*

## Closed storage in IsoRim

Closed storage no longer shows every stored stack across the map when playing with the IsoRim mod.

*The notes with a line on the left are for developers.*

### Fixed

- **Closed storage** hides its stored items in the IsoRim 3D view.

  > `Patch_IsoRim_StoredItems` adds a prefix on `SectionLayer_ThingsGeneral.TakePrintFrom` with `Priority.First`. It skips items where `ShouldHideItemsAtPos` is true, before IsoRim bakes their 3D models. 5b7ad9d

### For translators

- "Closed storage": Storage buildings such as crates or digital storage units that enclose and normally hide their contents.
- "IsoRim": The name of another mod that renders RimWorld in an isometric 3D view. Do not translate this name.
