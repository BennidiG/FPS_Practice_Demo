#!/usr/bin/env python3
"""Generate the low-contrast detail texture set for FPS_Practice_Demo.

Run from any directory with Python and Pillow installed:
    python Tools/generate_detail_textures.py

The script writes only Assets/Textures/Details and the seven requested PNGs
with their Unity .meta files. All random generators and GUIDs are fixed, so
re-running the script reproduces the same resources and import settings.
"""

from __future__ import annotations

import math
import random
import uuid
from pathlib import Path
from typing import Callable, Dict

from PIL import Image, ImageDraw, ImageFilter


SIZE = 512
PIXELS = SIZE * SIZE
PROJECT_ROOT = Path(__file__).resolve().parents[1]
OUTPUT_DIR = PROJECT_ROOT / "Assets" / "Textures" / "Details"
GUID_NAMESPACE = uuid.UUID("1cf5698f-e27b-52c1-9423-8b5a5c3263ca")


def clamp_byte(value: float) -> int:
    return max(0, min(255, int(round(value))))


def random_bytes(seed: int, count: int) -> bytes:
    """Use a local fixed-seed PRNG; never depend on process-global randomness."""
    return random.Random(seed).randbytes(count)


def noise_image(seed: int, width: int = SIZE, height: int = SIZE) -> Image.Image:
    return Image.frombytes("L", (width, height), random_bytes(seed, width * height))


def smooth_noise(seed: int, cells: int) -> Image.Image:
    return noise_image(seed, cells, cells).resize((SIZE, SIZE), Image.Resampling.BICUBIC)


def rgb_from_luminance(image: Image.Image) -> Image.Image:
    gray = image.convert("L")
    return Image.merge("RGB", (gray, gray, gray))


def save_png(image: Image.Image, path: Path) -> None:
    """Opaque RGB keeps files small and avoids unintended transparency."""
    image.convert("RGB").save(path, format="PNG", optimize=True, compress_level=9)


def make_weapon_detail() -> Image.Image:
    """Light-gray micrograin, hairline scratches, and faint tile-edge wear."""
    fine = random_bytes(1101, PIXELS)
    broad = smooth_noise(1102, 96).tobytes()
    pixels = bytearray(PIXELS)

    for i in range(PIXELS):
        # Most pixels stay within roughly 211-224; there are no dark markings.
        value = 217.0 + (fine[i] - 127.5) * 0.030 + (broad[i] - 127.5) * 0.018
        pixels[i] = clamp_byte(value)

    image = Image.frombytes("L", (SIZE, SIZE), bytes(pixels))

    # Short, sparse, low-amplitude hairlines; none form symbols or sight shapes.
    scratch = Image.new("L", (SIZE, SIZE), 128)
    draw = ImageDraw.Draw(scratch)
    rng = random.Random(1103)
    for _ in range(125):
        x = rng.randrange(8, SIZE - 8)
        y = rng.randrange(8, SIZE - 8)
        length = rng.randrange(4, 25)
        rise = rng.choice((-2, -1, 0, 0, 0, 1, 2))
        shade = rng.choice((123, 125, 131, 133))
        draw.line((x, y, x + length, y + rise), fill=shade, width=1)
    scratch = scratch.filter(ImageFilter.GaussianBlur(0.35))
    scratch_bytes = scratch.tobytes()

    # Wear is brightest only at the outer few texels. Opposite edges use the
    # same profile, keeping the Repeat-wrapped transition subtle.
    edge_noise = smooth_noise(1104, 64).tobytes()
    result = bytearray(PIXELS)
    for y in range(SIZE):
        for x in range(SIZE):
            i = y * SIZE + x
            distance = min(x, y, SIZE - 1 - x, SIZE - 1 - y)
            edge = max(0.0, 1.0 - distance / 17.0)
            wear = edge * edge * (2.0 + 4.0 * edge_noise[i] / 255.0)
            scratch_delta = (scratch_bytes[i] - 128) * 0.55
            result[i] = clamp_byte(pixels[i] + wear + scratch_delta)
    return rgb_from_luminance(Image.frombytes("L", (SIZE, SIZE), bytes(result)))


def make_weapon_roughness() -> Image.Image:
    """Linear-data roughness normalized exactly to byte values 64 through 166."""
    broad = smooth_noise(1201, 24).tobytes()
    medium = smooth_noise(1202, 96).tobytes()
    fine = random_bytes(1203, PIXELS)
    field = [
        0.60 * broad[i] + 0.30 * medium[i] + 0.10 * fine[i]
        for i in range(PIXELS)
    ]
    low, high = min(field), max(field)
    scale = (166.0 - 64.0) / (high - low)
    pixels = bytes(clamp_byte(64.0 + (value - low) * scale) for value in field)
    return rgb_from_luminance(Image.frombytes("L", (SIZE, SIZE), pixels))


def make_weapon_ao() -> Image.Image:
    """Mostly white AO with only a gentle 24-level darkening at outer edges."""
    fine = random_bytes(1301, PIXELS)
    pixels = bytearray(PIXELS)
    for y in range(SIZE):
        for x in range(SIZE):
            i = y * SIZE + x
            distance = min(x, y, SIZE - 1 - x, SIZE - 1 - y)
            edge = max(0.0, 1.0 - distance / 43.0)
            grain = (fine[i] - 127.5) * 0.008
            pixels[i] = clamp_byte(254.0 - 24.0 * edge ** 1.7 + grain)
    return rgb_from_luminance(Image.frombytes("L", (SIZE, SIZE), bytes(pixels)))


def smoothstep(edge0: float, edge1: float, value: float) -> float:
    t = max(0.0, min(1.0, (value - edge0) / (edge1 - edge0)))
    return t * t * (3.0 - 2.0 * t)


def make_target_detail() -> Image.Image:
    """Near-white sprayed grain with a clean, smoothly protected center.

    No rings, numbers, logos, or reticle-like shapes are painted. The inner
    12% radius is uniform and grain fades in gradually beyond that area.
    """
    fine = random_bytes(1401, PIXELS)
    broad = smooth_noise(1402, 80).tobytes()
    pixels = bytearray(PIXELS)
    center = (SIZE - 1) * 0.5
    for y in range(SIZE):
        for x in range(SIZE):
            i = y * SIZE + x
            radius = math.hypot(x - center, y - center) / (SIZE * 0.5)
            protection = smoothstep(0.12, 0.32, radius)
            spray = (fine[i] - 127.5) * 0.035 + (broad[i] - 127.5) * 0.010
            # A few tiny spray grains, still only ten levels below the base.
            if fine[i] < 5:
                spray -= 5.0
            pixels[i] = clamp_byte(250.0 - 2.0 * protection + spray * protection)
    return rgb_from_luminance(Image.frombytes("L", (SIZE, SIZE), bytes(pixels)))


def make_range_concrete() -> Image.Image:
    """Fine-grain neutral concrete without cracks or high-contrast aggregate."""
    fine = random_bytes(1501, PIXELS)
    medium = smooth_noise(1502, 128).tobytes()
    broad = smooth_noise(1503, 32).tobytes()
    pixels = bytearray(PIXELS)
    for i in range(PIXELS):
        value = (
            142.0
            + (fine[i] - 127.5) * 0.060
            + (medium[i] - 127.5) * 0.045
            + (broad[i] - 127.5) * 0.035
        )
        # Sparse pinhead pores, deliberately weak rather than black holes.
        if fine[i] < 9:
            value -= 5.0
        pixels[i] = clamp_byte(value)
    return rgb_from_luminance(Image.frombytes("L", (SIZE, SIZE), bytes(pixels)))


def make_range_metal() -> Image.Image:
    """Dark, low-contrast metal with horizontal brushed tonal streaks."""
    row_noise = noise_image(1601, 1, SIZE).resize((SIZE, SIZE), Image.Resampling.NEAREST)
    row_noise = row_noise.filter(ImageFilter.GaussianBlur(1.15)).tobytes()
    fine = random_bytes(1602, PIXELS)
    broad = smooth_noise(1603, 32).tobytes()
    pixels = bytearray(PIXELS)
    for i in range(PIXELS):
        value = (
            57.0
            + (row_noise[i] - 127.5) * 0.050
            + (fine[i] - 127.5) * 0.014
            + (broad[i] - 127.5) * 0.018
        )
        pixels[i] = clamp_byte(value)
    image = Image.frombytes("L", (SIZE, SIZE), bytes(pixels))

    draw = ImageDraw.Draw(image)
    rng = random.Random(1604)
    for _ in range(190):
        x = rng.randrange(0, SIZE - 20)
        y = rng.randrange(0, SIZE)
        length = rng.randrange(20, 180)
        base = image.getpixel((x, y))
        shade = max(0, min(255, base + rng.choice((-3, -2, 2, 3))))
        draw.line((x, y, min(SIZE - 1, x + length), y), fill=shade, width=1)

    # A very slight cool tint; channel spread remains at most two levels.
    gray = image.filter(ImageFilter.GaussianBlur(0.20))
    red = gray
    green = gray.point(lambda value: min(255, value + 1))
    blue = gray.point(lambda value: min(255, value + 2))
    return Image.merge("RGB", (red, green, blue))


def make_range_rubber() -> Image.Image:
    """Uniform anti-slip microdots on a quiet, fine-grain rubber base."""
    fine = random_bytes(1701, PIXELS)
    pixels = bytes(clamp_byte(55.0 + (value - 127.5) * 0.014) for value in fine)
    image = Image.frombytes("L", (SIZE, SIZE), pixels)
    draw = ImageDraw.Draw(image)

    # Exactly periodic 8-pixel spacing; 2x2 dots avoid any large visible motif.
    for y in range(4, SIZE, 8):
        for x in range(4, SIZE, 8):
            draw.rectangle((x - 1, y - 1, x, y), fill=64)
    return rgb_from_luminance(image)


GENERATORS: Dict[str, Callable[[], Image.Image]] = {
    "WeaponDetail.png": make_weapon_detail,
    "WeaponRoughness.png": make_weapon_roughness,
    "WeaponAO.png": make_weapon_ao,
    "TargetDetail.png": make_target_detail,
    "RangeConcrete.png": make_range_concrete,
    "RangeMetal.png": make_range_metal,
    "RangeRubber.png": make_range_rubber,
}

# Roughness and AO are linear data. All other maps are BaseColor/sRGB.
LINEAR_TEXTURES = {"WeaponRoughness.png", "WeaponAO.png"}


def unity_guid(key: str) -> str:
    return uuid.uuid5(GUID_NAMESPACE, "FPS_Practice_Demo/Details/" + key).hex


TEXTURE_META_TEMPLATE = """fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 11
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
    sRGBTexture: {srgb}
    linearTexture: {linear}
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMasterTextureLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 512
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 2
    mipBias: 0
    wrapU: 0
    wrapV: 0
    wrapW: 0
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 0
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: 100
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 0
  alphaUsage: 0
  alphaIsTransparency: 0
  spriteTessellationDetail: -1
  textureType: 0
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  platformSettings:
  - serializedVersion: 3
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 512
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 1
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    physicsShape: []
    bones: []
    spriteID:
    internalID: 0
    vertices: []
    indices: []
    edges: []
    weights: []
    secondaryTextures: []
    nameFileIdTable: {{}}
  spritePackingTag:
  pSDRemoveMatte: 0
  pSDShowRemoveMatteOption: 0
  userData:
  assetBundleName:
  assetBundleVariant:
"""

FOLDER_META_TEMPLATE = """fileFormatVersion: 2
guid: {guid}
folderAsset: yes
DefaultImporter:
  externalObjects: {{}}
  userData:
  assetBundleName:
  assetBundleVariant:
"""


def main() -> None:
    OUTPUT_DIR.mkdir(parents=True, exist_ok=True)

    folder_guid = unity_guid("Details")
    (OUTPUT_DIR.parent / "Details.meta").write_text(
        FOLDER_META_TEMPLATE.format(guid=folder_guid), encoding="utf-8", newline="\n"
    )

    print(f"Details.meta: {folder_guid}")
    for filename, generator in GENERATORS.items():
        image = generator()
        output_path = OUTPUT_DIR / filename
        save_png(image, output_path)

        guid = unity_guid(filename)
        srgb = 0 if filename in LINEAR_TEXTURES else 1
        metadata = TEXTURE_META_TEMPLATE.format(
            guid=guid, srgb=srgb, linear=1 - srgb
        )
        output_path.with_suffix(output_path.suffix + ".meta").write_text(
            metadata, encoding="utf-8", newline="\n"
        )
        print(f"{filename}: {guid} | sRGBTexture={srgb} | {output_path.stat().st_size} bytes")


if __name__ == "__main__":
    main()
