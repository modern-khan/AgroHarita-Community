using System;
using System.IO;
using System.Web.Script.Serialization;

namespace AgroHarita {
// One province per process. Old Ankara packages need no migration.
public sealed class RegionPackages {
    public string id,name;
    public bool study_area,open_ankara;
    public bool LocalD8{get{return study_area||open_ankara;}}
    public double center_lat,center_lon;
    public bool IsAnkara{get{return id=="TR-06";}}
    public static RegionPackages Load(string folder,bool demo){
        string path=Path.Combine(folder,"region.json");
        if(!File.Exists(path))return new RegionPackages{id="TR-06",name="Ankara",center_lat=40.0776,center_lon=32.655701};
        if(demo)throw new InvalidDataException("Sentetik paket bölge manifesti içeremez.");
        if(new FileInfo(path).Length>16000)throw new InvalidDataException("Bölge manifesti çok büyük.");
        RegionPackages r;
        try{r=new JavaScriptSerializer().Deserialize<RegionPackages>(File.ReadAllText(path));}
        catch(Exception ex){throw new InvalidDataException("region.json okunamadı.",ex);}
        int code;
        if(r==null||r.id==null||r.id.Length!=5||!r.id.StartsWith("TR-",StringComparison.Ordinal)||
            !int.TryParse(r.id.Substring(3),out code)||code<1||code>81||r.id!="TR-"+code.ToString("00")||
            string.IsNullOrWhiteSpace(r.name)||r.name.Length>80||!(r.center_lat>=35&&r.center_lat<=43&&r.center_lon>=25&&r.center_lon<=45))
            throw new InvalidDataException("region.json il kodu, adı veya merkezi geçersiz.");
        if(r.open_ankara&&(!r.IsAnkara||r.study_area))
            throw new InvalidDataException("Ankara açık veri paketi il koduyla uyuşmuyor.");
        return r;
    }
    public static void SelfTest(){
        string folder=Path.Combine(Path.GetTempPath(),"agro-region-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try{
            if(!Load(folder,false).IsAnkara)throw new Exception("legacy Ankara");
            string path=Path.Combine(folder,"region.json");
            File.WriteAllText(path,@"{""id"":""TR-42"",""name"":""Konya"",""center_lat"":37.87,""center_lon"":32.49}");
            var r=Load(folder,false);
            if(r.IsAnkara||r.name!="Konya"||Math.Abs(r.center_lat-37.87)>1e-9)throw new Exception("province metadata");
            bool reject=false;try{Load(folder,true);}catch(InvalidDataException){reject=true;}
            if(!reject)throw new Exception("synthetic region isolation");
            File.WriteAllText(path,@"{""id"":""TR-99"",""name"":""Invalid"",""center_lat"":40,""center_lon"":32}");
            reject=false;try{Load(folder,false);}catch(InvalidDataException){reject=true;}
            if(!reject)throw new Exception("province code validation");
        }finally{Directory.Delete(folder,true);}
    }
}
}
