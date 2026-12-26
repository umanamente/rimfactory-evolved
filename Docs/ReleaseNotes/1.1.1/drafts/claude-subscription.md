<!-- draft {"profile": "claude-subscription", "model": "claude-opus-5-6", "date": "2026-12-25", "cost": 0.0, "commit": "5b7ad9d31f"} -->
*A draft of claude-opus-5-6, 2026-12-25, no charge. It knows the commits up to 5b7ad9d31f.*

## Stored items stay hidden in IsoRim

If you play with the 3D view of the IsoRim mod, the contents of your crates and storage units no longer appear in a long row across the map.

*The notes with a line on the left are for developers.*

### Fixed

- **Crates, storage units and construction wagons** now hide their contents in IsoRim too.

  > IsoRim bakes item models in its own prefix on `SectionLayer_ThingsGeneral.TakePrintFrom`, before `Patch_Thing_Print` can hide them. `Patch_IsoRim_StoredItems` now runs first there and skips hidden items. It is applied only with `peren.isorim17` or `zabinga73.isorim3d`. 5b7ad9d

### For translators

- "IsoRim": The name of another mod that shows the map in 3D. Do not translate it.
- "storage units": The large storage buildings of this mod, such as the digital storage unit. Not stockpiles or shelves.
- "construction wagons": Vehicles of this mod that store building materials and drive to the building site. Not caravans or trains.
