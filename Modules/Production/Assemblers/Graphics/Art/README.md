# Assemblers and portable recipe database

The seven housing SVGs use a 240 × 240 view box. The four assemblers occupy three cells per side. The portable case occupies one. RimWorld mirrors the east view for west. The display uses separate coordinates for each orientation to keep recipe icons upright.

| Housing | Display during work | Lower panel |
| --- | --- | --- |
| `smart_assembler` | Current product and order progress | Fixed manipulator |
| `correcting_assembler` | Current product and order progress | Eight learning steps, with gold nodes at 87.5% and 100% |
| `T4_assembler_I` | Current product and order progress | Eight learning steps, with a gold sweep at 100% |
| `T4_assembler_II` | Current product and order progress | Arrows at 3×, 6×, 10×, 15× and 20× effective speed |
| `DISK_HARDWARE4` | Recipe being copied and copy progress | The catalog appears while idle if recipes are stored |

Learning refers to proficiency for the active recipe. The game rolls each product's quality separately. The speed display includes the power setting. The assembly screen holds a completed order for up to 60 ticks, until another order starts or the machine loses power.

## Export

Export each SVG to a transparent PNG at the width and height specified by the SVG. Keep the stem and capitalization. The housings go in `Textures/SAL3`. Files in `Signals` go in `Textures/SAL3/Displays`. The original exports use Sharp 0.35.6 at the default SVG density.

The signal art covers the rectangle (20, 119, 200, 94) in the housing view box. Each numbered image contains all lit elements for that step. `Crystal8` places the fully lit blue and gold states side by side. The shader moves the boundary between them from left to right over 42 game ticks. Leave the transparent margins intact so the lamps align with the housing.

The five construction icons have their own larger symbols. Check the main build button and the expanded dropdown after changing a housing or symbol.
