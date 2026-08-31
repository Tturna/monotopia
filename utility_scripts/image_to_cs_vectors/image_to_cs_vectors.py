#!/usr/bin/env python3
"""Generate C# Vector2I array fields from a color-coded tile map image. This script is AI generated."""

from __future__ import annotations

import argparse
import sys
from collections import defaultdict
from pathlib import Path
from typing import Iterable

from PIL import Image, UnidentifiedImageError


IMAGE_WIDTH = 40
IMAGE_HEIGHT = 40
BACKGROUND_COLOR = (0, 0, 0)

# Add future tile colors here. Keys are exact RGB tuples and values are C# field names.
COLOR_TO_ARRAY_NAME: dict[tuple[int, int, int], str] = {
    (255, 255, 255): "residentialTilePositions",
    (0, 255, 0): "openRealEstateTilePositions",
}


def format_color(color: tuple[int, int, int]) -> str:
    return f"RGB({color[0]}, {color[1]}, {color[2]})"


def format_array(array_name: str, positions: Iterable[tuple[int, int]]) -> str:
    lines = [f"private static readonly Vector2I[] {array_name} =", "{"]
    lines.extend(f"    new Vector2I({x}, {y})," for x, y in positions)
    lines.extend(["};", ""])
    return "\n".join(lines)


def generate_source(image_path: Path) -> tuple[str, list[str]]:
    try:
        with Image.open(image_path) as image:
            if image.size != (IMAGE_WIDTH, IMAGE_HEIGHT):
                raise ValueError(
                    f"Image must be exactly {IMAGE_WIDTH}x{IMAGE_HEIGHT}; "
                    f"received {image.width}x{image.height}."
                )

            rgb_image = image.convert("RGB")
            positions_by_color: dict[tuple[int, int, int], list[tuple[int, int]]] = defaultdict(list)
            unknown_colors: list[tuple[int, int, tuple[int, int, int]]] = []

            for y in range(IMAGE_HEIGHT):
                for x in range(IMAGE_WIDTH):
                    color = rgb_image.getpixel((x, y))
                    if color == BACKGROUND_COLOR:
                        continue
                    if color not in COLOR_TO_ARRAY_NAME:
                        unknown_colors.append((x, y, color))
                    else:
                        positions_by_color[color].append((x, y))

    except FileNotFoundError as error:
        raise ValueError(f"Input image does not exist: {image_path}") from error
    except (UnidentifiedImageError, OSError) as error:
        raise ValueError(f"Could not read image '{image_path}': {error}") from error

    if unknown_colors:
        x, y, color = unknown_colors[0]
        raise ValueError(
            f"Unsupported pixel color at ({x}, {y}): {format_color(color)}. "
            "Only configured colors and RGB(0, 0, 0) are allowed."
        )

    warnings: list[str] = []
    output: list[str] = []
    for color, array_name in COLOR_TO_ARRAY_NAME.items():
        positions = positions_by_color[color]
        if not positions:
            warnings.append(
                f"Warning: {format_color(color)} did not occur in the image; "
                f"emitted an empty {array_name} array."
            )
        output.append(format_array(array_name, positions))

    return "\n".join(output), warnings


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(
        description="Generate C# Vector2I array fields from a 40x40 color-coded image."
    )
    parser.add_argument("image", type=Path, help="Path to a PNG or JPEG image")
    return parser.parse_args()


def main() -> int:
    args = parse_args()
    try:
        source, warnings = generate_source(args.image)
    except ValueError as error:
        print(f"Error: {error}", file=sys.stderr)
        return 1

    for warning in warnings:
        print(warning, file=sys.stderr)
    print(source)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
