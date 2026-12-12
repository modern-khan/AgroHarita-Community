using System;
using System.Collections.Generic;
using System.IO;

namespace AgroHarita {
public partial class TerrainModel {
    public byte FrostWindow(int i,int firstDay,int lastDay,double threshold){
        return frost.Window(Index("frost",i),firstDay,lastDay,threshold);
    }
}
// Results are counts of years with at least one threshold event.
// Index 12 is the complete season ending in the reference year.
public sealed class FrostProfile {
    public const byte Outside=255;
    internal readonly byte[] counts;
    internal FrostProfile(int cells){counts=new byte[cells*13];}
    public byte Hits(int grid,int month){return counts[grid*13+(month<0?12:month)];}
}
public sealed class FrostHistory {
    public const int FirstYear=1991, LastYear=2020, Years=LastYear-FirstYear+1;
    readonly int Cells;
    static readonly DateTime Start=new DateTime(FirstYear-1,1,1);
    internal static readonly int Days=(new DateTime(LastYear+1,1,1)-Start).Days;
    readonly short[] minima;
    readonly bool[] complete;
    readonly Dictionary<Tuple<Crop,int>,FrostProfile> profiles=new Dictionary<Tuple<Crop,int>,FrostProfile>();
    public FrostHistory(string path,int cells){
        Cells=cells; minima=new short[Cells*Days];
        byte[] raw=File.ReadAllBytes(path);
        if(raw.Length!=minima.Length*2)throw new InvalidDataException("Don sıcaklık arşivinin boyutu geçersiz.");
        Buffer.BlockCopy(raw,0,minima,0,raw.Length);
        complete=new bool[Cells];
        for(int g=0;g<Cells;g++){
            complete[g]=true;
            for(int d=0;d<Days;d++)if(minima[g*Days+d]==short.MinValue){complete[g]=false;break;}
        }
    }
    // Inclusive 365-day calendar, using the ending year for windows crossing December.
    public byte Window(int grid,int firstDay,int lastDay,double threshold){
        if(firstDay<1||firstDay>365||lastDay<1||lastDay>365||!(threshold>=-50&&threshold<=10))
            throw new ArgumentOutOfRangeException();
        if(grid<0||grid>=Cells||!complete[grid])return FrostProfile.Outside;
        var from=new DateTime(2001,1,1).AddDays(firstDay-1);
        var to=new DateTime(2001,1,1).AddDays(lastDay-1);
        byte hits=0;
        int limit=(int)Math.Round(100*threshold);
        for(int y=FirstYear;y<=LastYear;y++){
            int a=(new DateTime(firstDay>lastDay?y-1:y,from.Month,from.Day)-Start).Days;
            int b=(new DateTime(y,to.Month,to.Day)-Start).Days;
            if(to.Month==2&&to.Day==28&&DateTime.IsLeapYear(y))b++;
            for(int d=a;d<=b;d++)if(minima[grid*Days+d]<=limit){hits++;break;}
        }
        return hits;
    }
    public FrostProfile Profile(Crop crop,int threshold){
        var key=Tuple.Create(crop,threshold);
        lock(profiles){
            FrostProfile cached;
            if(!profiles.TryGetValue(key,out cached)){cached=Calculate(crop,threshold);profiles.Add(key,cached);}
            return cached;
        }
    }
    FrostProfile Calculate(Crop crop,int threshold){
        var profile=new FrostProfile(Cells);
        int start=crop==null?0:Math.Min(365,crop.sowing_doy)-1;
        int length=365;
        if(crop!=null){
            var stages=crop.stage_days;
            length=(int)Math.Min(365,Math.Ceiling(stages["ini"]+stages["dev"]+stages["mid"]+stages["late"]));
        }
        bool wraps=start+length>365;
        var months=new int[Days];var calendarYears=new int[Days];var harvestYears=new int[Days];
        var inCalendar=new bool[12];
        for(int d=0;d<Days;d++){
            DateTime date=Start.AddDays(d);
            // Apply the catalog's 365-day calendar. Feb 29 shares Feb 28's stage.
            int doy=date.DayOfYear-1;
            if(DateTime.IsLeapYear(date.Year)&&doy>=59)doy--;
            months[d]=((doy-start+365)%365)<length?date.Month-1:-1;
            if(months[d]>=0)inCalendar[months[d]]=true;
            calendarYears[d]=date.Year-FirstYear;
            harvestYears[d]=calendarYears[d]+(wraps&&doy>=start?1:0);
        }
        for(int g=0;g<Cells;g++){
            int offset=g*13;
            if(!complete[g]){for(int m=0;m<13;m++)profile.counts[offset+m]=FrostProfile.Outside;continue;}
            var seen=new bool[Years*13];
            for(int d=0;d<Days;d++){
                int m=months[d];
                if(m<0||minima[g*Days+d]>threshold*100)continue;
                int y=calendarYears[d],harvest=harvestYears[d];
                if(y>=0)seen[y*13+m]=true;
                if(harvest>=0&&harvest<Years)seen[harvest*13+12]=true;
            }
            for(int y=0;y<Years;y++)for(int m=0;m<13;m++)if(seen[y*13+m])profile.counts[offset+m]++;
            for(int m=0;m<12;m++)if(!inCalendar[m])profile.counts[offset+m]=FrostProfile.Outside;
        }
        return profile;
    }
}
}
