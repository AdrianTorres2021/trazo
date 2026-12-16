"""Dibuja el grafico de funciones de TRAZO para Google Play (PNG de 1024 x 500).

Uso:  python tools/generate_feature.py <archivo_de_salida.png>

Mismo estilo que el icono: hoja cuadriculada, laberinto, trazo y lapiz. Requiere Pillow.
"""
import math
import os
import sys

from PIL import Image, ImageDraw, ImageFont

from generate_icon import GRAPHITE, GRID, INK, ORANGE, PAPER, line, pencil

W, H = 1024, 500
SS = 3
FONTS = os.path.join(os.path.dirname(__file__), "..", "Trazo", "Assets", "Trazo", "Fonts")


def font(name, size):
    return ImageFont.truetype(os.path.join(FONTS, name), int(size * SS))


def main():
    out = sys.argv[1]
    image = Image.new("RGB", (W * SS, H * SS), PAPER)
    draw = ImageDraw.Draw(image)

    step = 40 * SS
    for x in range(step, W * SS, step):
        draw.line([(x, 0), (x, H * SS)], fill=GRID, width=SS)
    for y in range(step // 2, H * SS, step):
        draw.line([(0, y), (W * SS, y)], fill=GRID, width=SS)

    # Laberinto de 4 x 4 a la derecha, el mismo del icono.
    cell = 82 * SS
    ox, oy = 618 * SS, 78 * SS

    def g(x, y):
        return (ox + x * cell, oy + y * cell)

    walls = [
        [g(2, 0), g(0, 0), g(0, 4), g(1, 4)],
        [g(2, 4), g(4, 4), g(4, 0), g(3, 0)],
        [g(0, 1), g(1, 1)], [g(2, 1), g(3, 1)], [g(2, 1), g(2, 2)],
        [g(1, 2), g(2, 2)], [g(1, 2), g(1, 3)], [g(3, 2), g(4, 2)],
        [g(2, 3), g(3, 3)], [g(3, 3), g(3, 4)],
    ]
    for points in walls:
        line(draw, points, INK, cell * 0.13)

    trace = [g(2.5, -0.45), g(2.5, 0.5), g(1.5, 0.5), g(1.5, 1.5), g(0.5, 1.5), g(0.5, 2.5)]
    line(draw, trace, GRAPHITE, cell * 0.085)
    pencil(draw, g(0.5, 2.5), 122, cell * 2.6, cell * 0.56)

    ex, ey = g(1.5, 4)
    for angle in (58, 90, 122):
        a = math.radians(angle)
        line(draw, [(ex + math.cos(a) * cell * 0.28, ey + math.sin(a) * cell * 0.28),
                    (ex + math.cos(a) * cell * 0.62, ey + math.sin(a) * cell * 0.62)], ORANGE, cell * 0.1)

    # Nombre y lema a la izquierda.
    title = font("Fredoka-Bold.ttf", 132)
    draw.text((70 * SS, 118 * SS), "TRAZO", font=title, fill=INK)
    left, top, right, bottom = draw.textbbox((70 * SS, 118 * SS), "TRAZO", font=title)

    # Subrayado a mano alzada bajo el nombre.
    y0 = bottom + 20 * SS
    points = [(left + (right - left) * t, y0 + math.sin(t * math.pi) * -9 * SS) for t in
              [i / 24 for i in range(25)]]
    line(draw, points, ORANGE, 7 * SS)

    hand = font("Caveat-Regular.ttf", 50)
    draw.text((left, y0 + 30 * SS), "Encuentra la salida", font=hand, fill=INK)
    draw.text((left, y0 + 84 * SS), "sin cruzar tu trazo.", font=hand, fill=INK)

    image.resize((W, H), Image.LANCZOS).save(out)
    print(out)


if __name__ == "__main__":
    main()
