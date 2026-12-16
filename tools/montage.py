"""Une varias capturas en una sola imagen para revisarlas de un vistazo.

Uso:  python tools/montage.py <salida.png> <captura1.png> [captura2.png ...]
"""
import sys

from PIL import Image

TILE_WIDTH = 500
GAP = 16


def main():
    out, paths = sys.argv[1], sys.argv[2:]
    tiles = []
    for path in paths:
        image = Image.open(path).convert("RGB")
        height = round(image.height * TILE_WIDTH / image.width)
        tiles.append(image.resize((TILE_WIDTH, height), Image.LANCZOS))
    width = len(tiles) * TILE_WIDTH + (len(tiles) + 1) * GAP
    height = max(t.height for t in tiles) + 2 * GAP
    sheet = Image.new("RGB", (width, height), (200, 200, 205))
    for i, tile in enumerate(tiles):
        sheet.paste(tile, (GAP + i * (TILE_WIDTH + GAP), GAP))
    sheet.save(out)
    print(out)


if __name__ == "__main__":
    main()
