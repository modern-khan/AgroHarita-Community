"""Build the offline land mask from the four original ESA WorldCover 2021 v200 map COGs.

Pass the directory containing the N36/N39, E030/E033 tiles as the single argument.
"""
import gzip
import json
from pathlib import Path
import sys
import math
import os

import numpy as np
import rasterio
from affine import Affine
from rasterio.enums import Resampling
from rasterio.vrt import WarpedVRT
from rasterio.windows import Window


def build(tile_dir, data):
    grid = json.loads((data / "grids.json").read_text())["terrain"]
    rows, cols = grid["rows"], grid["cols"]
    transform = Affine(grid["dx"], 0, grid["west"], 0, -grid["dy"], grid["north"])
    lon = grid["west"] + (np.arange(cols) + 0.5) * grid["dx"]
    lat = grid["north"] - (np.arange(rows) + 0.5) * grid["dy"]
    classes = np.zeros((rows, cols + (-cols % 4)), dtype=np.uint8)
    lut = np.zeros(256, dtype=np.uint8)
    lut[[40, 50, 80]] = [1, 2, 3]  # cropland, built-up, permanent water
    for y in range(3*math.floor(float(lat.min())/3),3*math.floor(float(lat.max())/3)+1,3):
        for x in range(3*math.floor(float(lon.min())/3),3*math.floor(float(lon.max())/3)+1,3):
            tile = tile_dir / f"ESA_WorldCover_10m_2021_v200_N{y}E{x:03d}_Map.tif"
            with rasterio.open(tile) as src:
                bounds = src.bounds
                cc = np.flatnonzero((lon >= bounds.left) & (lon < bounds.right))
                rr = np.flatnonzero((lat <= bounds.top) & (lat > bounds.bottom))
                if not len(cc) or not len(rr):continue
                with WarpedVRT(src, crs="EPSG:4326", transform=transform, width=cols,
                               height=rows, resampling=Resampling.mode) as vrt:
                    for block in np.array_split(rr, max(1, (len(rr)+127)//128)):
                        w = Window(cc[0], block[0], len(cc), len(block))
                        classes[block[0]:block[-1]+1, cc[0]:cc[-1]+1] = lut[vrt.read(1, window=w)]
    packed = classes[:, 0::4] | (classes[:, 1::4] << 2) | (classes[:, 2::4] << 4) | (classes[:, 3::4] << 6)
    out = data / "worldcover2021.bin.gz"
    temp = out.with_suffix(".part")
    with temp.open("wb") as raw, gzip.GzipFile(fileobj=raw, mode="wb", mtime=0) as stream:
        stream.write(packed.tobytes())
    temp.replace(out)


if __name__ == "__main__":
    if len(sys.argv)!=2:
        raise SystemExit("Kullanım: python tools/worldcover.py <WorldCover klasörü>")
    build(Path(sys.argv[1]), Path(os.environ.get("AGROHARITA_OUTPUT") or Path(__file__).resolve().parents[1] / "data").resolve())
