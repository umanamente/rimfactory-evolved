# Field Case battery artwork

The SVG files are the editable sources for the 4k, 16k, 64k, and 256k batteries. On rotatable models, `_north` is the horizontal sprite and `_east` is the upright sprite. The matching game textures and masks live in `1.7/Textures/Industry/Battery/FieldCase`.

To regenerate the PNG files from the repository root, install `resvg-py` 0.5.0 in the Python environment used for export.

```shell
python -m pip install resvg-py==0.5.0
python Modules/Power/Batteries/Graphics/Art/Scripts/export.py
```

The exporter uses `meter-mask-bounds` to crop the `charge-meter-segments` group into the meter mask. A hidden `damage` group supplies the damaged sprite on models that can break down. Keep the meter bounds and readout area aligned with their layout in `CompFieldCaseBattery.cs` when editing the artwork.
