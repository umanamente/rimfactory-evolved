"""Export the battery sprites and their aligned meter masks with resvg-py."""

from pathlib import Path
import xml.etree.ElementTree as etree

import resvg_py


def export(source, output):
    output.mkdir(parents=True, exist_ok=True)
    name, separator, direction = source.stem.partition("_")
    suffix = separator + direction
    (output / f"{source.stem}.png").write_bytes(resvg_py.svg_to_bytes(svg_path=str(source)))
    svg = etree.parse(source).getroot()
    svg_namespace = "{http://www.w3.org/2000/svg}"
    damage = svg.find(f"{svg_namespace}g[@id='damage']")
    if damage is not None:
        damage.attrib.pop("display", None)
        raster = resvg_py.svg_to_bytes(svg_string=etree.tostring(svg, encoding="unicode"))
        (output / f"{name}_Broken{suffix}.png").write_bytes(raster)

    for child in list(svg):
        if child.tag != svg_namespace + "defs":
            svg.remove(child)
    window = svg.find(f".//{svg_namespace}rect[@id='meter-mask-bounds']")
    if window is None:
        raise ValueError(f"{source.name} needs a meter-mask-bounds rectangle")
    x, y, width, height = (window.attrib[key] for key in ("x", "y", "width", "height"))
    svg.set("viewBox", f"{x} {y} {width} {height}")
    svg.set("width", width)
    svg.set("height", height)
    etree.SubElement(svg, svg_namespace + "use", href="#charge-meter-segments", fill="white")
    mask = etree.tostring(svg, encoding="unicode")
    (output / f"{name}_Meter{suffix}.png").write_bytes(resvg_py.svg_to_bytes(svg_string=mask))


if __name__ == "__main__":
    art = Path(__file__).resolve().parent.parent / "Sources"
    output = art.parents[1] / "Textures"
    for source in sorted(art.glob("Battery*.svg")):
        export(source, output)
