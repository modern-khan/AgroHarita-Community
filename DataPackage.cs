using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace AgroHarita {
// Validate geometry and byte counts before allocating arrays or mapping the DEM.
public static class DataPackage {
    static readonly string[] Required={"terrain","hydro","chemistry","climate","frost","runoff","satellite"};

    static void CheckFile(string folder,string name,long bytes=0){
        var file=new FileInfo(Path.Combine(folder,name));
        if(!file.Exists)throw new InvalidDataException("Veri paketinde eksik dosya: "+name);
        if(file.Length==0||(bytes>0&&bytes!=file.Length)||(name!="terrain.bin"&&file.Length>int.MaxValue))
            throw new InvalidDataException(name+" dosyasının boyutu ızgarayla uyuşmuyor. Veri paketini kontrol edin.");
    }
    static T Read<T>(string path) where T:class {
        var file=new FileInfo(path);
        if(!file.Exists||file.Length==0||file.Length>8000000)
            throw new InvalidDataException(file.Name+" bulunamadı, boş veya boyutu sınırı aşıyor.");
        try{
            var parsed=new JavaScriptSerializer{MaxJsonLength=8000000}.Deserialize<T>(File.ReadAllText(path));
            if(parsed!=null)return parsed;
        }catch(ArgumentException e){throw new InvalidDataException(file.Name+" okunamadı. JSON biçimini kontrol edin.",e);}
        catch(InvalidOperationException e){throw new InvalidDataException(file.Name+" okunamadı. JSON yapısını kontrol edin.",e);}
        throw new InvalidDataException(file.Name+" geçerli bir kayıt içermiyor.");
    }
    public static Dictionary<string,WeatherGrid> Validate(string folder,bool demo){
        if(!Directory.Exists(folder))throw new InvalidDataException("Veri klasörü bulunamadı. Klasör yolunu kontrol edin.");
        var grids=Read<Dictionary<string,WeatherGrid>>(Path.Combine(folder,"grids.json"));
        var region=RegionPackages.Load(folder,demo);
        bool marker=File.Exists(Path.Combine(folder,"SYNTHETIC"));
        if(demo!=marker)
            throw new InvalidDataException("Demo ve Ankara verileri karışmış. Örnek için demo.bat, il için ankara.bat kullanın.");
        foreach(string name in Required){
            if(name=="satellite"&&!grids.ContainsKey(name)&&!demo&&!Directory.Exists(Path.Combine(folder,"uydu")))continue;
            WeatherGrid g;
            if(!grids.TryGetValue(name,out g)||g==null||g.rows<=0||g.cols<=0||(long)g.rows*g.cols>int.MaxValue
                ||!(g.dx>0&&g.dy>0&&g.west>=-180&&g.north<=90&&g.west+g.cols*g.dx<=180&&g.north-g.rows*g.dy>=-90)
                ||g.Cell(region.center_lat,region.center_lon)<0)
                throw new InvalidDataException("grids.json içinde eksik veya geçersiz bölge ızgarası: "+name);
            if(g.synthetic&&!demo)
                throw new InvalidDataException("Sentetik ızgara Ankara verisi olarak açılamaz: "+name);
        }
        var terrain=grids["terrain"];
        if(Math.Abs(terrain.dx*3600-1)>1e-7||Math.Abs(terrain.dy*3600-1)>1e-7)
            throw new InvalidDataException("Arazi ızgarası WGS84 üzerinde 1 yay saniyesi aralıklı olmalı.");
        CheckFile(folder,"boundary.json");
        CheckFile(folder,"worldcover2021.bin.gz");
        CheckFile(folder,"terrain.bin",12L*terrain.Size);
        CheckFile(folder,"climate.bin",72L*4*grids["climate"].Size);
        CheckFile(folder,"chemistry.bin",3L*4*grids["chemistry"].Size);
        CheckFile(folder,"runoff.bin",4L*grids["runoff"].Size);
        int frost=grids["frost"].Size,hydro=grids["hydro"].Size;
        CheckFile(folder,"frost.bin",2L*FrostHistory.Days*frost);
        CheckFile(folder,"moisture.bin",36L*4*frost);
        CheckFile(folder,"winter.bin",4L*frost);
        CheckFile(folder,"incoming.bin",4L*hydro);
        CheckFile(folder,"acc.bin",4L*hydro);
        CheckFile(folder,"dir.bin",hydro);
        return grids;
    }
    public static double[][][] Boundary(string folder){
        var rings=Read<double[][][]>(Path.Combine(folder,"boundary.json"));
        if(rings.Length==0||rings.Any(r=>r==null||r.Length<3||r.Any(p=>p==null||p.Length<2||
                !(Math.Abs(p[0])<=180&&Math.Abs(p[1])<=90))))
            throw new InvalidDataException("boundary.json geçerli bir WGS84 sınır poligonu içermiyor.");
        return rings;
    }
    public static Crop[] Catalogue(string path){
        var plants=Read<Catalog>(path).crops;
        TerrainModel.ValidateCrops(plants);
        return plants;
    }
}}
