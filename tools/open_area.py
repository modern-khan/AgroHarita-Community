"""Build the reviewed Dağyaka cutout. No imagery, administrative geometry or HydroSHEDS inputs."""
import argparse
import gzip
import json
import math
import re
import zipfile
from pathlib import Path
from tempfile import TemporaryDirectory
from urllib.request import urlopen

import numpy as np
import rasterio as rio
from rasterio.vrt import WarpedVRT

W, N, WIDTH, HEIGHT = 32.30, 40.36, 2700, 1944
DEPTHS = (("0-5", 5), ("5-15", 10), ("15-30", 15))
SOIL_CRS = "+proj=igh +lon_0=0 +datum=WGS84 +units=m +no_defs"


def soil_mean(name, cache, grid):
    total = np.zeros((HEIGHT, WIDTH), dtype="float32")
    for depth, weight in DEPTHS:
        layer = f"{name}_{depth}cm_mean"
        path = cache / (layer + ".tif")
        url = (f"https://maps.isric.org/mapserv/{name}?SERVICE=WCS&VERSION=2.0.1"
               f"&REQUEST=GetCoverage&COVERAGEID={layer}&SUBSET=x%283534000%2C3601000%29"
               "&SUBSET=y%284432000%2C4493500%29&FORMAT=image%2Ftiff")
        if not path.exists():
            with urlopen(url, timeout=90) as response:
                raw = response.read(2000001)
            if len(raw) > 2000000 or raw[:2] not in (b"II", b"MM"):
                raise ValueError(layer)
            path.write_bytes(raw)
        with rio.open(path) as src:
            if src.res != (250, 250) or tuple(src.bounds) != (3534000, 4432000, 3601000, 4493500):
                raise ValueError(layer)
            with WarpedVRT(src, src_crs=SOIL_CRS, crs="EPSG:4326", width=WIDTH, height=HEIGHT,
                           transform=rio.Affine(grid["dx"], 0, grid["west"], 0, -grid["dy"], grid["north"]),
                           dtype="float32", nodata=-32768) as vrt:
                values = vrt.read(1)
            # Zero in this WCS response marks uncovered cells. Never invent a neutral pH.
            values[(values <= 0) | (values > (140 if name == "phh2o" else 10000))] = np.nan
            total += weight * values
    if np.isfinite(total).mean() < .70:
        raise ValueError("Insufficient SoilGrids coverage")
    # File stores pH x10 and carbon in dg/kg, as supplied by ISRIC.
    return np.where(np.isfinite(total), np.rint(total / 30), -32768).astype("<i2")


def local_flow(z, grid, cn, out):
    """Steepest downhill D8 on 3 x 3 mean DEM cells. Stop at sinks, flats and edges."""
    h, w = z.shape
    lat = np.deg2rad(grid["north"] - (np.arange(h)[:, None] + .5) * grid["dy"])
    e2 = .0066943799901413165
    f = 1 - e2 * np.sin(lat)**2
    dx = 6378137 * np.cos(lat) * np.deg2rad(grid["dx"]) / np.sqrt(f)
    dy = 6378137 * (1 - e2) * np.deg2rad(grid["dy"]) / f**1.5
    padded = np.pad(z, 1, constant_values=np.inf)
    best = np.zeros_like(z, dtype="float64")
    direction = np.zeros((h, w), dtype="u1")
    target = np.full(h*w, -1, dtype="int32")
    for k, (x, y) in enumerate(((1,0),(1,1),(0,1),(-1,1),(-1,0),(-1,-1),(0,-1),(1,-1))):
        slope = (z - padded[1+y:1+y+h, 1+x:1+x+w]) / np.hypot(x*dx, y*dy)
        move = slope > best
        best[move] = slope[move]
        direction[move] = 1 << k
        indices = np.flatnonzero(move)
        target[indices] = indices + y*w + x

    ok = (cn > 0) & (cn <= 100)
    retention = 25400 / np.where(ok, cn.astype("float64"), 1) - 254
    excess = np.maximum(0, 35 - .2*retention)
    rain = np.divide(excess**2, excess+retention, out=np.zeros_like(excess), where=excess>0)
    local = (rain * dx * dy / 1000).ravel()
    # A missing CN invalidates downstream volume, but not topographic accumulation.
    missing = (~ok).astype("uint32").ravel()
    volume = local.copy()
    count = np.ones(len(target), dtype="uint32")
    degree = np.bincount(target[target >= 0], minlength=len(target))
    queue = np.flatnonzero(degree == 0)
    visited = 0
    while queue.size:
        visited += queue.size
        nxt = target[queue]
        valid = nxt >= 0
        for a in (volume, count, missing):
            np.add.at(a, nxt[valid], a[queue[valid]])
        np.subtract.at(degree, nxt[valid], 1)
        candidates = np.unique(nxt[valid])
        queue = candidates[degree[candidates] == 0]
    if visited != z.size or count[target < 0].sum() != z.size or not np.isclose(
            volume[target < 0].sum(), local.sum(), rtol=1e-9):
        raise ValueError("D8 routing / mass conservation failed")
    received = volume - local
    received[missing > 0] = np.nan
    print("D8 cells", visited, "known incoming", np.isfinite(received).sum(),
          "known runoff (m³)", round(local.sum()))
    direction.tofile(out/"dir.bin")
    (count-1).astype("<u4").tofile(out/"acc.bin")
    received.astype("<f4").tofile(out/"incoming.bin")


def write_json(path, value):
    path.write_text(json.dumps(value, ensure_ascii=False, allow_nan=False, sort_keys=True), encoding="utf8")


def assemble(src, cache, out):
    grids = json.loads((src/"grids.json").read_text(encoding="utf8"))
    g = grids["terrain"]
    if abs(g["dx"]*3600-1) > 1e-8 or g["dy"] != g["dx"] or (src/"SYNTHETIC").exists():
        raise ValueError("Expected real Ankara 1 arc-second terrain")
    x, y = round((W-g["west"])/g["dx"]), round((g["north"]-N)/g["dy"])
    west, north = g["west"] + x*g["dx"], g["north"] - y*g["dy"]
    east, south = west + WIDTH*g["dx"], north - HEIGHT*g["dy"]
    t = dict(west=west, north=north, cols=WIDTH, rows=HEIGHT, dx=g["dx"], dy=g["dy"])
    result = {"terrain": t}
    # Use only Copernicus fields. Skip both old soil fields at the binary reader.
    fields = np.dtype([("z","<f4"),("s","<i2"),("a","<i2"),("unused","V4")])
    raw = np.memmap(src/"terrain.bin", mode="r", dtype=fields, shape=(g["rows"], g["cols"]))
    cut = raw[y:y+HEIGHT, x:x+WIDTH]
    if cut.shape != (HEIGHT, WIDTH) or (cut["s"] < 0).any() or not np.isfinite(cut["z"]).all():
        raise ValueError("Window must be entirely inside the input DEM")
    terrain = np.empty(cut.shape, dtype=[("z","<f4"),("s","<i2"),("a","<i2"),("p","<i2"),("c","<i2")])
    for field in ("z", "s", "a"):
        terrain[field] = cut[field]
    terrain["p"] = soil_mean("phh2o", cache, t)
    terrain["c"] = soil_mean("soc", cache, t)
    terrain.tofile(out/"terrain.bin")
    with gzip.open(src/"worldcover2021.bin.gz", "rb") as f:
        land = np.frombuffer(f.read(), dtype="u1").reshape(g["rows"], (g["cols"]+3)//4)
    cols = x + np.arange(WIDTH)
    mask = (land[y:y+HEIGHT, cols//4] >> (2*(cols%4)).astype("u1")) & 3
    packed = np.bitwise_or.reduce(mask.reshape(HEIGHT,-1,4) << np.array([0,2,4,6], "u1"), axis=2)
    (out/"worldcover2021.bin.gz").write_bytes(gzip.compress(packed.tobytes(), mtime=0))
    for name, bands in (("climate",72),("runoff",1),("chemistry",3),("frost",1),("winter",1),("moisture",36)):
        key = "frost" if name in ("winter","moisture") else name
        src_grid = grids[key]
        dx, dy = src_grid["dx"], src_grid["dy"]
        x0 = math.floor((west-src_grid["west"])/dx)
        x1 = math.ceil((east-src_grid["west"])/dx)
        y0 = math.floor((src_grid["north"]-north)/dy)
        y1 = math.ceil((src_grid["north"]-south)/dy)
        if not (0 <= x0 < x1 <= src_grid["cols"] and 0 <= y0 < y1 <= src_grid["rows"]):
            raise ValueError(key)
        result[key] = dict(cols=x1-x0, rows=y1-y0, west=src_grid["west"]+x0*dx,
                           north=src_grid["north"]-y0*dy, dx=dx, dy=dy)
        path = src/(name+".bin")
        if name == "frost":
            values = np.memmap(path, mode="r", dtype="<i2", shape=(src_grid["rows"], src_grid["cols"],11323))[y0:y1,x0:x1]
        else:
            values = np.memmap(path, mode="r", dtype="<f4", shape=(bands,src_grid["rows"],src_grid["cols"]))[:,y0:y1,x0:x1]
        values.tofile(out/path.name)
        if key == "chemistry":
            curve = values[2]
    hyd = dict(west=west, north=north, dx=3*t["dx"], dy=3*t["dy"], cols=WIDTH//3, rows=HEIGHT//3)
    result["hydro"] = hyd
    c = result["chemistry"]
    ix = np.floor((west+(np.arange(hyd["cols"])+.5)*hyd["dx"]-c["west"])/c["dx"]).astype(int)
    iy = np.floor((c["north"]-north+(np.arange(hyd["rows"])+.5)*hyd["dy"])/c["dy"]).astype(int)
    dem = terrain["z"].reshape(HEIGHT//3,3,WIDTH//3,3).mean(axis=(1,3), dtype="float64")
    local_flow(dem, hyd, curve[np.ix_(iy,ix)], out)
    write_json(out/"grids.json", result)
    write_json(out/"region.json", dict(id="TR-06", name="Dağyaka ve çevresi", study_area=True,
               center_lat=40.0776, center_lon=32.655701))
    write_json(out/"boundary.json", [[[west,south],[east,south],[east,north],[west,north],[west,south]]])
    return west, south, east, north


def archive(path, folder, files):
    with zipfile.ZipFile(path, "x") as z:
        for name in sorted(files):
            info = zipfile.ZipInfo(name)
            z.writestr(info, (folder/name).read_bytes(), compress_type=zipfile.ZIP_DEFLATED, compresslevel=6)
    print(path, path.stat().st_size)


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("ankara", type=Path)
    p.add_argument("cache", type=Path)
    p.add_argument("out", type=Path)
    args = p.parse_args()
    args.cache.mkdir(parents=True, exist_ok=True)
    args.out.mkdir(parents=True, exist_ok=True)
    root = Path(__file__).resolve().parents[1]
    with TemporaryDirectory() as tmp:
        out = Path(tmp)
        w,s,e,n = assemble(args.ankara, args.cache, out)
        notice = (root/"NOTICE.md").read_text(encoding="utf8").split("## Dağyaka ve çevresi için dağıtılan veriler")
        if len(notice)!=2:
            raise ValueError("Missing data attribution")
        (out/"CREDITS.md").write_bytes(("# Dağyaka · AgroHarita Community"+notice[1]).encode("utf8"))
        archive(args.out/"dagyaka.zip", out, [f.name for f in out.iterdir()])
        # Microsoft tiles that intersect the rectangle. Preserve complete footprints at the edges.
        folder = args.ankara/"buildings"
        boxes = json.loads((folder/"index.json").read_text(encoding="utf8"))
        selected = {k:v for k,v in boxes.items() if v[0]<=e and v[2]>=w and v[1]<=n and v[3]>=s}
        if not selected or not all(re.fullmatch(r"[0-3]{9}_[0-9]{3}_[0-9]{3}", k) for k in selected):
            raise ValueError("Unexpected Microsoft tile inventory")
        for k in selected:
            (out/(k+".bin")).write_bytes((folder/(k+".bin")).read_bytes())
        write_json(out/"index.json", selected)
        print(len(selected), "building tiles,", sum(v[4] for v in selected.values()), "footprints")
        licence = "CDLA-Permissive-2.0.txt"
        (out/licence).write_bytes((root/"data"/licence).read_bytes())
        archive(args.out/"buildings.zip", out, ["index.json","CREDITS.md",licence] + [k+".bin" for k in selected])


if __name__ == "__main__":
    main()
