"""Compile the editable cooker housings into the textures used by RimWorld."""

import argparse
from pathlib import Path
import xml.etree.ElementTree as ET

import resvg_py


FOOD = Path(__file__).resolve().parents[4]
def owner(name):
    return "Fermentation" if name == "brewer" else "Preparation" if name.startswith("smart_") else "Cooking"
MODELS = ("cooker1", "cooker2", "SpacerCooker", "smart_butcher", "smart_butcher_working", "brewer",
          "smart_prepper", "smart_prepper_working")


def render(source):
    svg = ET.parse(source).getroot()
    if (svg.get("width"), svg.get("height"), svg.get("viewBox")) != ("1254", "1254", "0 0 1254 1254"):
        raise ValueError(f"{source.name}: keep the canvas aligned with CookerGlass")
    ids = set()
    for element in svg.iter():
        name = element.get("id")
        if name is not None:
            if name in ids:
                raise ValueError(f"{source.name}: duplicate id {name}")
            ids.add(name)
        if element.tag.endswith("}image"):
            raise ValueError(f"{source.name}: embedded images are not supported")
    for use in svg.iter("{http://www.w3.org/2000/svg}use"):
        ref = use.get("{http://www.w3.org/1999/xlink}href", use.get("href", ""))
        if not ref.startswith("#") or ref[1:] not in ids:
            raise ValueError(f"{source.name}: unresolved reference {ref}")
    return resvg_py.svg_to_bytes(svg_path=str(source))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true", help="report missing or outdated textures without writing")
    args = parser.parse_args()
    textures = {FOOD / owner(name) / "Graphics/Textures" / f"{name}.png": render(FOOD / owner(name) / "Graphics/Art/Sources" / f"{name}.svg") for name in MODELS}
    outdated = False
    for target, data in textures.items():
        if target.is_file() and target.read_bytes() == data:
            print(f"OK {target.name}")
        elif args.check:
            print(f"Outdated or missing: {target.name}")
            outdated = True
        else:
            target.parent.mkdir(parents=True, exist_ok=True)
            target.write_bytes(data)
            print(f"Exported {target.name}")
    return int(outdated)


if __name__ == "__main__":
    raise SystemExit(main())
