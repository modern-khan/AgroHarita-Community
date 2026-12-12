"""Sample aligned Sentinel-2 L2A bands and optionally export index GeoTIFFs.
Inputs must be same acquisition/tile and have documented L2A scale/offset.
No RGB-derived indices, no automatic download.
"""
import argparse
import csv
from datetime import date
from pathlib import Path
from contextlib import ExitStack
import numpy as np
import rasterio as rio
from rasterio.enums import Resampling
from rasterio.vrt import WarpedVRT
from rasterio.warp import transform
from rasterio.windows import Window

def indices(red, nir, swir, scl):
    valid = np.isin(scl, [4, 5, 6])
    valid &= np.isfinite(red) & np.isfinite(nir) & np.isfinite(swir)
    valid &= (red >= 0) & (red <= 1) & (nir >= 0) & (nir <= 1) & (swir >= 0) & (swir <= 1)
    valid &= (nir + red > 1e-9) & (nir + swir > 1e-9)
    def ratio(a, b, factor=1, correction=0):
        result = np.full(red.shape, np.nan, dtype="float32")
        np.divide(factor * (a-b), a+b+correction, out=result, where=valid)
        return result
    return ratio(nir,red), ratio(nir,swir), ratio(nir,red,1.5,.5)

def process(scene, lat, lon, scale, offsets, outdir):
    day, red, nir, swir, scl = scene
    date.fromisoformat(day)
    with ExitStack() as ctx:
        src = [ctx.enter_context(rio.open(p)) for p in [red,nir,swir,scl]]
        ref = src[2]  # B11 native 20 m grid, no fake 10 m NDMI
        if ref.crs is None or any(d.crs is None or d.count != 1 for d in src):
            raise ValueError("Each input must be one georeferenced band")
        opts = dict(crs=ref.crs, transform=ref.transform, width=ref.width, height=ref.height)
        vrt = [ctx.enter_context(WarpedVRT(d, **opts, dtype="float32", nodata=np.nan,
               resampling=Resampling.nearest if n==3 else Resampling.average)) for n,d in enumerate(src)]
        def read(window):
            a = [d.read(1,window=window,masked=True).filled(np.nan) for d in vrt]
            for n in range(3):
                a[n] = a[n]*scale+offsets[n]
            return a
        xs,ys=transform("EPSG:4326",ref.crs,[lon],[lat])
        y,x=ref.index(xs[0],ys[0])
        if not (0<=x<ref.width and 0<=y<ref.height):
            raise ValueError(f"Point outside scene {day}")
        a=read(Window(x,y,1,1))
        vals=[float(v[0,0]) for v in a]
        # Reject missing/invalid SCL and mask missing bands as blank.
        quality=int(vals[3]) if np.isfinite(vals[3]) and vals[3].is_integer() and 0<=vals[3]<=11 else 0
        row=[day,lat,lon,*[v if np.isfinite(v) else "" for v in vals[:3]],quality]
        if outdir:
            profile=dict(driver="GTiff",width=ref.width,height=ref.height,count=1,dtype="float32",
                         crs=ref.crs,transform=ref.transform,nodata=np.nan,compress="deflate",tiled=True)
            paths=[outdir/f"{day}_{name}.tif" for name in ("NDVI","NDMI","SAVI")]
            if any(p.exists() for p in paths):raise FileExistsError("Index output already exists")
            writers=[ctx.enter_context(rio.open(p,"w",**profile)) for p in paths]
            for y0 in range(0,ref.height,256):
                for x0 in range(0,ref.width,256):
                    win=Window(x0,y0,min(256,ref.width-x0),min(256,ref.height-y0))
                    for writer,values in zip(writers,indices(*read(win))):writer.write(values,1,window=win)
        return row

def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--lat",type=float,required=True);p.add_argument("--lon",type=float,required=True)
    p.add_argument("--scale",type=float,required=True,help="Multiplier for raw DN (e.g. 0.0001; verify product)")
    p.add_argument("--offsets",type=float,nargs=3,required=True,metavar=("B04","B08","B11"),help="Physical additive offsets after scaling")
    p.add_argument("--scene",nargs=5,action="append",required=True,metavar=("DATE","B04","B08","B11","SCL"))
    p.add_argument("--csv",type=Path,required=True);p.add_argument("--maps",type=Path)
    a=p.parse_args()
    if not (-90<=a.lat<=90 and -180<=a.lon<=180 and a.scale>0 and np.isfinite(a.scale) and np.isfinite(a.offsets).all()):
        p.error("Invalid coordinate/scale/offset")
    if len({s[0] for s in a.scene})!=len(a.scene):p.error("Duplicate acquisition date")
    if a.csv.exists():p.error("CSV exists")
    if a.maps:a.maps.mkdir(parents=True,exist_ok=True)
    rows=[process(s,a.lat,a.lon,a.scale,a.offsets,a.maps) for s in sorted(a.scene)]
    with a.csv.open("x",newline="",encoding="utf-8") as out:
        writer=csv.writer(out);writer.writerow(["date","lat","lon","b04","b08","b11","scl"]);writer.writerows(rows)

if __name__=="__main__":main()
