"""Rebuild Ankara's open layers from independent rectangular source grids (see open-data/README.md)."""
import argparse
import calendar
import datetime as dt
import hashlib
import json
import re
import zipfile
from pathlib import Path
from zoneinfo import ZoneInfo
import numpy as np
import rasterio as rio
from rasterio.vrt import WarpedVRT
from rasterio.merge import merge
from contextlib import ExitStack
import worldcover

ROOT = Path(__file__).resolve().parents[1]
W, N = 30.82 - .5/3600, 40.78 + .5/3600
WIDTH, HEIGHT, STEP = 11124, 7704, 1/3600
TERRAIN = dict(west=W, north=N, cols=WIDTH, rows=HEIGHT, dx=STEP, dy=STEP)
HYDRO = dict(west=W, north=N, cols=WIDTH//3, rows=HEIGHT//3, dx=3*STEP, dy=3*STEP)
DEPTHS = (("0-5",5),("5-15",10),("15-30",15))
SOIL_CRS = "+proj=igh +lon_0=0 +datum=WGS84 +units=m +no_defs"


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


def grid(tr, shape):
    dx, a, west, b, y, north = tr
    assert dx>0 and y<0 and a==b==0
    return dict(west=west,north=north,dx=dx,dy=-y,rows=shape[0],cols=shape[1])


def geometry(cache, work):
    # This standalone database is never used to mask any archived layer.
    items = json.loads((cache/"osm-223422.json").read_text(encoding="utf8"))["elements"]
    rel = next(r for r in items if r["type"]=="relation" and r["id"]==223422)
    assert rel["tags"]["ISO3166-2"]=="TR-06" and rel["version"]==175
    assert not any(m["role"]=="inner" for m in rel["members"])
    nodes = {q["id"]:[q["lon"],q["lat"]] for q in items if q["type"]=="node"}
    ways = {q["id"]:q["nodes"] for q in items if q["type"]=="way"}
    paths = [ways[m["ref"]] for m in rel["members"] if m["role"]=="outer"]
    rings = []
    while paths:
        chain = paths.pop().copy()
        while chain[-1]!=chain[0]:
            i = next(i for i,p in enumerate(paths) if chain[-1] in (p[0],p[-1]))
            p = paths.pop(i)
            chain.extend(p[1:] if p[0]==chain[-1] else p[-2::-1])
        rings.append([nodes[n] for n in chain])
    for ring in rings:
        assert all(W<x<W+STEP*WIDTH and N-STEP*HEIGHT<y<N for x,y in ring)
    print("OSM geometry",len(rings),sum(map(len,rings)),"vertices",flush=True)
    write_json(work/"boundary.json",rings)


def soil(cache, name, target):
    total = np.zeros((target["rows"],target["cols"]),dtype="float32")
    for depth, weight in DEPTHS:
        with rio.open(cache/f"{name}_{depth}cm_mean.tif") as src:
            assert tuple(src.bounds)==(3407500,4300250,3680750,4540750) and src.res==(250,250)
            tr=rio.Affine(target["dx"],0,target["west"],0,-target["dy"],target["north"])
            with WarpedVRT(src,src_crs=SOIL_CRS,crs="EPSG:4326",width=target["cols"],height=target["rows"],
                           transform=tr,dtype="float32",nodata=-32768) as vrt:
                values=vrt.read(1)
            values[(values<=0)|(values>=65535)] = np.nan
            total += values * weight
    assert np.isfinite(total).mean()>.65
    return total/30


def add(z,name,data):
    z.writestr(zipfile.ZipInfo(name),data,compress_type=zipfile.ZIP_DEFLATED,compresslevel=5)


def archive(path):
    z=zipfile.ZipFile(path,"w")
    add(z,"CREDITS.md",(ROOT/"open-data/CREDITS.md").read_bytes())
    return z


def dem(cache, original):
    # One extra pixel on each side for centred derivatives at tile and package edges.
    with ExitStack() as stack:
        sources=[]
        for lat in range(38,41):
            for lon in range(30,34):
                name=f"Copernicus_DSM_COG_10_N{lat}_00_E{lon:03}_00_DEM.tif"
                file=cache/name if (cache/name).exists() else original/name
                sources.append(stack.enter_context(rio.open(file)))
        a,tr=merge(sources,bounds=(W-STEP,N-(HEIGHT+1)*STEP,W+(WIDTH+1)*STEP,N+STEP),res=STEP,nodata=-9999)
    assert a.shape==(1,HEIGHT+2,WIDTH+2) and abs(tr.c-W+STEP)<1e-9 and abs(tr.f-N-STEP)<1e-9
    assert np.isfinite(a).all() and a.min()>0 and a.max()<4000
    return a[0]


def relief(args):
    cache, work, dest = args.cache, args.work, args.dest
    z=dem(cache,args.elevations)
    ph=soil(cache,"phh2o",TERRAIN)
    soc=soil(cache,"soc",TERRAIN)
    assert np.nanmax(ph)<=140 and np.nanmax(soc)<=10000
    for k in range(6):
        start=k*(HEIGHT//6)
        end=start+HEIGHT//6
        with archive(dest/f"terrain-{k}.zip") as f:
            # Lossless horizontal delta on the bit patterns, grouped by significance.
            height=z[start:end+2,:].astype("<f4").view("<u4")
            height[:,1:]=height[:,1:]-height[:,:-1]
            add(f,"height.delta",height.view("u1").reshape(-1,4).T.tobytes())
            for v,name in [(ph,"ph"),(soc,"soc")]:
                part=v[start:end]
                add(f,name+".i16",np.where(np.isfinite(part),np.rint(part),-32768).astype("<i2").tobytes())
        print("Terrain stripe",k,(dest/f"terrain-{k}.zip").stat().st_size,flush=True)
    del ph,soc
    elevation=z[1:-1,1:-1].reshape(HEIGHT//3,3,WIDTH//3,3).mean(axis=(1,3),dtype="float64")
    cn=np.load(cache/"GCN250_ARCII.npz")
    g=grid(cn["transform"],cn["data"].shape)
    ix=np.floor((W+(np.arange(WIDTH//3)+.5)*HYDRO["dx"]-g["west"])/g["dx"]).astype(int)
    iy=np.floor((g["north"]-N+(np.arange(HEIGHT//3)+.5)*HYDRO["dy"])/g["dy"]).astype(int)
    local_flow(elevation,HYDRO,cn["data"][np.ix_(iy,ix)],work)
    write_json(work/"grids.json",{"terrain":TERRAIN})
    worldcover.build(args.worldcover,work)
    with archive(dest/"water.zip") as f:
        for name in ("dir.bin","acc.bin","incoming.bin","worldcover2021.bin.gz"):
            add(f,name,(work/name).read_bytes())


def buildings(args):
    folder=args.buildings
    boxes=json.loads((folder/"index.json").read_text(encoding="utf8"))
    assert all(re.fullmatch(r"[0-3]{9}_[0-9]{3}_[0-9]{3}", k) for k in boxes)
    with archive(args.dest/"footprints.zip") as f:
        add(f,"CDLA-Permissive-2.0.txt",(ROOT/"data/CDLA-Permissive-2.0.txt").read_bytes())
        add(f,"index.json",json.dumps(boxes,sort_keys=True,allow_nan=False).encode())
        for k in sorted(boxes):
            add(f,k+".bin",(folder/(k+".bin")).read_bytes())
    print("Microsoft",len(boxes),sum(v[4] for v in boxes.values()),flush=True)


def climate(args):
    work,cache=args.work,args.cache
    geometry(cache,work)
    spec=dict(terrain=TERRAIN,hydro=HYDRO,frost=dict(west=30.75,north=40.85,rows=23,cols=32,dx=.1,dy=.1))
    with (work/"climate.bin").open("wb") as dst:
        for v in ["tas","pr","pet","rsds","sfcWind","hurs"]:
            for m in range(1,13):
                file=np.load(cache/f"CHELSA_{v}_{m:02}_1981-2010_V.2.1.npz")
                a=file["data"]
                gr=grid(file["transform"],a.shape)
                ref=spec.setdefault("climate",gr)
                assert all(abs(ref[key]-gr[key])<1e-9 for key in gr)
                a.astype("<f4").tofile(dst)
    c=np.load(cache/"GCN250_ARCII.npz")
    spec["chemistry"]=grid(c["transform"],c["data"].shape)
    with (work/"chemistry.bin").open("wb") as dst:
        for name,scale in [("nitrogen",100),("cec",10)]:
            (soil(cache,name,spec["chemistry"])/scale).astype("<f4").tofile(dst)
        c["data"].astype("<f4").tofile(dst)
    flow=np.load(cache/"GCN250Runoff.npz")
    spec["runoff"]=grid(flow["transform"],flow["data"].shape)
    (flow["data"]*.001).astype("<f4").tofile(work/"runoff.bin")
    for gr in spec.values():
        assert gr["west"]<=W and gr["north"]>=N and gr["west"]+gr["dx"]*gr["cols"]>=W+WIDTH*STEP and gr["north"]-gr["dy"]*gr["rows"]<=N-HEIGHT*STEP,gr
    write_json(work/"region.json",dict(id="TR-06",name="Ankara",open_ankara=True,center_lat=40.0776,center_lon=32.655701))
    write_json(work/"province.json",spec)
    with archive(args.dest/"ankara.zip") as f:
        add(f,"grids.json",(work/"province.json").read_bytes())
        for name in ["region.json","boundary.json","chemistry.bin","runoff.bin","climate.bin"]:
            add(f,name,(work/name).read_bytes())


def weather(args):
    folder=args.cache/"era"
    tz=ZoneInfo("Europe/Istanbul")
    days=[]
    winter=[]
    prior=np.load(folder/"temperature_2m_1989.npz")["tail"]
    for year in range(1990,2021):
        year_data=np.load(folder/f"temperature_2m_{year}.npz")
        daily=year_data["data"]
        assert daily.shape==(365+calendar.isleap(year),23,32)
        offset=int(dt.datetime(year,1,1,tzinfo=tz).utcoffset().total_seconds()/3600)
        daily[0]=np.minimum(daily[0],prior[-offset:].min(axis=0))
        prior=year_data["tail"]
        days.append(daily)
        if year>=1991:
            winter.extend(a for d,a in enumerate(daily) if (dt.date(year,1,1)+dt.timedelta(days=d)).month in (12,1,2))
    a=np.stack(winter).astype("float32")
    a[a==-32768]=np.nan
    cold=np.nanpercentile(a,2,axis=0)*.01
    tmin=np.concatenate(days).transpose(1,2,0).astype("<i2")
    if tmin.shape!=(23,32,11323) or not np.isfinite(cold).all():
        raise ValueError("Incomplete daily temperature grid")
    water=[]
    for d in ["0_to_7cm","7_to_28cm","28_to_100cm"]:
        years=[np.load(folder/f"soil_moisture_{d}_{year}.npz")["data"] for year in range(1991,2021)]
        if any(a.shape!=(12,23,32) or np.nanmin(a)<0 or np.nanmax(a)>1 for a in years):
            raise ValueError("Invalid soil moisture "+d)
        water.append(np.mean(years,axis=0))
    with archive(args.dest/"weather.zip") as f:
        add(f,"winter.bin",cold.astype("<f4").tobytes())
        add(f,"frost.bin",tmin.tobytes())
        add(f,"moisture.bin",np.stack(water).astype("<f4").tobytes())


def main():
    p=argparse.ArgumentParser(description=__doc__)
    for name in ("cache","work","dest","elevations","worldcover","buildings"):
        p.add_argument(name,type=Path)
    p.add_argument("--stage",choices=("relief","climate","buildings","weather","manifest","all"),default="all")
    args=p.parse_args()
    args.dest.mkdir(exist_ok=True,parents=True)
    args.work.mkdir(exist_ok=True,parents=True)
    for fn in (climate,buildings,relief,weather):
        if args.stage in ("all",fn.__name__):fn(args)
    if args.stage in ("all","manifest"):
        names=["ankara.zip","footprints.zip","water.zip","weather.zip"]+[f"terrain-{k}.zip" for k in range(6)]
        lines=[hashlib.sha256((args.dest/name).read_bytes()).hexdigest()+"  "+name for name in sorted(names)]
        (args.dest/"SHA256SUMS.txt").write_bytes(("\n".join(lines)+"\n").encode("ascii"))


if __name__=="__main__":
    main()
