"""Build the standalone WinForms data pack from the downloaded Ankara GeoTIFFs."""
import json
import os
from calendar import isleap
from contextlib import ExitStack
from pathlib import Path
from tempfile import TemporaryDirectory

import numpy as np
import rasterio as rio
from PIL import Image
from rasterio.enums import Resampling
from rasterio.features import geometry_mask
from rasterio.transform import Affine
from rasterio.vrt import WarpedVRT
from rasterio.windows import Window

app = Path(__file__).resolve().parents[1]
source = Path(os.environ.get("AGROHARITA_SOURCE") or app / "raw").resolve()
dest = Path(os.environ.get("AGROHARITA_OUTPUT") or app / "data").resolve()
region_id = os.environ.get("AGROHARITA_REGION_ID", "TR-06")
region_name = os.environ.get("AGROHARITA_REGION_NAME", "Ankara")
region_lat = float(os.environ.get("AGROHARITA_CENTER_LAT", "40.0776"))
region_lon = float(os.environ.get("AGROHARITA_CENTER_LON", "32.655701"))
dem_name = os.environ.get("AGROHARITA_DEM", "Ankara_Yukseklik.vrt")
image_name = os.environ.get("AGROHARITA_IMAGERY", "Ankara_Uydu_2024.vrt")
boundary_name = os.environ.get("AGROHARITA_BOUNDARY", "ankara.geojson")
specs = {}

def spec(ds):
    if (ds.crs is None or ds.crs.to_epsg()!=4326 or ds.transform.b or ds.transform.d or
            ds.transform.a<=0 or ds.transform.e>=0):
        raise ValueError(f"Kuzey yukarı WGS84 ızgarası gerekli: {ds.name}")
    return dict(rows=ds.height, cols=ds.width, west=ds.transform.c, north=ds.transform.f,
                dx=ds.transform.a, dy=-ds.transform.e)

def check_grid(ds, expected, bands):
    grid=spec(ds)
    if ds.count!=bands or (expected is not None and any(abs(grid[key]-expected[key])>1e-8 for key in grid)):
        raise ValueError(f"Izgara veya bant sayısı uyuşmuyor: {ds.name} ({bands} bant bekleniyor)")
    return grid

def check_frost(ds, expected, year):
    grid=check_grid(ds,expected,366 if isleap(year) else 365)
    if (any(t!="int16" for t in ds.dtypes) or ds.nodata!=-32768 or
            any(abs(s-.01)>1e-9 for s in ds.scales) or any(ds.offsets)):
        raise ValueError(f"Don serisi 0,01 °C ölçekli Int16 olmalı: {ds.name}")
    return grid

def physical(ds):
    return ds.read(masked=True).astype("float32").filled(np.nan)*ds.scales[0]+ds.offsets[0]

def terrain(polygon):
    paths = [dem_name, "topografya/egim_30m.tif", "topografya/baki_30m.tif", "toprak/ph.h2o.tif", "toprak/soc.tif"]
    with ExitStack() as ctx, (dest/"terrain.bin").open("wb") as out:
        src = [ctx.enter_context(rio.open(source/p)) for p in paths]
        ref = src[1]
        specs["terrain"] = spec(ref)
        if any(abs(specs["terrain"][key]*3600-1)>1e-7 for key in ("dx","dy")):
            raise ValueError("Arazi ızgarası 1 yay saniyesi olmalı.")
        grids = [ctx.enter_context(WarpedVRT(d, crs=ref.crs, transform=ref.transform, width=ref.width, height=ref.height,
                     dtype="float32", nodata=-32768)) for d in src]
        for top in range(0,ref.height,128):
            h = min(128,ref.height-top)
            window = Window(0,top,ref.width,h)
            block = np.empty((h,ref.width),dtype=[("z","<f4"),("s","<i2"),("a","<i2"),("p","<i2"),("c","<i2")])
            for field,d in zip(block.dtype.names,grids):
                block[field] = d.read(1,window=window)
            if region_id != "TR-06":
                inside=geometry_mask([polygon],(h,ref.width),ref.window_transform(window),invert=True)
                block["s"][~inside]=-32768
            block.tofile(out)

def stack(name,paths):
    with (dest/(name+".bin")).open("wb") as out:
        for p in paths:
            with rio.open(p) as ds:
                specs[name]=check_grid(ds,specs.get(name),1)
                physical(ds).astype("<f4").tofile(out)

def soil():
    # Preserve the 0–30 cm layer mean, weighted by thickness, on a WGS84 sampling grid.
    refpath = source/"hidroloji/GCN250_ARCII.tif"
    with rio.open(refpath) as ref, (dest/"chemistry.bin").open("wb") as out:
        specs["chemistry"]=spec(ref)
        for v in ["nitrogen","cec"]:
            values=0
            for depth,cm in [("0-5",5),("5-15",10),("15-30",15)]:
                with rio.open(source/f"toprak/{v}_{depth}cm_mean.tif") as orig, WarpedVRT(orig,crs=ref.crs,transform=ref.transform,width=ref.width,height=ref.height,nodata=-9999) as vrt:
                    values=values+physical(vrt)[0]*(cm/30)
            values.astype("<f4").tofile(out)
        physical(ref).astype("<f4").tofile(out)

def histories():
    all_years=[]
    winter=[]
    import datetime as dt
    for year in range(1990,2021):
        with rio.open(source/f"don/ERA5Land_Tmin_{year}.tif") as d:
            specs["frost"]=check_frost(d,specs.get("frost"),year)
            a=d.read()
            all_years.append(a)
            if year>=1991:
                winter.extend(a[i] for i in range(len(a)) if (dt.date(year,1,1)+dt.timedelta(days=i)).month in (12,1,2))
    a=np.concatenate(all_years)
    a.transpose(1,2,0).astype("<i2").tofile(dest/"frost.bin")
    a=np.stack(winter).astype("float32")
    a[a==-32768]=np.nan
    observed=np.isfinite(a).any(axis=0)
    cold=np.full(observed.shape,np.nan,dtype="<f4")
    cold[observed]=np.nanpercentile(a[:,observed],2,axis=0)*.01
    cold.tofile(dest/"winter.bin")
    with (dest/"moisture.bin").open("wb") as out:
        for depth in ["0_to_7cm","7_to_28cm","28_to_100cm"]:
            years=[]
            for year in range(1991,2021):
                with rio.open(source/f"toprak_nemi/ERA5Land_{depth}_{year}.tif") as d:
                    check_grid(d,specs["frost"],12)
                    years.append(physical(d))
            np.mean(years,axis=0).astype("<f4").tofile(out)

def imagery(polygon):
    with rio.open(source/image_name) as ds:
        specs["satellite"]=spec(ds)
        for level in range(7):
            step=2**level
            folder=dest/"uydu"/str(level)
            folder.mkdir(parents=True,exist_ok=True)
            for y in range(0,ds.height,512*step):
                for x in range(0,ds.width,512*step):
                    w=min(512*step,ds.width-x); h=min(512*step,ds.height-y)
                    tr=ds.window_transform(Window(x,y,w,h))*Affine.scale(step)
                    size=((h+step-1)//step,(w+step-1)//step)
                    inside=geometry_mask([polygon],size,tr,invert=True)
                    if not inside.any(): continue
                    rgb=ds.read([1,2,3],window=Window(x,y,w,h),out_shape=(3,*size),resampling=Resampling.average)
                    rgb[:,~inside]=np.array([227,234,228])[:,None]
                    Image.fromarray(rgb.transpose(1,2,0)).save(folder/f"{x//(512*step)}_{y//(512*step)}.jpg",quality=93)

if __name__=="__main__":
    boundary = source / boundary_name
    if not boundary.is_file():
        raise SystemExit(f"Kaynak bulunamadı: {boundary}. docs/VERI.md dosyasını inceleyin.")
    polygon = json.loads(boundary.read_text(encoding="utf8"))["features"][0]["geometry"]
    if polygon["type"] not in ("Polygon","MultiPolygon"):
        raise SystemExit("İlk kayıt il sınırını içeren Polygon veya MultiPolygon olmalı.")
    if not (region_id.startswith("TR-") and len(region_id)==5 and region_id[3:].isdigit() and 1<=int(region_id[3:])<=81):
        raise SystemExit("İl kodu TR-01 … TR-81 olmalı.")
    if region_id!="TR-06" and any(name not in os.environ for name in ("AGROHARITA_REGION_NAME","AGROHARITA_CENTER_LAT","AGROHARITA_CENTER_LON","AGROHARITA_OUTPUT")):
        raise SystemExit("Ankara dışındaki il için ad, merkez ve ayrı çıktı klasörü zorunlu.")
    dest.mkdir(parents=True,exist_ok=True)
    if region_id!="TR-06" and any(dest.iterdir()):
        raise SystemExit("Yeni il paketi için boş çıktı klasörü gerekli.")
    rings=polygon["coordinates"] if polygon["type"]=="Polygon" else [ring for poly in polygon["coordinates"] for ring in poly]
    # A missing source must not truncate the working package mid-conversion.
    output=dest
    with TemporaryDirectory(dir=output,prefix=".prepare-") as work, rio.Env(GDAL_PAM_ENABLED="NO",GDAL_CACHEMAX=150_000_000):
        dest=Path(work)
        terrain(polygon)
        print("Arazi hazır",flush=True)
        soil()
        stack("climate",[source/f"iklim/CHELSA_{v}_{m:02}_1981-2010_V.2.1.tif" for v in ["tas","pr","pet","rsds","sfcWind","hurs"] for m in range(1,13)])
        stack("runoff",[source/"hidroloji/GCN250Runoff_2021.tif"])
        for v in ["dir","acc"]:
            with rio.open(source/f"hidroloji/HydroSHEDS_{v}_3s.tif") as ds:
                specs["hydro"]=check_grid(ds,specs.get("hydro"),1)
                ds.read(1).astype("u1" if v=="dir" else "<u4").tofile(dest/(v+".bin"))
        histories()
        from storm import prepare as route_storm
        route_storm(source,dest)
        # An imagery licence is not required to build a local analytical package.
        if (source/image_name).is_file() and os.environ.get("AGROHARITA_SKIP_IMAGERY") != "1":
            imagery(polygon)
        (dest/"grids.json").write_text(json.dumps(specs,indent=2),encoding="utf8")
        (dest/"boundary.json").write_text(json.dumps(rings),encoding="utf8")
        (dest/"region.json").write_text(json.dumps(dict(id=region_id,name=region_name,center_lat=region_lat,center_lon=region_lon),ensure_ascii=False),encoding="utf8")
        # Publish the metadata last, after all rasters were successfully read.
        for path in sorted(dest.rglob("*"),key=lambda p:p.name=="grids.json"):
            if path.is_file():
                target=output/path.relative_to(dest)
                target.parent.mkdir(parents=True,exist_ok=True)
                path.replace(target)
        print("İl paketi hazır",flush=True)
