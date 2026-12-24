# Drill artwork

Run the exporter from the repository root. The game reads the PNGs under `Textures/Industry`. Rebuild the mod after changing the embedded mesh.

```shell
python -m pip install resvg-py==0.5.0
python Modules/Mining/Drills/Graphics/Art/Scripts/export.py
python Modules/Mining/Drills/Graphics/Art/Scripts/export.py --check
```

| Model | Base texture | Footprint | Tool |
| --- | --- | --- | --- |
| [Auger Mk.I](Sources/AugerMkI.svg) | Drill | 2 × 2 | [Auger mesh](../Models/AugerMkI.mesh) |
| [Pulse Mk.I](Sources/PulseMkI.svg) | DeepQuarry | 2 × 2 | [Chisel](Sources/PulseMkI-Punch.svg) |
| [Pulse Mk.II](Sources/PulseMkII.svg) | DrillT32 | 3 × 3 | [Hammer](Sources/PulseMkII-Hammer.svg) |
| [Plasma](Sources/Plasma.svg) | DrillT3 | 3 × 3 | Procedural plasma |

Each 1254 × 1254 SVG contains the fixed housing. The corresponding `-On.svg` contains only the light patches. Each patch starts with an ellipse defining its bounds. Keep the layer order, ellipse bounds and atlas coordinates in sync with the corresponding `RFE_Drill*Lights.vert.glsl` shader. The emitter is part of the plasma housing.

The exporter stacks each moving pulse tool above its aperture mask. The mask comes from the `guide-occluder` and `rim-occluder` paths in the housing. Keep the tool windows in the exporter aligned with the pulse vertex shaders.

The build button uses a 192 × 192 static preview. The exporter combines the housing and lights with a projection of the auger mesh, a masked pulse tool or a [plasma arc](Sources/Plasma-Arc.svg). Each definition points to its `Preview.png` through `uiIconPath`.

The dropdown uses dedicated pictograms. Edit the corresponding `-Icon.svg` to change the [auger](Sources/AugerMkI-Icon.svg), [chisel](Sources/PulseMkI-Icon.svg), [hammer](Sources/PulseMkII-Icon.svg) or [plasma emitter](Sources/Plasma-Icon.svg). The menu patch replaces only the four drill previews in the expanded list. Check readability at 23 pixels in the dropdown.

The little-endian mesh starts with two unsigned 32-bit counts for vertices and indices. Each of the 320 vertices contains seven 32-bit floats for position, normal and material index. The 912 unsigned 16-bit indices form 304 triangles. The game loads the mesh once from the assembly resource `RFE.AugerMkI.mesh`.
