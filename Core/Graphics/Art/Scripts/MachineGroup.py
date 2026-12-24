"""Render the machine group command icon with Pillow."""

from pathlib import Path

from PIL import Image, ImageDraw


SCALE = 8
INK = "#0b1319"
STEEL = "#e6e7db"
BLUE = "#71d6ee"
SLOT = "#40535d"


def scaled(values):
    return tuple(round(value * SCALE) for value in values)


def draw_link(draw, points, color, width):
    points = [scaled(point) for point in points]
    width = round(width * SCALE)
    draw.line(points, fill=color, width=width, joint="curve")
    radius = width / 2
    for x, y in points:
        draw.ellipse((x - radius, y - radius, x + radius, y + radius), fill=color)


def draw_machine(draw, x, y):
    draw.rounded_rectangle(scaled((x - 10, y - 9.5, x + 10, y + 9.5)),
                           round(2.8 * SCALE), STEEL, INK, round(1.8 * SCALE))
    draw.rounded_rectangle(scaled((x - 6, y - 19 * .23, x + 6, y + 19 * .12)),
                           round(1.25 * SCALE), SLOT)


def render():
    canvas = Image.new("RGBA", (64 * SCALE, 64 * SCALE))
    draw = ImageDraw.Draw(canvas)
    links = [((32, 22), (32, 32)), ((14, 39), (14, 32), (50, 32), (50, 39))]
    for color, width in [(INK, 6.4), (BLUE, 3.3)]:
        for points in links:
            draw_link(draw, points, color, width)
    for x, y in [(32, 13.5), (14, 48.5), (50, 48.5)]:
        draw_machine(draw, x, y)
    return canvas.resize((256, 256), Image.Resampling.LANCZOS)


if __name__ == "__main__":
    root = Path(__file__).resolve().parents[2]
    render().save(root / "Textures/MachineGroup.png")
