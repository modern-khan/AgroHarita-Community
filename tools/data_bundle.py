"""Build or verify a LOCAL, core-only province ZIP. No upload; owner must review data rights.
The archive excludes satellite imagery, building geometry, raw files and private parcels.
"""
import argparse
import hashlib
import json
import re
from pathlib import Path
import zipfile
import tempfile
import os

CORE=("grids.json","boundary.json","terrain.bin","worldcover2021.bin.gz","climate.bin","chemistry.bin","runoff.bin",
      "moisture.bin","winter.bin","frost.bin","incoming.bin","acc.bin","dir.bin")
OPTIONAL=("region.json",)
def digest(stream):
    h=hashlib.sha256()
    for block in iter(lambda:stream.read(1024*1024),b""):h.update(block)
    return h.hexdigest()
def files(folder):
    if (folder/"SYNTHETIC").exists():raise ValueError("Real data expected")
    paths=[]
    for name in CORE+OPTIONAL:
        p=folder/name
        if name in OPTIONAL and not p.exists():continue
        if p.is_symlink() or not p.is_file() or not p.stat().st_size:raise ValueError("Missing/unsafe file: "+name)
        paths.append(p)
    return paths
def validate_sizes(folder):
    g=json.loads((folder/"grids.json").read_text(encoding="utf-8-sig"))
    def cells(name):
        a=g[name];r,c=a["rows"],a["cols"]
        if type(r)!=int or type(c)!=int or not 0<r*c<=2147483647 or r<=0 or c<=0:raise ValueError("Invalid grid: "+name)
        if a.get("synthetic"):raise ValueError("Synthetic grid")
        return r*c
    from datetime import date
    days=(date(2021,1,1)-date(1990,1,1)).days
    sizes={"terrain.bin":12*cells("terrain"),"climate.bin":72*4*cells("climate"),"chemistry.bin":3*4*cells("chemistry"),
           "runoff.bin":4*cells("runoff"),"moisture.bin":36*4*cells("frost"),"winter.bin":4*cells("frost"),
           "frost.bin":2*days*cells("frost"),"incoming.bin":4*cells("hydro"),"acc.bin":4*cells("hydro"),"dir.bin":cells("hydro")}
    for name,size in sizes.items():
        if (folder/name).stat().st_size!=size:raise ValueError("Grid size mismatch: "+name)
    if "satellite" in g:cells("satellite")
def build(folder,out,rights):
    if not rights:raise ValueError("Explicit --rights-reviewed required; read NOTICE.md first")
    if out.exists() or out.with_suffix(out.suffix+".sha256").exists():raise FileExistsError(out)
    paths=files(folder);validate_sizes(folder)
    notice=Path(__file__).resolve().parents[1]/"data"/"Kaynaklar.md"
    rights_note=Path(__file__).resolve().parents[1]/"NOTICE.md"
    out.parent.mkdir(parents=True,exist_ok=True)
    fd,temp=tempfile.mkstemp(dir=out.parent,suffix=".part");os.close(fd)
    try:
        with zipfile.ZipFile(temp,"w",compression=zipfile.ZIP_DEFLATED,compresslevel=3,allowZip64=True) as z:
            entries={}
            for p,name in [(p,p.name) for p in paths]+[(notice,"DATA_SOURCES.md"),(rights_note,"NOTICE.md")]:
                # Hash the archived bytes, not a separately read snapshot.
                z.write(p,name)
                with z.open(name) as s:entries[name]={"sha256":digest(s),"bytes":z.getinfo(name).file_size}
            z.writestr("MANIFEST.json",json.dumps({"format":1,"files":entries,"scope":"core only; no imagery or buildings"},indent=2))
        verify(Path(temp))
        os.replace(temp,out)
        with out.open("rb") as s:sha=digest(s)
        out.with_suffix(out.suffix+".sha256").write_text(sha+"  "+out.name+"\n",encoding="ascii")
        print("Local package:",out.name,sha)
    finally:
        if os.path.exists(temp):os.unlink(temp)
def verify(path):
    with zipfile.ZipFile(path) as z:
        names=z.namelist()
        allowed=set(CORE+OPTIONAL+("DATA_SOURCES.md","NOTICE.md","MANIFEST.json"))
        required=set(CORE+("DATA_SOURCES.md","NOTICE.md","MANIFEST.json"))
        if len(names)!=len(set(names)) or set(names)-allowed or required-set(names):
            raise ValueError("Unexpected, missing or duplicate archive files")
        if z.getinfo("MANIFEST.json").file_size>65536:raise ValueError("Manifest too large")
        m=json.loads(z.read("MANIFEST.json"))
        if m.get("format")!=1 or set(m["files"])!=set(names)-{"MANIFEST.json"}:raise ValueError("Manifest mismatch")
        for name,meta in m["files"].items():
            if z.getinfo(name).file_size!=meta["bytes"]:raise ValueError("Length mismatch: "+name)
            with z.open(name) as s:
                if digest(s)!=meta["sha256"]:raise ValueError("SHA256 mismatch: "+name)
    print("Archive integrity OK (not a licence or scientific validation)")
def main():
    p=argparse.ArgumentParser(description=__doc__)
    sub=p.add_subparsers(dest="command",required=True)
    b=sub.add_parser("build");b.add_argument("folder",type=Path);b.add_argument("output",type=Path);b.add_argument("--rights-reviewed",action="store_true")
    v=sub.add_parser("verify");v.add_argument("archive",type=Path)
    a=p.parse_args()
    if a.command=="build":build(a.folder.resolve(),a.output.resolve(),a.rights_reviewed)
    else:verify(a.archive)
if __name__=="__main__":main()
