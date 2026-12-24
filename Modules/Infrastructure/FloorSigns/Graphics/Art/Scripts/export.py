"""Export the floor sign SVGs to the map and Architect textures."""

import argparse
from pathlib import Path
from xml.etree import ElementTree as ET

from resvg_py import svg_to_bytes


GRAPHICS = Path(__file__).resolve().parents[2]
ART = GRAPHICS / "Art/Sources"
ROOT = GRAPHICS.parent
DEFS = ROOT / "Data/Defs/ThingDefs_Buildings/Lighting_FloorLamp.xml"
OUTPUT = GRAPHICS / "Textures"


def render(source):
    svg = ET.parse(source).getroot()
    if (svg.get("width"), svg.get("height"), svg.get("viewBox")) != ("128", "128", "0 0 100 100"):
        raise ValueError(f"Unexpected sign canvas in {source.name}")
    if svg.find(".//{*}image") is not None:
        raise ValueError(f"Use vector shapes in {source.name}")
    return svg_to_bytes(svg_path=str(source), skip_system_fonts=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true", help="verify PNGs without writing files")
    args = parser.parse_args()
    signs = ET.parse(DEFS).findall("ThingDef[@ParentName='PRF_FloorIconBase']")
    paths = {sign.findtext("graphicData/texPath") for sign in signs}
    sources = sorted(ART.glob("*.svg"))
    if len(paths) != len(signs) or paths != {f"Misc/{svg.stem}" for svg in sources}:
        raise ValueError("Every floor sign must have a unique, matching SVG in Graphics/Art/Sources")

    textures = {OUTPUT / f"{svg.stem}.png": render(svg) for svg in sources}
    if not args.check:
        OUTPUT.mkdir(parents=True, exist_ok=True)
    outdated = 0
    for target, data in textures.items():
        if target.is_file() and target.read_bytes() == data:
            continue
        if args.check:
            print(f"Missing or outdated: {target.name}")
            outdated += 1
        else:
            target.write_bytes(data)
            print(f"Exported {target.name}")
    print(f"{len(textures) - outdated}/{len(textures)} floor sign textures up to date")
    return int(outdated != 0)


if __name__ == "__main__":
    raise SystemExit(main())
