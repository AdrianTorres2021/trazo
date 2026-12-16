"""Dibuja el icono provisional de TRAZO (PNG de 1024 px).

Uso:  python tools/generate_icon.py <archivo_de_salida.png>

Hoja cuadriculada, un laberinto pequeno, el trazo y el lapiz naranja. Requiere Pillow.
"""
import math
import sys

from PIL import Image, ImageDraw

SIZE = 1024
SS = 3  # supermuestreo para suavizar bordes
S = SIZE * SS

PAPER = (251, 243, 228)
GRID = (226, 208, 182)
INK = (35, 31, 28)
GRAPHITE = (110, 104, 98)
ORANGE = (221, 107, 44)
ORANGE_DARK = (185, 83, 27)
ORANGE_LIGHT = (242, 164, 110)
WOOD = (244, 221, 184)


def line(draw, points, color, width):
    width = int(width)
    draw.line(points, fill=color, width=width, joint="curve")
    r = width / 2
    for x, y in points:
        draw.ellipse((x - r, y - r, x + r, y + r), fill=color)


def pencil(draw, tip, heading_deg, length, width):
    a = math.radians(heading_deg)
    u = (math.cos(a), math.sin(a))
    v = (-u[1], u[0])

    def p(t, s):
        return (tip[0] - u[0] * t * length + v[0] * s * width / 2,
                tip[1] - u[1] * t * length + v[1] * s * width / 2)

    cone, band = 0.27, 0.86
    outline = width * 0.13
    draw.polygon([p(0, 0), p(cone, 1), p(cone, -1)], fill=WOOD)
    draw.polygon([p(0, 0), p(cone * 0.42, 0.42), p(cone * 0.42, -0.42)], fill=INK)
    draw.polygon([p(cone, 1), p(band, 1), p(band, -1), p(cone, -1)], fill=ORANGE)
    line(draw, [p(cone + 0.07, -0.3), p(band - 0.07, -0.3)], ORANGE_LIGHT, width * 0.16)
    draw.polygon([p(band, 1), p(1, 1), p(1, -1), p(band, -1)], fill=ORANGE_DARK)
    line(draw, [p(0, 0), p(cone, 1), p(1, 1), p(1, -1), p(cone, -1), p(0, 0)], INK, outline)
    line(draw, [p(cone, 1), p(cone, -1)], INK, outline)
    line(draw, [p(band, 1), p(band, -1)], INK, outline)


def main():
    out = sys.argv[1]
    image = Image.new("RGB", (S, S), PAPER)
    draw = ImageDraw.Draw(image)

    step = S / 16
    for i in range(1, 16):
        draw.line([(i * step, 0), (i * step, S)], fill=GRID, width=SS * 2)
        draw.line([(0, i * step), (S, i * step)], fill=GRID, width=SS * 2)

    # Laberinto de 4 x 4 dentro de la zona segura del icono adaptable.
    side = S * 0.50
    cell = side / 4
    ox, oy = (S - side) / 2 - S * 0.03, (S - side) / 2 + S * 0.05

    def g(x, y):
        return (ox + x * cell, oy + y * cell)

    wall = cell * 0.13
    walls = [
        [g(2, 0), g(0, 0), g(0, 4), g(1, 4)],
        [g(2, 4), g(4, 4), g(4, 0), g(3, 0)],
        [g(0, 1), g(1, 1)], [g(2, 1), g(3, 1)], [g(2, 1), g(2, 2)],
        [g(1, 2), g(2, 2)], [g(1, 2), g(1, 3)], [g(3, 2), g(4, 2)],
        [g(2, 3), g(3, 3)], [g(3, 3), g(3, 4)],
    ]
    for points in walls:
        line(draw, points, INK, wall)

    # Trazo desde la entrada y lapiz en su extremo.
    trace = [g(2.5, -0.1), g(2.5, 0.5), g(1.5, 0.5), g(1.5, 1.5), g(0.5, 1.5), g(0.5, 2.5)]
    line(draw, trace, GRAPHITE, cell * 0.085)
    pencil(draw, g(0.5, 2.5), 122, cell * 2.9, cell * 0.62)

    # Chispas junto a la salida.
    ex, ey = g(1.5, 4)
    for angle in (58, 90, 122):
        a = math.radians(angle)
        line(draw, [(ex + math.cos(a) * cell * 0.3, ey + math.sin(a) * cell * 0.3),
                    (ex + math.cos(a) * cell * 0.72, ey + math.sin(a) * cell * 0.72)], ORANGE, cell * 0.1)

    image.resize((SIZE, SIZE), Image.LANCZOS).save(out)
    print(out)


if __name__ == "__main__":
    main()
