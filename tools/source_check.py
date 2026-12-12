"""Check the offline pack against local source rasters without changing either."""
from pathlib import Path
import sys
import json
import numpy as np
import rasterio as rio
from rasterio.vrt import WarpedVRT
from rasterio.windows import Window
from prepare import source, dest, physical, check_grid, check_frost, dem_name, region_id

if len(sys.argv)>2:
    raise SystemExit("python tools/source_check.py [paket_klasörü]")
if len(sys.argv)==2:
    dest = Path(sys.argv[1]).resolve()

grids = json.loads((dest/'grids.json').read_text(encoding='utf-8'))
def load(name, grid, dtype='<f4'):
    g = grids[grid]
    return np.memmap(dest/(name+'.bin'), dtype=dtype, mode='r').reshape(-1,g['rows'],g['cols'])
def same(x,y):
    np.testing.assert_allclose(x, y, rtol=1e-6, atol=1e-6, equal_nan=True)

climate=load('climate','climate')
for k,var in enumerate(['tas','pr','pet','rsds','sfcWind','hurs']):
    for month in range(1,13):
        with rio.open(source/f'iklim/CHELSA_{var}_{month:02}_1981-2010_V.2.1.tif') as d:
            check_grid(d,grids['climate'],1)
            same(climate[k*12+month-1],physical(d)[0])
print('CHELSA 72 katman, ölçek, ofset, eksik değer ve koordinat dönüşümü geçti.')

chem=load('chemistry','chemistry')
with rio.open(source/'hidroloji/GCN250_ARCII.tif') as grid:
    check_grid(grid,grids['chemistry'],1)
    same(chem[2],physical(grid)[0])
    for k,var in enumerate(['nitrogen','cec']):
        total=0
        for name,weight in [('0-5',5),('5-15',10),('15-30',15)]:
            with rio.open(source/f'toprak/{var}_{name}cm_mean.tif') as d, WarpedVRT(
                d,crs=grid.crs,transform=grid.transform,width=grid.width,height=grid.height,nodata=-9999) as vrt:
                total+=physical(vrt)[0]*(weight/30)
        same(chem[k],total)
print('Azot, CEC ve eğri numarası tam ızgara karşılaştırması geçti.')

for name,dtype in [('dir','u1'),('acc','<u4')]:
    with rio.open(source/f'hidroloji/HydroSHEDS_{name}_3s.tif') as d:
        check_grid(d,grids['hydro'],1)
        np.testing.assert_array_equal(load(name,'hydro',dtype),d.read())
with rio.open(source/'hidroloji/GCN250Runoff_2021.tif') as d:
    check_grid(d,grids['runoff'],1)
    same(load('runoff','runoff'),physical(d))
print('Akış yönü, yukarı havza birikimi ve yüzey akışı kaynaklarla eşleşti.')

dt=[('z','<f4'),('s','<i2'),('a','<i2'),('p','<i2'),('c','<i2')]
terrain=load('terrain','terrain',dt)[0]
with rio.open(source/'topografya/egim_30m.tif') as grid:
    check_grid(grid,grids['terrain'],1)
    rng=np.random.default_rng(144)
    patches=[(rng.integers(0,grid.width-32),rng.integers(0,grid.height-32)) for _ in range(100)]
    for key,filename in [('z',dem_name),('s','topografya/egim_30m.tif'),
            ('a','topografya/baki_30m.tif'),('p','toprak/ph.h2o.tif'),('c','toprak/soc.tif')]:
        with rio.open(source/filename) as d, WarpedVRT(d,crs=grid.crs,transform=grid.transform,
                    width=grid.width,height=grid.height,dtype='float32',nodata=-32768) as vrt:
            for x,y in patches:
                actual=terrain[key][y:y+32,x:x+32]; expected=vrt.read(1,window=Window(x,y,32,32))
                if key=='s' and region_id!='TR-06':
                    valid=actual!=-32768; same(actual[valid],expected[valid])
                else: same(actual,expected)
print('Yükseklik, eğim, bakı, pH, organik karbon. 100 örnek pencerede 102.400 konum karşılaştırıldı.')

g=grids['frost']
frost=np.memmap(dest/'frost.bin',mode='r',dtype='<i2').reshape(g['rows'],g['cols'],-1)
first=0
for year in range(1990,2021):
    with rio.open(source/f'don/ERA5Land_Tmin_{year}.tif') as d:
        check_frost(d,g,year)
        np.testing.assert_array_equal(frost[:,:,first:first+d.count],d.read().transpose(1,2,0))
        first+=d.count
if first!=frost.shape[-1]:
    raise ValueError("Don arşivinin gün sayısı uyuşmuyor.")
moisture=load('moisture','frost')
for k,z in enumerate(['0_to_7cm','7_to_28cm','28_to_100cm']):
    series=[]
    for year in range(1991,2021):
        with rio.open(source/f'toprak_nemi/ERA5Land_{z}_{year}.tif') as d:
            check_grid(d,g,12)
            series.append(physical(d))
    same(moisture[12*k:12*k+12],np.mean(series,axis=0))
print('31 yıl günlük don arşivi ve üç derinlikte 30 yıllık nem ortalamaları geçti.')
