"""Compile drill artwork with resvg-py. Run with --check to verify the shipped PNGs."""
import argparse
import math
import struct
from copy import deepcopy
from pathlib import Path
from xml.etree import ElementTree as ET

from resvg_py import svg_to_bytes

ROOT = Path(__file__).resolve().parent.parent / "Sources"
DESTINATIONS = {
    "Drill": "../../Textures/Drill.png",
    "DeepQuarry": "../../../../DeepQuarry/Graphics/Textures/DeepQuarry.png",
    "DrillT32": "../../Textures/DrillT32.png",
    "DrillT3": "../../Textures/DrillT3.png",
    "Drills/AugerMkILights": "../../Textures/AugerMkILights.png",
    "Drills/AugerMkIPreview": "../../Textures/AugerMkIPreview.png",
    "Drills/AugerMkIIcon": "../../Textures/AugerMkIIcon.png",
    "Drills/PulseMkILights": "../../Textures/PulseMkILights.png",
    "Drills/PulseMkIPreview": "../../Textures/PulseMkIPreview.png",
    "Drills/PulseMkIIcon": "../../Textures/PulseMkIIcon.png",
    "Drills/PulseMkITool": "../../Textures/PulseMkITool.png",
    "Drills/PulseMkIILights": "../../Textures/PulseMkIILights.png",
    "Drills/PulseMkIIPreview": "../../Textures/PulseMkIIPreview.png",
    "Drills/PulseMkIIIcon": "../../Textures/PulseMkIIIcon.png",
    "Drills/PulseMkIITool": "../../Textures/PulseMkIITool.png",
    "Drills/PlasmaLights": "../../Textures/PlasmaLights.png",
    "Drills/PlasmaPreview": "../../Textures/PlasmaPreview.png",
    "Drills/PlasmaIcon": "../../Textures/PlasmaIcon.png",
}
SVG = "http://www.w3.org/2000/svg"
ET.register_namespace("", SVG)
ET.register_namespace("inkscape", "http://www.inkscape.org/namespaces/inkscape")
# Housing name, atlas size, scale and patch centres in document order.
MODELS = {
    "AugerMkI": ("Drill", 384, 192, .5, [(52, 50), (52, 144), (244, 108)]),
    "PulseMkI": ("DeepQuarry", 384, 192, .5, [(52, 50), (52, 144), (244, 98)]),
    "PulseMkII": ("DrillT32", 384, 256, .375, [
        (48, 51), (138, 51), (208, 51), (258, 51), (324, 51), (115, 174)]),
    "Plasma": ("DrillT3", 480, 296, .5, [
        (64, 96), (192, 96), (326, 40), (327, 121), (305, 202), (40, 239),
        (112, 238), (166, 238), (297, 263), (215, 238), (409, 263), (415, 202)]),
}
# Sprite, aperture origin and height, and top of the tool in the build preview.
TOOLS = {"PulseMkI": ("Punch", 563, 808, 256, 677),
         "PulseMkII": ("Hammer", 515, 528, 512, 365)}


def tag(name):
    return f"{{{SVG}}}{name}"


def render(doc, **size):
    return svg_to_bytes(svg_string=ET.tostring(doc, encoding="unicode"),
                        skip_system_fonts=True, **size)


def lights(name, width, height, scale, cells):
    overlay = ET.parse(ROOT / f"{name}-On.svg").getroot()
    atlas = ET.Element(tag("svg"), width=str(width), height=str(height),
                       viewBox=f"0 0 {width} {height}",
                       **{"stroke-linecap": "round", "stroke-linejoin": "round"})
    atlas.append(overlay.find(tag("defs")))
    for layer, (u, v) in zip(overlay.findall(tag("g")), cells, strict=True):
        ellipse = layer.find(tag("ellipse"))
        x, y, rx, ry = (float(ellipse.get(k)) for k in ("cx", "cy", "rx", "ry"))
        assert rx * scale + 5 <= min(u, width - u) and v - ry * scale >= 5
        assert v + min(ry, 1254 - y) * scale <= height
        transform = f"translate({u} {v}) scale({scale}) translate({-x} {-y})"
        ET.SubElement(atlas, tag("g"), transform=transform).append(layer)
    return render(atlas)


def aperture(doc, housing, x, y, width, height, left, upper):
    """Place the same fixed aperture in the texture strip or the full housing."""
    rect = dict(x=str(left), y=str(upper), width=str(width), height=str(height))
    mask = ET.SubElement(doc.find(tag("defs")), tag("mask"), id="aperture",
                         maskUnits="userSpaceOnUse", **rect)
    ET.SubElement(mask, tag("rect"), fill="white", **rect)
    layer = ET.SubElement(mask, tag("g"), fill="black", stroke="black",
                          transform=f"translate({left-x} {upper-y})")
    for part in ("guide-occluder", "rim-occluder"):
        parent = housing.find(f".//*[@id='{part}']/..")
        path = parent.find(f"./*[@id='{part}']")
        assert "transform" not in parent.attrib and "transform" not in path.attrib
        stroke = path.get("stroke-width", parent.get("stroke-width"))
        ET.SubElement(layer, tag("path"), {"d": path.get("d"), "stroke-width": stroke})
    return rect


def tool_strip(name, housing):
    kind, x, y, height, _ = TOOLS[name]
    strip = ET.parse(ROOT / f"{name}-{kind}.svg").getroot()
    width, top = int(strip.get("width")), int(strip.get("height"))
    strip.set("height", str(top + height))
    strip.set("viewBox", f"0 0 {width} {top + height}")
    rect = aperture(strip, housing, x, y, width, height, 0, top)
    ET.SubElement(strip, tag("rect"), mask="url(#aperture)", fill="#777784", **rect)
    return render(strip)


def add_pulse(name, housing):
    kind, x, y, height, top = TOOLS[name]
    tool = ET.parse(ROOT / f"{name}-{kind}.svg").getroot()
    aperture(housing, housing, x, y, int(tool.get("width")), height, x, y)
    tool.set("x", str(x))
    tool.set("y", str(top))
    # The map shader brightens the winding on contact.
    if name == "PulseMkII":
        for band in tool.findall(".//*[@fill='url(#violet)']"):
            band.set("fill", "url(#neon)")
    ET.SubElement(housing, tag("g"), mask="url(#aperture)").append(tool)


def add_auger(housing):
    # Project the shared mesh at a fixed angle using the map shader's camera.
    data = (ROOT.parents[1] / "Models/AugerMkI.mesh").read_bytes()
    count, indices = struct.unpack_from("<II", data)
    assert count == 320 and indices == 304 * 3
    vertices = []
    angle = -math.tau * .45128
    a, b = math.cos(angle), math.sin(angle)
    s, c = .405, math.sqrt(1 - .405**2)
    for x, y, z, nx, ny, nz, material in struct.iter_unpack("<7f", data[8:8 + count * 28]):
        x, y = a*x - b*y, b*x + a*y
        nx, ny = a*nx - b*ny, b*nx + a*ny
        light = max(0, (-.63*nx - .68*ny + nz) / 1.36)
        base = (.43, .78, 1.06, .46, .33, .27, .68, .62, .48)[int(material)]
        vertices.append((f"{(.5+x)*1254:.2f},{(.556-s*y-c*z)*1254:.2f}",
                         -c*y + s*z, base * (.48 + .62*light)))
    clip = ET.SubElement(housing.find(tag("defs")), tag("clipPath"), id="augerWindow")
    ET.SubElement(clip, tag("path"), d="M450 660H804V1125L643 1171L534 1151L450 1108Z")
    group = ET.SubElement(housing, tag("g"), {"clip-path": "url(#augerWindow)"})
    triangles = [[vertices[i] for i in tri] for tri in struct.iter_unpack("<3H", data[8 + count * 28:])]
    for tri in sorted(triangles, key=lambda t: sum(v[1] for v in t)):
        value = min(240, round(85 * sum(v[2] for v in tri)))
        color = f"rgb({value},{value},{value+9})"
        ET.SubElement(group, tag("polygon"), points=" ".join(v[0] for v in tri),
                      fill=color, stroke=color, **{"stroke-width": "2"})


def preview(name, housing):
    # Bake one lit frame for the UI. Keep the map layers independent.
    overlay = ET.parse(ROOT / f"{name}-On.svg").getroot()
    # Widen the small indicator halos so they survive downsampling on the button.
    for layer in overlay.findall(tag("g")):
        lamp = layer.find(tag("ellipse"))
        if layer.get("id") == "downhole":
            lamp.set("cy", str(float(lamp.get("cy")) - 36))
            lamp.set("rx", str(float(lamp.get("rx")) * 1.2))
        elif max(float(lamp.get(axis)) for axis in ("rx", "ry")) <= 105:
            for axis in ("rx", "ry"):
                lamp.set(axis, str(float(lamp.get(axis)) * 1.45))
    housing.extend(overlay)
    if name in TOOLS:
        add_pulse(name, housing)
    elif name == "AugerMkI":
        add_auger(housing)
    elif name == "Plasma":
        housing.extend(ET.parse(ROOT / "Plasma-Arc.svg").getroot())
    # Reflect the light at the bottom of the shaft onto the tool tip.
    contact = overlay.find("./*[@id='downhole']")
    if contact is not None:
        bounce = ET.SubElement(housing, tag("g"), {"clip-path": contact.get("clip-path"), "opacity": ".42"})
        bounce.append(deepcopy(contact.find(tag("ellipse"))))
    return render(housing, width=192, height=192)


def textures():
    for name, (path, *layout) in MODELS.items():
        body = (ROOT / f"{name}.svg").read_text(encoding="utf-8-sig")
        housing = ET.fromstring(body)
        assert housing.get("viewBox") == "0 0 1254 1254"
        yield path, svg_to_bytes(svg_string=body, skip_system_fonts=True)
        yield f"Drills/{name}Lights", lights(name, *layout)
        if name in TOOLS:
            yield f"Drills/{name}Tool", tool_strip(name, housing)
        yield f"Drills/{name}Preview", preview(name, housing)
        icon = (ROOT / f"{name}-Icon.svg").read_text(encoding="utf-8-sig")
        yield f"Drills/{name}Icon", svg_to_bytes(svg_string=icon, skip_system_fonts=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true")
    args = parser.parse_args()
    for stem, content in textures():
        target = Path(__file__).resolve().parent / DESTINATIONS[stem]
        if args.check:
            if not target.exists() or target.read_bytes() != content:
                raise SystemExit(f"Out of date: {target}")
        else:
            target.parent.mkdir(exist_ok=True)
            target.write_bytes(content)
        print(stem, len(content))
