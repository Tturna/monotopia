# image_to_cs_vectors

`image_to_cs_vectors.py` converts a color-coded 40x40 PNG or JPEG tile map into copy-pasteable C# `Vector2I` array field declarations.

## Setup

The utility requires Python 3 and Pillow:

```bash
python -m pip install Pillow
```

## Usage

```bash
python utility_scripts/image_to_cs_vectors/image_to_cs_vectors.py map.png
```

The C# declarations are written to standard output. They can be redirected to a file:

```bash
python utility_scripts/image_to_cs_vectors/image_to_cs_vectors.py map.png > generated_vectors.cs
```

Warnings and errors are written to standard error so successful output remains copy-pasteable C# source.

## Image format

Images must be exactly 40x40 pixels. Pixel coordinates use the image origin:

- `x` increases from left to right.
- `y` increases from top to bottom.
- The top-left pixel is `(0, 0)`.

PNG is recommended. JPEG compression can alter exact RGB values and cause validation errors.

## Colors

The initial exact RGB mappings are:

| Color | Generated field |
| --- | --- |
| `RGB(0, 0, 0)` | Background; ignored |
| `RGB(255, 255, 255)` | `residentialTilePositions` |
| `RGB(0, 255, 0)` | `openRealEstateTilePositions` |

Every configured non-background color produces an array. If a configured color does not occur, an empty array is emitted and a warning is printed.

Any non-black color that is not configured causes the command to fail.

## Extending the utility

Add an exact RGB tuple and a camelCase C# field name to `COLOR_TO_ARRAY_NAME` in `image_to_cs_vectors.py`:

```python
COLOR_TO_ARRAY_NAME = {
    (255, 255, 255): "residentialTilePositions",
    (0, 255, 0): "openRealEstateTilePositions",
    (255, 0, 0): "factoryTilePositions",
}
```

## Output

The output is intended to be pasted inside a C# class with access to Godot's `Vector2I` type:

```csharp
private static readonly Vector2I[] residentialTilePositions =
{
    new Vector2I(3, 7),
    new Vector2I(4, 7),
};
```
