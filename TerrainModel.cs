using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Threading;

namespace AgroHarita {
public class Bounds {public double west,east,north,south;}
public class Centre {
    public double lat,lon;
    public static bool TryCoordinate(string value,double limit,out double degrees){
        return double.TryParse(value.Trim().Replace(',','.'),NumberStyles.AllowLeadingSign|NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture,out degrees)&&Math.Abs(degrees)<=limit;
    }
}
public class Region {public int width,height;public Bounds bbox;public Centre center;}
public class Crop {
    public string id,name_tr,scientific_name,season_type,yield_product;
    public int sowing_doy;
    public double root_depth_m,depletion_fraction_p,reference_yield_t_ha,ky_seasonal;
    public string reference_kind,root_source,ky_source;
    // Optional local cultivar scenario overrides; null = provisional group defaults.
    public double? gdd_base_c,gdd_target,initial_root_fraction,light_saturation;
    public Dictionary<string,double> stage_days,kc;
    public Ecology ecocrop;
    public override string ToString(){return name_tr;}
}
public class Ecology { public double temp_min_abs,temp_min_opt,temp_max_opt,temp_max_abs,kill_temp_c,ph_min_abs,ph_min_opt,ph_max_opt,ph_max_abs,max_slope_deg,waterlogging_tolerance; }
public class Catalog {public Crop[] crops;}
public class WeatherGrid {
    public int rows,cols; public double north,west,dx,dy;
    public bool synthetic;
    public int Size{get{return checked(rows*cols);}}
    public int Cell(double lat,double lon){
        int x=(int)Math.Floor((lon-west)/dx), y=(int)Math.Floor((north-lat)/dy);
        if(x<0||x>=cols||y<0||y>=rows)return -1;
        return y*cols+x;
    }
}
public struct CropDay {public int month,day; public double kc;}
public struct MonthStage {public int days; public double kcDays;}
public struct Result {public float score,et,response; public double water,thermal,soil,topo,completion;}
public struct RankedCrop {public int crop,rank; public Result period; public double seasonKgDa;}
public struct CropArea {public int count,shared,painted; public double shareWeight,seasonEtSum;}
public class Layer : IDisposable {
    public Bitmap image;
    public bool showUnderlay;
    public Viewport view; public int domain;
    public double averageScore;
    public int frostCells;
    public double frostPercent;
    public int[] classes=new int[4];
    public CropArea[] byCrop;
    public int missing,inactive,lakes,built,estimated,tiedCells,groupCells,fragileCells;
    public byte[] scoreClasses;
    // Optional categorical overlay. Zero = no suitable leader, otherwise crop index + 1.
    public byte[] displayedCrop,winnerCounts,fragile;
    public ushort[] pairs;
    public Dictionary<ushort,int> pairCounts=new Dictionary<ushort,int>();
    public void Dispose(){if(image!=null)image.Dispose();}
}
public partial class TerrainModel {
    // Read the environment only after the startup folder picker has finished.
    static TerrainModel(){}
    static readonly string Home=AppDomain.CurrentDomain.BaseDirectory;
    static readonly string External=Environment.GetEnvironmentVariable("AGROHARITA_DATA");
    public static readonly string Data=string.IsNullOrWhiteSpace(External)
        ? Path.Combine(Home,"demo-data") : Path.GetFullPath(External);
    public static readonly bool IsDemo=string.IsNullOrWhiteSpace(External)||File.Exists(Path.Combine(Data,"SYNTHETIC"));
    public static readonly string DemoLabel=IsDemo?"  •  DEMO (sentetik veriler)":"";
    // The bundled catalog and the selected geodata are read-only inputs.
    public static readonly string LocalCatalog=Path.Combine(Home,"crops.local.json");
    public static string CatalogPath {get{
        return Environment.GetEnvironmentVariable("AGROHARITA_DEFAULT_CATALOG")!="1" && File.Exists(LocalCatalog)
            ? LocalCatalog : Path.Combine(Home,"crops_tr.json");
    }}
    public static double Clamp(double x,double lo,double hi){return Math.Max(lo,Math.Min(x,hi));}
    static float[] ReadFloats(BinaryReader r,int n){var a=new float[n];Buffer.BlockCopy(r.ReadBytes(n*4),0,a,0,n*4);return a;}
    static float[] LoadArray(string name,int n){
        using(var r=new BinaryReader(File.OpenRead(Path.Combine(Data,name)))){
            if(r.BaseStream.Length!=4L*n)throw new InvalidDataException(name+" eksik veya bozuk.");
            return ReadFloats(r,n);
        }
    }
    double ClimateValue(int variable,int month,int cell){return weather[(12*variable+month)*grids["climate"].Size+cell];}
    public double WeatherAt(int variable,int month,int i){int cell=Index("climate",i);return cell<0?double.NaN:ClimateValue(variable,month,cell);}
    static readonly int[] MonthDays={31,28,31,30,31,30,31,31,30,31,30,31};
    static CropDay[] DaysFor(Crop c){
        var d=c.stage_days;var k=c.kc;var days=new List<CropDay>();
        int day=Math.Min(365,c.sowing_doy)-1,month=0;
        while(day>=MonthDays[month])day-=MonthDays[month++];
        double initial=d["ini"],midStart=initial+d["dev"],lateStart=midStart+d["mid"];
        for(int i=0;i<lateStart+d["late"];i++){
            double kc=k["ini"];
            if(i>=lateStart)kc=k["mid"]+(k["end"]-k["mid"])*(i-lateStart+.5)/d["late"];
            else if(i>=midStart)kc=k["mid"];
            else if(i>=initial)kc+=(k["mid"]-k["ini"])*(i-initial+.5)/d["dev"];
            days.Add(new CropDay{month=month,day=day,kc=kc});
            if(++day==MonthDays[month]){day=0;month=(month+1)%12;}
        }
        return days.ToArray();
    }
    static MonthStage[] CalendarFor(CropDay[] days){
        var months=new MonthStage[12];
        foreach(var d in days){months[d.month].days++;months[d.month].kcDays+=d.kc;}
        return months;
    }
    static double Suit(double v,double a,double b,double c,double d){
        if(v<=a||v>=d)return 0;if(v<b)return (v-a)/(b-a);if(v>c)return (d-v)/(d-c);return 1;
    }
}}
