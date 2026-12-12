"""Index Microsoft building footprints into local 0.1 degree buckets."""
import csv, gzip, io, json, math, struct, os
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
from tempfile import TemporaryDirectory
from urllib.request import urlopen

data=Path(os.environ.get("AGROHARITA_OUTPUT") or Path(__file__).resolve().parents[1]/"data").resolve()
dest=data/"buildings"
catalog="https://bfppub.blob.core.windows.net/%24web/2026-11-12/dataset-links.csv"
west,south,east,north=30.82,38.64,33.91,40.78

def tile(lon,lat):
    return int((lon+180)/360*512),int((1-math.asinh(math.tan(math.radians(lat)))/math.pi)*256)

def fetch(item):
    tile_id,url=item
    writers={}
    bounds={}
    try:
        with urlopen(url,timeout=120) as response,gzip.GzipFile(fileobj=response) as lines:
            for line in lines:
                feature=json.loads(line)
                g=feature["geometry"]
                for rings in (g["coordinates"] if g["type"]=="MultiPolygon" else [g["coordinates"]]):
                    xs,ys=zip(*[(v[0],v[1]) for v in rings[0]])
                    l,b,r,t=min(xs),min(ys),max(xs),max(ys)
                    if l>east or r<west or b>north or t<south:continue
                    name=f"{tile_id}_{int((l+r)*5)}_{int((b+t)*5)}"
                    if name not in writers:
                        writers[name]=(dest/(name+".bin")).open("wb")
                        writers[name].write(struct.pack("<i",0))
                        bounds[name]=[l,b,r,t,0,0]
                    box=bounds[name]
                    height=max(0,feature["properties"].get("height") or 0)
                    box[:]=[min(box[0],l),min(box[1],b),max(box[2],r),max(box[3],t),box[4]+1,max(box[5],height)]
                    f=writers[name]
                    f.write(struct.pack("<fi",height,len(rings)))
                    for ring in rings:
                        points=ring[:-1] if ring[0]==ring[-1] else ring
                        f.write(struct.pack("<i",len(points)))
                        for x,y,*_ in points:f.write(struct.pack("<ii",round(x*1e6),round(y*1e6)))
        for name,f in writers.items():
            f.seek(0);f.write(struct.pack("<i",bounds[name][4]))
    finally:
        for f in writers.values():f.close()
    print(tile_id,sum(v[4] for v in bounds.values()),flush=True)
    return bounds

if __name__=="__main__":
    if (data/"grids.json").exists():
        g=json.loads((data/"grids.json").read_text(encoding="utf8"))["terrain"]
        west,north=g["west"],g["north"]
        east,south=west+g["cols"]*g["dx"],north-g["rows"]*g["dy"]
    dest.mkdir(parents=True,exist_ok=True)
    x0,y0=tile(west,north);x1,y1=tile(east,south)
    keys={"".join(str((x>>i&1)+2*(y>>i&1)) for i in reversed(range(9))) for x in range(x0,x1+1) for y in range(y0,y1+1)}
    with urlopen(catalog,timeout=60) as response:
        rows=csv.DictReader(io.StringIO(response.read().decode("utf-8-sig")))
        jobs={r["QuadKey"]:r["Url"] for r in rows if r["QuadKey"] in keys and r["Location"] in ("Turkey","Türkiye")}
    if jobs.keys()!=keys: raise ValueError("Incomplete tile catalog")
    boxes={}
    output=dest
    with TemporaryDirectory(dir=output,prefix=".download-") as work:
        dest=Path(work)
        with ThreadPoolExecutor(max_workers=4) as pool:
            for group in pool.map(fetch,sorted(jobs.items())):boxes.update(group)
        (dest/"index.json").write_text(json.dumps(boxes),encoding="utf8")
        for path in dest.glob("*.bin"):
            path.replace(output/path.name)
        (dest/"index.json").replace(output/"index.json")
    print(len(boxes),"buckets",sum(b[4] for b in boxes.values()),"footprints")
