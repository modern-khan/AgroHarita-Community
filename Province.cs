using System;
using System.IO;
using System.IO.Compression;
using System.IO.MemoryMappedFiles;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;

namespace AgroHarita {
public sealed class GreenhouseScenario {
    public readonly double meanTemperatureOffset, lightFraction;
    public GreenhouseScenario(double degrees,int lightPercent){
        if(!(degrees>=-5 && degrees<=15))throw new ArgumentOutOfRangeException("degrees");
        if(lightPercent<10||lightPercent>100)throw new ArgumentOutOfRangeException("lightPercent");
        meanTemperatureOffset=degrees;lightFraction=lightPercent/100.0;
    }
}
[StructLayout(LayoutKind.Sequential,Pack=1)]
public struct ReliefSample { public float elevation; public short slope,aspect,ph,soc; }

// The operating system pages terrain from disk as the user navigates.
public unsafe sealed class TerrainFile : IDisposable {
    readonly MemoryMappedFile file;
    readonly MemoryMappedViewAccessor view;
    readonly int length;
    byte* address;
    public TerrainFile(string path,int cells){
        length=cells;
        if(new FileInfo(path).Length!=(long)cells*sizeof(ReliefSample))throw new InvalidDataException("Arazi paketi eksik.");
        // Independent local windows may read the same immutable terrain pack.
        var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
        try{file=MemoryMappedFile.CreateFromFile(stream,null,0,MemoryMappedFileAccess.Read,
            HandleInheritability.None,false);}
        catch{stream.Dispose();throw;}
        view=file.CreateViewAccessor(0,0,MemoryMappedFileAccess.Read);
        view.SafeMemoryMappedViewHandle.AcquirePointer(ref address);
    }
    public ReliefSample this[int i]{get{
        if((uint)i>=(uint)length)throw new ArgumentOutOfRangeException("i");
        if(address==null)throw new ObjectDisposedException("TerrainFile");
        return ((ReliefSample*)address)[i];
    }}
    public void Dispose(){if(address==null)return;view.SafeMemoryMappedViewHandle.ReleasePointer();address=null;view.Dispose();file.Dispose();}
}
public struct Viewport {
    public double x,y,width,height;
    public int cols,rows;
    public int screenWidth,screenHeight;
}
public struct Site {
    public int climate,frost;
    public double cn,light,slope,ph,twi,cold;
    internal Drivers[] drivers;
    public bool valid;
    public bool estimated;
}
public enum LandType { Other, Cropland, Built, Water }
[Flags] public enum SoilEstimate { None=0, Ph=1, Carbon=2, Nitrogen=4, Cec=8, Curve=16 }
public struct SoilValues {
    public double ph,carbon,nitrogen,cec,cn;
    public SoilEstimate estimated;
    public SoilEstimate Missing{
        get{
            var flags=SoilEstimate.None;
            if(double.IsNaN(ph))flags|=SoilEstimate.Ph;
            if(double.IsNaN(carbon))flags|=SoilEstimate.Carbon;
            if(double.IsNaN(nitrogen))flags|=SoilEstimate.Nitrogen;
            if(double.IsNaN(cec))flags|=SoilEstimate.Cec;
            if(double.IsNaN(cn))flags|=SoilEstimate.Curve;
            return flags;
        }
    }
    public static string Fields(SoilEstimate flags){
        var fields=new List<string>();
        if((flags&SoilEstimate.Ph)!=0)fields.Add("pH");
        if((flags&SoilEstimate.Carbon)!=0)fields.Add("organik karbon");
        if((flags&SoilEstimate.Nitrogen)!=0)fields.Add("azot");
        if((flags&SoilEstimate.Cec)!=0)fields.Add("katyon değişim kapasitesi");
        if((flags&SoilEstimate.Curve)!=0)fields.Add("akış eğri numarası");
        return string.Join(", ",fields.ToArray());
    }
}
public partial class TerrainModel {
    public readonly Region region;
    public readonly RegionPackages package;
    public readonly Crop[] crops;
    public readonly Dictionary<string,WeatherGrid> grids;
    public readonly TerrainFile terrain;
    readonly double[][][] polygon;
    readonly byte[] provinceMask;
    readonly byte[] land;
    readonly int landStride;
    readonly float[] chemistry,weather,normalRunoff,moisture,winter,incoming;
    readonly uint[] accumulation;
    readonly byte[] direction;
    readonly FrostHistory frost;
    readonly CropDay[][] days;
    readonly MonthStage[][] calendars;
    readonly int[] seasonDays;
    public TerrainModel(){
        grids=DataPackage.Validate(Data,IsDemo);
        package=RegionPackages.Load(Data,IsDemo);
        var g=grids["terrain"];
        region=new Region{width=g.cols,height=g.rows,bbox=new Bounds{west=g.west+g.dx/2,north=g.north-g.dy/2},
            center=new Centre{lon=package.center_lon,lat=package.center_lat}};
        polygon=DataPackage.Boundary(Data);
        if(!Contains(package.center_lat,package.center_lon))throw new InvalidDataException("Paket merkezi sınır poligonu dışında.");
        if(package.open_ankara)provinceMask=BuildProvinceMask();
        crops=DataPackage.Catalogue(CatalogPath);
        cropColours=CropPalette.Create(crops);
        terrain=new TerrainFile(Path.Combine(Data,"terrain.bin"),g.Size);
        landStride=(g.cols+3)/4;land=new byte[landStride*g.rows];
        using(var packed=File.OpenRead(Path.Combine(Data,"worldcover2021.bin.gz")))
        using(var decoder=new GZipStream(packed,CompressionMode.Decompress)){
            int read=0,n;
            while(read<land.Length && (n=decoder.Read(land,read,land.Length-read))>0)read+=n;
            if(read!=land.Length||decoder.ReadByte()!=-1)throw new InvalidDataException("Arazi örtüsü paketinin boyutu geçersiz.");
        }
        weather=LoadArray("climate.bin",grids["climate"].Size*72);
        chemistry=LoadArray("chemistry.bin",grids["chemistry"].Size*3);
        normalRunoff=LoadArray("runoff.bin",grids["runoff"].Size);
        moisture=LoadArray("moisture.bin",grids["frost"].Size*36);
        winter=LoadArray("winter.bin",grids["frost"].Size);
        frost=new FrostHistory(Path.Combine(Data,"frost.bin"),grids["frost"].Size);
        int h=grids["hydro"].Size;
        incoming=LoadArray("incoming.bin",h);
        accumulation=new uint[h];
        byte[] raw=File.ReadAllBytes(Path.Combine(Data,"acc.bin"));
        if(raw.Length!=h*4)throw new InvalidDataException("Akış birikimi dosyası eksik.");
        Buffer.BlockCopy(raw,0,accumulation,0,raw.Length);
        direction=File.ReadAllBytes(Path.Combine(Data,"dir.bin"));
        if(direction.Length!=h)throw new InvalidDataException("Akış yönü dosyası eksik.");
        days=crops.Select(DaysFor).ToArray();
        calendars=days.Select(CalendarFor).ToArray();
        seasonDays=days.Select(d=>d.Length).ToArray();
        PrepareWeather();
    }
    public double Lat(int i){return region.bbox.north-(i/region.width)/3600.0;}
    public double Lon(int i){return region.bbox.west+(i%region.width)/3600.0;}
    internal System.Drawing.Drawing2D.GraphicsPath MapBoundary(){
        var path=new System.Drawing.Drawing2D.GraphicsPath();
        var grid=grids["terrain"];
        foreach(var ring in polygon){
            var points=ring.Select(p=>new PointF((float)((p[0]-grid.west)/(grid.cols*grid.dx)),
                (float)((grid.north-p[1])/(grid.rows*grid.dy)))).ToArray();
            if(points.Length>=3)path.AddPolygon(points);
        }
        return path;
    }
    public bool Contains(double lat,double lon){
        bool inside=false;
        foreach(var ring in polygon){
            var a=ring[ring.Length-1];
            foreach(var b in ring){
                if((a[1]>lat)!=(b[1]>lat)&&lon<(b[0]-a[0])*(lat-a[1])/(b[1]-a[1])+a[0])inside=!inside;
                a=b;
            }
        }
        return inside;
    }
    // Build an in-memory overlay. No source raster is clipped to the separate OSM database.
    byte[] BuildProvinceMask(){
        int w=region.width,h=region.height;
        var rows=new List<double>[h];
        for(int i=0;i<h;i++)rows[i]=new List<double>();
        foreach(var ring in polygon){
            var a=ring[ring.Length-1];
            foreach(var b in ring){
                if(a[1]!=b[1]){
                    int top=Math.Max(0,(int)Math.Floor((region.bbox.north-Math.Max(a[1],b[1]))*3600)-1);
                    int bottom=Math.Min(h-1,(int)Math.Ceiling((region.bbox.north-Math.Min(a[1],b[1]))*3600)+1);
                    for(int y=top;y<=bottom;y++){
                        double lat=Lat(y*w);
                        if((a[1]>lat)!=(b[1]>lat))
                            rows[y].Add((b[0]-a[0])*(lat-a[1])/(b[1]-a[1])+a[0]);
                    }
                }
                a=b;
            }
        }
        var mask=new byte[((long)w*h+7)/8];
        for(int y=0;y<h;y++){
            var xs=rows[y];xs.Sort();
            if(xs.Count%2!=0)throw new InvalidDataException("İl sınırı kapalı bir alan oluşturmuyor.");
            for(int i=0;i<xs.Count;i+=2){
                int left=Math.Max(0,(int)Math.Ceiling((xs[i]-region.bbox.west)*3600));
                int right=Math.Min(w,(int)Math.Ceiling((xs[i+1]-region.bbox.west)*3600));
                for(int q=y*w+left,end=y*w+right;q<end;q++)mask[q>>3]|=(byte)(1<<(q&7));
            }
        }
        return mask;
    }
    public bool Inside(int i){
        return i>=0&&i<grids["terrain"].Size&&(provinceMask==null||(provinceMask[i>>3]&(1<<(i&7)))!=0)&&terrain[i].slope>=0;
    }
    public LandType LandAt(int i){
        int x=i%region.width;
        return (LandType)((land[(i/region.width)*landStride+x/4]>>((x%4)*2))&3);
    }
    int Index(string name,int i){return grids[name].Cell(Lat(i),Lon(i));}
    public double Elevation(int i){return terrain[i].elevation;}
    static double Scaled(short v){return v<0?double.NaN:v*.1;}
    public double Slope(int i){return Scaled(terrain[i].slope);}
    public double Aspect(int i){return Scaled(terrain[i].aspect);}
    public double Ph(int i){return Scaled(terrain[i].ph);}
    public double Carbon(int i){return Scaled(terrain[i].soc);}
    public double Chemistry(int i,int band){int j=Index("chemistry",i);return j<0?double.NaN:chemistry[band*grids["chemistry"].Size+j];}
    // Search original samples only. Offsets are ordered by distance at Ankara's latitude.
    static readonly Point[] Near={new Point(-1,0),new Point(1,0),new Point(0,-1),new Point(0,1),
        new Point(-1,-1),new Point(1,-1),new Point(-1,1),new Point(1,1),
        new Point(-2,0),new Point(2,0),new Point(0,-2),new Point(0,2)};
    public SoilValues SoilAt(int i,double? lab){
        var sample=terrain[i];var g=grids["chemistry"];int j=Index("chemistry",i),size=g.Size;
        var s=new SoilValues{ph=lab??Scaled(sample.ph),carbon=Scaled(sample.soc),
            nitrogen=j<0?double.NaN:chemistry[j],cec=j<0?double.NaN:chemistry[size+j],cn=j<0?double.NaN:chemistry[2*size+j]};
        if(LandAt(i)!=LandType.Cropland)return s;
        if(double.IsNaN(s.ph+s.carbon)){
            int x=i%region.width,y=i/region.width;
            foreach(var offset in Near){
                int xx=x+offset.X,yy=y+offset.Y;
                if(xx<0||xx>=region.width||yy<0||yy>=region.height)continue;
                int donor=yy*region.width+xx;
                if(LandAt(donor)!=LandType.Cropland)continue;
                if(!Inside(donor))continue;
                var d=terrain[donor];
                if(double.IsNaN(s.ph)&&d.ph>=0){s.ph=Scaled(d.ph);s.estimated|=SoilEstimate.Ph;}
                if(double.IsNaN(s.carbon)&&d.soc>=0){s.carbon=Scaled(d.soc);s.estimated|=SoilEstimate.Carbon;}
                if(!double.IsNaN(s.ph+s.carbon))break;
            }
        }
        if(j>=0&&double.IsNaN(s.nitrogen+s.cec+s.cn)){
            int x=j%g.cols,y=j/g.cols;
            foreach(var offset in Near){
                int xx=x+offset.X,yy=y+offset.Y;
                if(xx<0||xx>=g.cols||yy<0||yy>=g.rows)continue;
                int t=grids["terrain"].Cell(g.north-(yy+.5)*g.dy,g.west+(xx+.5)*g.dx);
                if(!Inside(t)||LandAt(t)!=LandType.Cropland)continue;
                int d=yy*g.cols+xx;
                if(double.IsNaN(s.nitrogen)&&!float.IsNaN(chemistry[d])){s.nitrogen=chemistry[d];s.estimated|=SoilEstimate.Nitrogen;}
                if(double.IsNaN(s.cec)&&!float.IsNaN(chemistry[size+d])){s.cec=chemistry[size+d];s.estimated|=SoilEstimate.Cec;}
                if(double.IsNaN(s.cn)&&!float.IsNaN(chemistry[2*size+d])){s.cn=chemistry[2*size+d];s.estimated|=SoilEstimate.Curve;}
                if(!double.IsNaN(s.nitrogen+s.cec+s.cn))break;
            }
        }
        return s;
    }
    public double Runoff(int i){int j=Index("runoff",i);return j<0?double.NaN:normalRunoff[j];}
    public double Incoming(int i){int j=Index("hydro",i);return j<0?double.NaN:incoming[j];}
    public double Moisture(int i,int depth,int month){int j=Index("frost",i);return j<0?double.NaN:moisture[(12*depth+month)*grids["frost"].Size+j];}
    public double StormRunoff(double cn){return EventRunoff(35,cn);}
    public double Twi(int i){
        int j=Index("hydro",i);
        if(j<0||accumulation[j]==uint.MaxValue)return double.NaN;
        double width=92.7*Math.Sqrt(Math.Cos(Lat(i)*Math.PI/180));
        return Math.Log((1.0+accumulation[j])*width/Math.Max(.001,Math.Tan(Slope(i)*Math.PI/180)));
    }
    static readonly byte[] FlowCodes={1,2,4,8,16,32,64,128};
    public PointF[] Trace(int i){
        var hg=grids["hydro"];var tg=grids["terrain"];
        int j=Index("hydro",i);var seen=new HashSet<int>();var points=new List<PointF>();
        int[] dx={1,1,0,-1,-1,-1,0,1},dy={0,1,1,1,0,-1,-1,-1};
        while(j>=0&&seen.Add(j)){
            int x=j%hg.cols,y=j/hg.cols,code=direction[j];
            if(code==255)break;
            points.Add(new PointF((float)((hg.west+(x+.5)*hg.dx-tg.west)/(tg.cols*tg.dx)),
                (float)((tg.north-hg.north+(y+.5)*hg.dy)/(tg.rows*tg.dy))));
            int k=Array.IndexOf(FlowCodes,(byte)code);
            if(k<0)break;
            x+=dx[k];y+=dy[k];if(x<0||x>=hg.cols||y<0||y>=hg.rows)break;
            j=y*hg.cols+x;
        }
        return points.ToArray();
    }
    Site ReadSite(int i,double? lab){
        var s=new Site{frost=-1,climate=-1};
        if(!Inside(i))return s;
        s.climate=Index("climate",i);s.frost=Index("frost",i);
        if(s.climate<0||!weatherValid[s.climate]||s.frost<0||LandAt(i)==LandType.Water||LandAt(i)==LandType.Built)return s;
        var r=terrain[i];var soil=SoilAt(i,lab);
        s.estimated=(soil.estimated&(SoilEstimate.Ph|SoilEstimate.Curve))!=0;
        s.slope=Scaled(r.slope);s.ph=soil.ph;s.cold=winter[s.frost];s.twi=Twi(i);s.cn=soil.cn;
        double slopeRad=s.slope*Math.PI/180,aspectRad=(r.aspect<0?0:r.aspect*.1)*Math.PI/180;
        s.light=Clamp(.55+.55*(Math.Cos(slopeRad)+Math.Sin(slopeRad)*Math.Cos(315*Math.PI/180-aspectRad))/Math.Sqrt(2),.70,1.08);
        s.valid=s.ph>0&&s.ph<=14&&s.cn>0&&s.cn<=100&&!double.IsNaN(s.cold);
        return s;
    }
    public bool Available(int i,double? ph){return ReadSite(i,ph).valid;}
    public Result Evaluate(int i,int k,bool irrigated,double? ph,GreenhouseScenario cover=null){
        return ForPeriod(i,k,-1,irrigated,ph,cover)??new Result{score=float.NaN,response=float.NaN,et=float.NaN};
    }
    public Result? ForPeriod(int i,int k,int month,bool irr,double? ph,GreenhouseScenario cover=null){return Period(ReadSite(i,ph),k,month,irr,cover);}
    public double? MonthScore(int i,int k,int m,bool irr,double? ph,GreenhouseScenario cover=null){var r=ForPeriod(i,k,m,irr,ph,cover);return r.HasValue?(double?)r.Value.score:null;}
    public RankedCrop[] TopThree(int i,int month,bool irrigated,double? ph,GreenhouseScenario cover=null){
        return RankedAt(i,month,irrigated,ph,cover,3);
    }
    public const float RecommendationThreshold=35;
    public RankedCrop[] RankedAt(int i,int month,bool irrigated,double? ph,GreenhouseScenario cover=null,int limit=6,bool includeBelowThreshold=false){
        if(!Inside(i))return new RankedCrop[0];
        var site=ReadSite(i,ph);
        site.drivers=Group(site,CacheFor(month,irrigated,cover));
        var candidates=new List<RankedCrop>();
        if(site.valid)for(int k=0;k<crops.Length;k++){
            var r=Period(site,k,month,irrigated,cover);
            if(r.HasValue&&r.Value.score>=(includeBelowThreshold?0:RecommendationThreshold))
                candidates.Add(new RankedCrop{crop=k,period=r.Value});
        }
        // Primary minimum stays unchanged. A rounded geometric mean resolves only primary ties.
        var winners=candidates.OrderByDescending(c=>c.period.score).ThenByDescending(v=>ScientificScenarios.Secondary(v.period)).ThenBy(v=>crops[v.crop].id,StringComparer.Ordinal).Take(limit).ToArray();
        for(int n=0;n<winners.Length;n++){
            winners[n].rank=n>0&&ScientificScenarios.Compare(winners[n-1].period,winners[n].period)==0?winners[n-1].rank:n+1;
            int id=winners[n].crop;
            // The comparison column always reports the season, even in a low-scoring month.
            winners[n].seasonKgDa=Maximum(i,id,ph,cover)>0
                ?KgDa(i,id,ph,cover,month<0?winners[n].period:Evaluate(i,id,irrigated,ph,cover))
                :double.NaN;
        }
        return winners;
    }
    public int Best(int i,int selected,int month,bool irr,double? ph,GreenhouseScenario cover=null){
        var site=ReadSite(i,ph);
        if(selected>=0)return Period(site,selected,month,irr,cover).HasValue?selected:-1;
        var ranked=RankedAt(i,month,irr,ph,cover,1);
        return ranked.Length==0?-1:ranked[0].crop;
    }
    // Include low scores here to distinguish an unsuitable site from an inactive calendar.
    int CollectWinners(Site s,int month,bool irr,GreenhouseScenario cover,int[] winners,Result[] results){
        int count=0;Result high=default(Result);
        for(int k=0;k<crops.Length;k++){
            results[k]=default(Result);
            var r=Period(s,k,month,irr,cover);
            if(!r.HasValue||float.IsNaN(r.Value.score))continue;
            results[k]=r.Value;
            int cmp=count==0?1:ScientificScenarios.Compare(r.Value,high);
            if(cmp<0)continue;
            if(cmp>0){high=r.Value;count=0;}
            winners[count++]=k;
        }
        return count;
    }
    // A discrete stress test, not a probability or confidence interval.
    static readonly double[] PhShifts={0,-.1,.1,-.3,.3};
    bool Fragile(Site site,int first,Result[] results){
        foreach(double shift in PhShifts){
            double ph=site.ph+shift;
            float top=Shifted(results[first],crops[first].ecocrop,ph);
            if(top<RecommendationThreshold)return true;
            for(int k=0;k<crops.Length;k++){
                if(k!=first&&top-Shifted(results[k],crops[k].ecocrop,ph)<1)return true;
            }
        }
        return false;
    }
    static float Shifted(Result r,Ecology e,double ph){
        return (float)(100*Math.Min(Math.Min(r.thermal,r.topo),Math.Min(r.water,PhFit(ph,e))));
    }
    public bool Sensitive(int i,int m,bool irr,double? ph,GreenhouseScenario cover){
        var s=ReadSite(i,ph);
        if(!s.valid)return true;
        s.drivers=Group(s,CacheFor(m,irr,cover));
        var winners=new int[crops.Length];var results=new Result[crops.Length];
        int count=CollectWinners(s,m,irr,cover,winners,results);
        return count!=1||Fragile(s,winners[0],results);
    }
    public int GrowingDays(int k,int m){return calendars[k][m].days;}
    public byte FrostHits(int i,Crop c,int m,int threshold){
        int j=Index("frost",i);return j<0?FrostProfile.Outside:frost.Profile(c,threshold).Hits(j,m);
    }
    static readonly int[][] Palette={new[]{185,28,28},new[]{239,68,68},new[]{234,179,8},new[]{101,163,13},new[]{21,128,61}};
    static readonly double[] Stops={0,35,62,82,100};
    public static Color ScaleColour(int score){
        return Color.FromArgb(Colour(new Site(),score,false,false)|unchecked((int)0xff000000));
    }
    public const int ExteriorColour=0xfffaf0,InactiveColour=0xe7dfcb,WaterColour=0x71b8dd,BuiltColour=0xba9485;
    public static int ScoreClass(float score){return score>=75?1:score>=55?2:score>=RecommendationThreshold?3:4;}
    public static string ClassName(int c){return c==4?"N":"S"+c;}
    const int RevealSatellite=-1;
    static int Colour(Site site,float score,bool relief,bool water){
        int p=0;while(p<3&&score>Stops[p+1])p++;
        double t=(score-Stops[p])/(Stops[p+1]-Stops[p]),light=relief?site.light:1;
        double blue=water&&site.twi>9.6?Math.Min(.65,(site.twi-9.6)/3.5):0;
        int rgb=0;for(int ch=0;ch<3;ch++){double v=(Palette[p][ch]+t*(Palette[p+1][ch]-Palette[p][ch]))*light;
            rgb=(rgb<<8)|(int)Clamp(v*(1-blue)+(ch==0?29:ch==1?78:216)*blue,0,255);}
        return rgb;
    }
    readonly int[] cropColours;
    public Color CropColour(int crop){return CropPalette.Opaque(cropColours[crop]);}
    public Layer Render(Viewport view,int selected,bool irrigated,double? ph,bool relief,bool water,int month,int? threshold,CancellationToken token,GreenhouseScenario cover=null,bool cropMap=false,int preferred=-1,int phCell=-1){
        if(cropMap&&(threshold.HasValue||selected>=0))throw new ArgumentException("Ürün renkleri için En uygun ürün modunu seçin.");
        int w=view.cols,h=view.rows;var pixels=new int[w*h];var layer=new Layer{view=view,byCrop=new CropArea[crops.Length]};
        if(!threshold.HasValue)layer.scoreClasses=new byte[w*h];
        if(cropMap){layer.displayedCrop=new byte[w*h];layer.winnerCounts=new byte[w*h];layer.fragile=new byte[w*h];layer.pairs=new ushort[w*h];}
        var profiles=new FrostProfile[crops.Length];
        if(threshold.HasValue)for(int k=0;k<crops.Length;k++)if(selected<0||selected==k){token.ThrowIfCancellationRequested();profiles[k]=frost.Profile(crops[k],threshold.Value);}
        var settings=CacheFor(month,irrigated,cover);
        var options=new ParallelOptions{CancellationToken=token,MaxDegreeOfParallelism=Math.Min(8,Environment.ProcessorCount)};
        Parallel.For(0,h,options,y=>{
            int row=Math.Min(region.height-1,(int)((view.y+(y+.5)/h*view.height)*region.height));
            int groupCells=0,fragileCells=0;double scores=0;int hits=0,valid=0,domain=0;var counts=new int[4];
            int missing=0,inactive=0,lakes=0,built=0,estimated=0;
            var byCrop=new CropArea[crops.Length];
            var winners=new int[crops.Length];var results=new Result[crops.Length];
            winners[0]=selected;int tiedCells=0;
            for(int x=0;x<w;x++){
                int col=Math.Min(region.width-1,(int)((view.x+(x+.5)/w*view.width)*region.width)),i=row*region.width+col;
                int pixel=y*w+x;
                if(!Inside(i)){pixels[pixel]=ExteriorColour;continue;}domain++;
                var landType=LandAt(i);
                if((x&31)==0)token.ThrowIfCancellationRequested();
                Site s=ReadSite(i,i==phCell?ph:null);
                if(!threshold.HasValue&&(landType==LandType.Water||(landType==LandType.Built))){
                    if(landType==LandType.Water){pixels[pixel]=WaterColour;lakes++;}
                    else {pixels[pixel]=BuiltColour;built++;}
                    continue;
                }
                if(selected<0&&s.valid)s.drivers=Group(s,settings);
                int winnerCount=selected>=0?1:!s.valid?0:CollectWinners(s,month,irrigated,cover,winners,results);
                int best=winnerCount==0?-1:winners[0];
                if(threshold.HasValue){
                    if(selected<0&&best>=0&&results[best].score<RecommendationThreshold)winnerCount=0;
                    byte f=FrostProfile.Outside;
                    if(s.frost>=0)for(int n=0;n<winnerCount;n++){
                        byte candidate=profiles[winners[n]].Hits(s.frost,month);
                        if(candidate!=FrostProfile.Outside&&(f==FrostProfile.Outside||candidate>f))f=candidate;
                    }
                    if(f==FrostProfile.Outside){pixels[pixel]=RevealSatellite;continue;}
                    double q=f/30.0;pixels[pixel]=((int)(248-140*q)<<16)|((int)(244-205*q)<<8)|(int)(225-64*q);valid++;hits+=f;continue;
                }
                Result? r=best<0?(Result?)null:selected<0?results[best]:Period(s,best,month,irrigated,cover);
                if(!r.HasValue||float.IsNaN(r.Value.score)){
                    if(!s.valid||r.HasValue){pixels[pixel]=RevealSatellite;missing++;}
                    else {pixels[pixel]=InactiveColour;inactive++;}
                    continue;
                }
                var v=r.Value;int grade=ScoreClass(v.score);counts[grade-1]++;
                layer.scoreClasses[pixel]=(byte)grade;
                if(s.estimated)estimated++;
                if(cropMap){
                    if(grade==4)pixels[pixel]=CropPalette.Unsuitable;
                    else{
                        int shown=winnerCount>1?-1:best;
                        if(preferred>=0&&winnerCount>1&&Array.IndexOf(winners,preferred,0,winnerCount)>=0)shown=preferred;
                        layer.winnerCounts[pixel]=(byte)winnerCount;
                        if(shown<0){
                            groupCells++;pixels[pixel]=CropPalette.Shared;
                            if(winnerCount==2){
                                int left=winners[0],right=winners[1];
                                if(string.CompareOrdinal(crops[left].id,crops[right].id)>0){left=winners[1];right=winners[0];}
                                layer.pairs[pixel]=(ushort)((left<<8)|right);
                            }
                        }
                        else{
                            byCrop[shown].painted++;
                            layer.displayedCrop[pixel]=(byte)(shown+1);
                            if(winnerCount==1&&Fragile(s,best,results)){layer.fragile[pixel]=1;fragileCells++;}
                            pixels[pixel]=cropColours[shown];
                        }
                    }
                }else pixels[pixel]=Colour(s,v.score,relief,water);
                scores+=v.score;
                if(selected<0&&grade==4)continue;
                if(winnerCount>1)tiedCells++;
                for(int n=0;n<winnerCount;n++){
                    int k=winners[n];
                    byCrop[k].count++;
                    if(winnerCount>1)byCrop[k].shared++;
                    byCrop[k].shareWeight+=1.0/winnerCount;
                    byCrop[k].seasonEtSum+=(selected>=0?v.et:results[k].et)*100.0;
                }
            }
            lock(layer){layer.domain+=domain;layer.averageScore+=scores;layer.groupCells+=groupCells;layer.fragileCells+=fragileCells;layer.frostPercent+=hits;layer.frostCells+=valid;
                layer.missing+=missing;layer.inactive+=inactive;
                layer.lakes+=lakes;layer.built+=built;layer.estimated+=estimated;
                layer.tiedCells+=tiedCells;
                for(int k=0;k<byCrop.Length;k++){
                    layer.byCrop[k].count+=byCrop[k].count;layer.byCrop[k].shared+=byCrop[k].shared;
                    layer.byCrop[k].painted+=byCrop[k].painted;
                    layer.byCrop[k].shareWeight+=byCrop[k].shareWeight;layer.byCrop[k].seasonEtSum+=byCrop[k].seasonEtSum;
                }
                for(int k=0;k<4;k++)layer.classes[k]+=counts[k];}
        });
        int active=layer.classes.Sum();if(active>0){layer.averageScore/=active;}

        if(layer.frostCells>0)layer.frostPercent*=100.0/(30*layer.frostCells);
        layer.showUnderlay=threshold.HasValue?layer.frostCells<layer.domain:layer.missing>0;
        if(cropMap&&(layer.tiedCells>0||layer.fragileCells>0)){
            foreach(var pair in layer.pairs)if(pair!=0){
                int amount;layer.pairCounts.TryGetValue(pair,out amount);layer.pairCounts[pair]=amount+1;
            }
            // Rasterize hatching at display size, without creating more model samples.
            int sx=Math.Max(1,(int)Math.Round((double)view.screenWidth/w));
            int sy=Math.Max(1,(int)Math.Round((double)view.screenHeight/h));
            w*=sx;h*=sy;
            var raster=sx==1&&sy==1?pixels:new int[checked(w*h)];
            for(int y=0;y<h;y++){
                token.ThrowIfCancellationRequested();
                int start=y/sy*view.cols;
                for(int x=0;x<w;x++){
                    int p=start+x/sx,rgb=pixels[p];
                    int pair=layer.pairs[p];
                    if(pair!=0)rgb=cropColours[(x+y)%12<6?pair>>8:pair&255];
                    else if((layer.winnerCounts[p]>1&&(x+y)%6==0)||(layer.fragile[p]!=0&&x%4==0&&y%4==0))rgb=CropPalette.Stripe(rgb);
                    raster[y*w+x]=rgb;
                }
            }
            pixels=raster;
        }
        for(int p=0;p<pixels.Length;p++)
            pixels[p]=pixels[p]==RevealSatellite?0:pixels[p]|unchecked((int)0xff000000);
        layer.image=new Bitmap(w,h,PixelFormat.Format32bppPArgb);
        var bits=layer.image.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
        try{Marshal.Copy(pixels,0,bits.Scan0,pixels.Length);}finally{layer.image.UnlockBits(bits);}
        return layer;
    }
}}
