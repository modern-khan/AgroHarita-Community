"""Route a spatially uniform 35 mm event on the native provincial HydroSHEDS grid."""
from pathlib import Path
import numpy as np
import rasterio as rio
from rasterio.vrt import WarpedVRT

def prepare(source,dest):
    with rio.open(source/"hidroloji/HydroSHEDS_dir_3s.tif") as ds:
        flow=ds.read(1)
        inside=flow!=ds.nodata
        with rio.open(source/"hidroloji/GCN250_ARCII.tif") as cn_source, WarpedVRT(cn_source,crs=ds.crs,transform=ds.transform,width=ds.width,height=ds.height) as grid:
            cn=grid.read(1,masked=True).astype("float64").filled(np.nan)
        retention=25400/cn-254
        excess=np.maximum(0,35-.2*retention)
        rain=np.divide(excess**2,excess+retention,out=np.zeros_like(excess),where=excess>0)
        rain[(cn<=0)|(cn>100)|~np.isfinite(cn)]=np.nan
        lat=np.deg2rad(ds.transform.f+(np.arange(ds.height)+.5)*ds.transform.e)
        f=1-.0066943799901413165*np.sin(lat)**2
        area=(6378137.**2*(1-.0066943799901413165)*np.cos(lat)/f**2
              *np.deg2rad(ds.transform.a)*np.deg2rad(-ds.transform.e))
        local=np.where(inside & np.isfinite(rain),rain*area[:,None]/1000,0).ravel()
        h,w=inside.shape
    target=np.full(flow.size,-1,"int32")
    for code,(dx,dy) in zip([1,2,4,8,16,32,64,128],[(1,0),(1,1),(0,1),(-1,1),(-1,0),(-1,-1),(0,-1),(1,-1)]):
        y,x=np.where(flow==code)
        ok=(x+dx>=0)&(x+dx<w)&(y+dy>=0)&(y+dy<h)
        y,x=y[ok],x[ok]
        ok=inside[y+dy,x+dx]
        y,x=y[ok],x[ok]
        target[y*w+x]=(y+dy)*w+x+dx
    counts=np.bincount(target[target>=0],minlength=flow.size).astype("int16")
    frontier=np.flatnonzero(inside.ravel() & (counts==0))
    routed=local.copy()
    visited=0
    while frontier.size:
        visited+=len(frontier)
        nxt=target[frontier]
        ok=nxt>=0
        np.add.at(routed,nxt[ok],routed[frontier[ok]])
        np.subtract.at(counts,nxt[ok],1)
        candidates=np.unique(nxt[ok])
        frontier=candidates[counts[candidates]==0]
    if visited!=inside.sum():raise ValueError("HydroSHEDS flow cycle")
    if not np.isclose(routed[(target<0)&inside.ravel()].sum(),local.sum(),rtol=1e-9):
        raise ValueError("Water balance failed")
    received=routed-local
    received[~inside.ravel()]=np.nan
    received.astype("<f4").tofile(dest/"incoming.bin")
    print("Routed cells",visited,"volume m3",round(local.sum()),flush=True)

if __name__=="__main__":
    from prepare import source,dest
    prepare(source,dest)
