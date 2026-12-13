using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;

namespace AgroHarita {
public sealed class ParcelObject {
    public string shape;
    public double east,north,width,depth,height,rotation;
}
public sealed class ParcelScene {
    public const int MaxSide=500, PlacementMargin=8;
    public int version=1,width=MaxSide,depth=MaxSide;
    public double lat,lon,rain=35,capacity=45,defaultHeight=6;
    public string crop;
    public bool irrigated,buildings=true;
    // Older scenes have no origin tag and remain readable.
    public bool? synthetic;
    public double? ph;
    public List<ParcelObject> objects=new List<ParcelObject>();
    public Dictionary<string,double> buildingHeights=new Dictionary<string,double>();

    static bool Range(double v,double min,double max){return v>=min&&v<=max;}
    public bool Fits(Region r,double latitude,double longitude){
        double x=(longitude-r.bbox.west)*3600+.5,y=(r.bbox.north-latitude)*3600+.5;
        double dx=width*.5*3600/LongitudeScale(latitude),dy=depth*.5*3600/111100;
        return Range(x,dx,r.width-dx)&&Range(y,dy,r.height-dy);
    }
    public void Validate(TerrainModel m){
        if(synthetic.HasValue&&synthetic.Value!=TerrainModel.IsDemo)
            throw new InvalidDataException(synthetic.Value?"Bu parsel demoda kaydedildi. demo.bat ile açın.":
                "Bu parsel gerçek verilerle kaydedildi. Ankara paketini açın.");
        if(version!=1||width<6||width>MaxSide||depth<6||depth>MaxSide||!Range(rain,0,150)||!Range(capacity,0,200)||
            !Range(defaultHeight,1,50)||!m.crops.Any(c=>c.id==crop)||objects==null||objects.Count>100||
            (ph.HasValue&&!Range(ph.Value,4,10)))throw new InvalidDataException("Parsel boyutları, ürün veya senaryo parametreleri geçersiz.");
        if(!Fits(m.region,lat,lon))
            throw new InvalidDataException("Parselin tamamı bölge haritası içinde olmalı. Merkez veya boyutları değiştirin.");
        const int extent=MaxSide/2+PlacementMargin;
        foreach(var o in objects)if(o==null||(o.shape!="box"&&o.shape!="cylinder")||!Range(o.width,1,100)||
            !Range(o.depth,1,100)||!Range(o.height,1,80)||!Range(o.east,-extent,extent)||!Range(o.north,-extent,extent)||!Range(o.rotation,0,360))
            throw new InvalidDataException("3B nesne parametreleri geçersiz.");
        if(buildingHeights==null||buildingHeights.Count>500||buildingHeights.Values.Any(v=>!Range(v,1,80)))
            throw new InvalidDataException("Bina yüksekliği geçersiz.");
    }
    static double LongitudeScale(double latitude){return 111320*Math.Cos(latitude*Math.PI/180);}
    public double MetresLon{get{return LongitudeScale(lat);}}
}

public sealed class ParcelSolid {
    public PointF[][] rings;
    public RectangleF bounds;
    public double height;
    public bool mapped,assumed;
    public string sourceId;
    public ParcelSolid(PointF[][] rings,double height,bool mapped,bool assumed){
        this.rings=rings;this.height=height;this.mapped=mapped;this.assumed=assumed;
        var pts=rings.SelectMany(a=>a).ToArray();
        bounds=RectangleF.FromLTRB(pts.Min(p=>p.X),pts.Min(p=>p.Y),pts.Max(p=>p.X),pts.Max(p=>p.Y));
    }
}
public sealed class BuildingSet {
    sealed class Footprint {public string id;public int[][] rings;public double h;public int west,east,south,north;}
    readonly Dictionary<string,double[]> index;
    public bool HasRecords {get{return index.Count>0;}}
    readonly string folder;
    public BuildingSet(string path){
        folder=Path.GetDirectoryName(path);
        index=File.Exists(path)?new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Dictionary<string,double[]>>(File.ReadAllText(path)):
            new Dictionary<string,double[]>();
        if(index==null||index.Any(b=>!System.Text.RegularExpressions.Regex.IsMatch(b.Key,@"\A[0-9]+_[0-9]+_[0-9]+\z")||
            b.Value==null||b.Value.Length!=6||b.Value.Any(v=>double.IsNaN(v)||double.IsInfinity(v))))
            throw new InvalidDataException("Bina dizini geçersiz. buildings/index.json dosyasını kontrol edin.");
    }
    IEnumerable<Footprint> ReadBucket(string key){
        string path=Path.Combine(folder,key+".bin");
        using(var f=new BinaryReader(File.OpenRead(path))){
            int count=f.ReadInt32();
            if(count<0||count!=index[key][4]||count>f.BaseStream.Length/8)
                throw new InvalidDataException("Bina kayıt sayısı geçersiz.");
            for(int b=0;b<count;b++){
                float height=f.ReadSingle();int ringCount=f.ReadInt32();
                if(ringCount<=0||ringCount>(f.BaseStream.Length-f.BaseStream.Position)/28||!(height>=0&&height<=float.MaxValue))
                    throw new InvalidDataException("Bina geometrisi geçersiz.");
                var item=new Footprint{id=key+"/"+b.ToString(System.Globalization.CultureInfo.InvariantCulture),h=height,rings=new int[ringCount][],west=int.MaxValue,south=int.MaxValue,east=int.MinValue,north=int.MinValue};
                for(int r=0;r<item.rings.Length;r++){
                    int points=f.ReadInt32();
                    if(points<3||points>(f.BaseStream.Length-f.BaseStream.Position)/8)
                        throw new InvalidDataException("Bina köşe sayısı geçersiz.");
                    var ring=new int[checked(2*points)];item.rings[r]=ring;
                    for(int j=0;j<ring.Length;j+=2){int x=f.ReadInt32(),y=f.ReadInt32();ring[j]=x;ring[j+1]=y;
                        item.west=Math.Min(item.west,x);item.east=Math.Max(item.east,x);item.south=Math.Min(item.south,y);item.north=Math.Max(item.north,y);}
                }
                yield return item;
            }
            if(f.BaseStream.Position!=f.BaseStream.Length)throw new InvalidDataException("Bina dosyasının boyutu geçersiz.");
        }
    }
    public List<ParcelSolid> Solids(ParcelScene s){
        var result=new List<ParcelSolid>();double mx=s.MetresLon;
        // Include nearby roofs that can cast a shadow into the parcel.
        if(s.buildings)foreach(var bucket in index.Where(b=>{
            double reach=Math.Max(80,b.Value[5])/Math.Tan(Math.PI/30);
            double dx=(s.width*.5+reach)/mx,dy=(s.depth*.5+reach)/111100;
            return b.Value[0]<=s.lon+dx&&b.Value[2]>=s.lon-dx&&b.Value[1]<=s.lat+dy&&b.Value[3]>=s.lat-dy;
        }))
        foreach(var f in ReadBucket(bucket.Key)){
            double h;bool assigned=s.buildingHeights.TryGetValue(f.id,out h);
            if(!assigned)h=f.h>0?f.h:s.defaultHeight;
            double reach=h/Math.Tan(Math.PI/30); // Lowest modelled solar elevation is 6 degrees.
            double dx=(s.width/2.0+reach)/mx,dy=(s.depth/2.0+reach)/111100;
            if(f.east<(s.lon-dx)*1e6||f.west>(s.lon+dx)*1e6||f.north<(s.lat-dy)*1e6||f.south>(s.lat+dy)*1e6)continue;
            var rings=f.rings.Select(r=>Enumerable.Range(0,r.Length/2).Select(i=>new PointF(
                (float)((r[2*i]*1e-6-s.lon)*mx),(float)((s.lat-r[2*i+1]*1e-6)*111100))).ToArray()).ToArray();
            result.Add(new ParcelSolid(rings,h,true,!assigned&&f.h<=0){sourceId=f.id});
        }
        foreach(var o in s.objects){
            int n=o.shape=="cylinder"?48:4;var ring=new PointF[n];
            double a=o.rotation*Math.PI/180;
            for(int j=0;j<n;j++){
                double x=o.width*.5*(n==4?(j==0||j==3?-1:1):Math.Cos(j*2*Math.PI/n));
                double y=o.depth*.5*(n==4?(j<2?-1:1):Math.Sin(j*2*Math.PI/n));
                ring[j]=new PointF((float)(o.east+x*Math.Cos(a)-y*Math.Sin(a)),(float)(-o.north+x*Math.Sin(a)+y*Math.Cos(a)));
            }
            result.Add(new ParcelSolid(new[]{ring},o.height,false,false));
        }
        return result;
    }
}
public sealed class ParcelResult {
    public int w,h,planted,localBuildings,assumed;
    public bool[] blocked;
    public double[] light,water,root,et,kgDa;
    public double capacity,infiltrated,retained,exported,unresolved;public int eventDay;
    public List<ParcelSolid> solids;
}
public static class MicroModel {
    // Scan-convert at cell centres with the even/odd rule, including courtyards.
    static void Fill(bool[] mask,int w,int h,PointF[][] rings,double dx,double dy){
        double ox=w*.5+dx,oy=h*.5+dy;
        int top=h,bottom=-1;
        foreach(var ring in rings)foreach(var p in ring){
            top=Math.Min(top,(int)Math.Ceiling(p.Y+oy-.5));bottom=Math.Max(bottom,(int)Math.Floor(p.Y+oy-.5));
        }
        var cuts=new List<double>();
        for(int y=Math.Max(0,top);y<=Math.Min(h-1,bottom);y++){
            double scan=y+.5-oy;cuts.Clear();
            foreach(var ring in rings){
                var a=ring[ring.Length-1];
                foreach(var b in ring){
                    if((a.Y>scan)!=(b.Y>scan))cuts.Add(ox+a.X+(scan-a.Y)*(b.X-a.X)/(b.Y-a.Y));
                    a=b;
                }
            }
            cuts.Sort();
            for(int j=1;j<cuts.Count;j+=2){
                int end=Math.Min(w,(int)Math.Ceiling(cuts[j]-.5));
                for(int x=Math.Max(0,(int)Math.Ceiling(cuts[j-1]-.5));x<end;x++)mask[y*w+x]=true;
            }
        }
    }
    static void Cast(ParcelSolid s,bool[] mask,int w,int h,double sx,double sy){
        float dx=(float)(sx*s.height),dy=(float)(sy*s.height);
        var b=s.bounds;
        if(b.Left+Math.Min(0,dx)>w*.5||b.Right+Math.Max(0,dx)<-w*.5||b.Top+Math.Min(0,dy)>h*.5||b.Bottom+Math.Max(0,dy)<-h*.5)return;
        Fill(mask,w,h,s.rings,dx,dy);
        foreach(var ring in s.rings){
            var a=ring[ring.Length-1];
            foreach(var p in ring){
                Fill(mask,w,h,new[]{new[]{a,p,new PointF(p.X+dx,p.Y+dy),new PointF(a.X+dx,a.Y+dy)}},0,0);a=p;
            }
        }
    }
    static double[] Sun(TerrainModel m,ParcelScene s,ParcelResult r,int crop,int cell,CancellationToken token){
        int n=r.w*r.h;var loss=new double[n];var mask=new bool[n];double total=0,lat=s.lat*Math.PI/180;
        for(int month=0;month<12;month++){
            int days=m.GrowingDays(crop,month);if(days==0)continue;
            double monthly=days*m.WeatherAt(3,month,cell);
            if(!(monthly>=0&&monthly<double.PositiveInfinity))return Enumerable.Repeat(double.NaN,n).ToArray();
            double decl=.409*Math.Sin(2*Math.PI*new DateTime(2001,month+1,15).DayOfYear/365-1.39);
            var samples=new List<double[]>();double sum=0;
            for(int hour=0;hour<24;hour++){
                double angle=(hour+.5-12)*Math.PI/12;
                double up=Math.Sin(lat)*Math.Sin(decl)+Math.Cos(lat)*Math.Cos(decl)*Math.Cos(angle);
                if(up<Math.Sin(Math.PI/30))continue;
                double east=-Math.Cos(decl)*Math.Sin(angle),north=Math.Cos(lat)*Math.Sin(decl)-Math.Sin(lat)*Math.Cos(decl)*Math.Cos(angle);
                samples.Add(new[]{-east/up,north/up,up});sum+=up;
            }
            foreach(var v in samples){
                token.ThrowIfCancellationRequested();Array.Clear(mask,0,n);
                foreach(var obj in r.solids)Cast(obj,mask,r.w,r.h,v[0],v[1]);
                double weight=monthly*v[2]/sum;
                for(int i=0;i<n;i++)if(mask[i])loss[i]+=weight;
            }
            total+=monthly;
        }
        for(int i=0;i<n;i++)loss[i]=total>0?1-.7*TerrainModel.Clamp(loss[i]/total,0,1):double.NaN;
        return loss;
    }
    static double Ground(TerrainModel model,double x,double y){
        var r=model.region;x=TerrainModel.Clamp(x,0,r.width-1);y=TerrainModel.Clamp(y,0,r.height-1);
        int xx=(int)x,yy=(int)y,i=yy*r.width+xx,right=yy*r.width+Math.Min(xx+1,r.width-1),down=yy+1<r.height?r.width:0;
        double tx=x-xx,ty=y-yy;
        return (1-ty)*((1-tx)*model.Elevation(i)+tx*model.Elevation(right))+ty*((1-tx)*model.Elevation(i+down)+tx*model.Elevation(right+down));
    }
    static IEnumerable<int> Neighbours(int cell,int w,int h){
        int x=cell%w,y=cell/w;
        for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++){
            if((i!=0||j!=0)&&x+i>=0&&x+i<w&&y+j>=0&&y+j<h)yield return cell+j*w+i;
        }
    }
    // One storm: connected roofs discharge to the lowest edge. Ground excess
    // follows steepest descent; enclosed low points retain surface water.
    static double[] Storm(ParcelScene s,double[] z,bool[] roof,double[] entry,out double stored,out double exported,out double unresolved){
        int w=s.width,h=s.depth,n=w*h;var inflow=Enumerable.Repeat(s.rain,n).ToArray();
        var intake=new double[n];var seen=new bool[n];var queue=new Queue<int>();
        stored=0;exported=0;unresolved=0;
        for(int i=0;i<n;i++){
            if(!roof[i]||seen[i])continue;
            int drain=-1;double low=double.PositiveInfinity,litres=0;
            queue.Enqueue(i);seen[i]=true;
            while(queue.Count>0){
                int j=queue.Dequeue();litres+=inflow[j];inflow[j]=0;
                if((j%w==0||j%w==w-1||j/w==0||j/w==h-1)&&z[j]<low){low=z[j];drain=-1;}
                foreach(int k in Neighbours(j,w,h)){
                    if(roof[k]){if(!seen[k]){queue.Enqueue(k);seen[k]=true;}}
                    else if(z[k]<low){low=z[k];drain=k;}
                }
            }
            if(drain<0)exported+=litres;else inflow[drain]+=litres;
        }
        foreach(int i in Enumerable.Range(0,n).OrderByDescending(k=>z[k])){
            if(roof[i])continue;
            if(double.IsNaN(entry[i])){unresolved+=inflow[i];continue;}
            intake[i]=Math.Min(s.capacity,entry[i]+Math.Max(0,inflow[i]-s.rain));double extra=inflow[i]-intake[i];
            if(extra<=0)continue;
            int drain=-1;double slope=0;
            foreach(int k in Neighbours(i,w,h)){
                double grad=(z[i]-z[k])/(k%w!=i%w&&k/w!=i/w?Math.Sqrt(2):1);
                if(!roof[k]&&grad>slope){slope=grad;drain=k;}
            }
            if(drain>=0)inflow[drain]+=extra;
            else if(i%w==0||i%w==w-1||i/w==0||i/w==h-1)exported+=extra;
            else stored+=extra;
        }
        return intake;
    }
    public const int BudgetCacheLimit=4096;
    public static ParcelResult Run(TerrainModel m,BuildingSet buildings,ParcelScene s,CancellationToken token){
        s.Validate(m);var r=new ParcelResult{w=s.width,h=s.depth,solids=buildings.Solids(s)};
        int n=r.w*r.h,k=Array.FindIndex(m.crops,c=>c.id==s.crop);r.blocked=new bool[n];r.root=new double[n];r.et=new double[n];r.kgDa=new double[n];
        foreach(var obj in r.solids){Fill(r.blocked,r.w,r.h,obj.rings,0,0);if(obj.mapped){r.localBuildings++;if(obj.assumed)r.assumed++;}}
        var z=new double[n];var cells=new int[n];var reg=m.region;double metresLon=s.MetresLon;
        for(int i=0;i<n;i++){
            if(i%r.w==0)token.ThrowIfCancellationRequested();
            double x=(s.lon-reg.bbox.west+(i%r.w+.5-r.w*.5)/metresLon)*3600;
            double y=(reg.bbox.north-s.lat+(i/r.w+.5-r.h*.5)/111100)*3600;
            cells[i]=(int)Math.Floor(y+.5)*reg.width+(int)Math.Floor(x+.5);z[i]=Ground(m,x,y);
            if(!m.Inside(cells[i]))throw new InvalidDataException("Parsel çalışma alanını aşıyor.");
        }
        r.light=Sun(m,s,r,k,cells[(r.h/2)*r.w+r.w/2],token);
        int point=m.grids["terrain"].Cell(s.lat,s.lon);
        var entry=new double[n];var supply=new Dictionary<int,double>();var maxima=new Dictionary<int,double>();
        for(int i=0;i<n;i++){
            if(r.blocked[i])continue;
            int j=cells[i];
            if(!supply.ContainsKey(j)){
                double? ph=j==point?s.ph:null;
                supply[j]=m.Available(j,ph)?s.rain-TerrainModel.EventRunoff(s.rain,m.SoilAt(j,ph).cn):double.NaN;
                maxima[j]=m.Maximum(j,k,ph,null);
                if(maxima[j]>0&&!(m.Evaluate(j,k,s.irrigated,ph).score>0))maxima[j]=0;
            }
            entry[i]=supply[j];
        }
        r.water=Storm(s,z,r.blocked,entry,out r.retained,out r.exported,out r.unresolved);r.infiltrated=r.water.Sum();
        int day=(m.Length(k)-1)/2;r.eventDay=day+1;
        var budgets=new Dictionary<Tuple<int,double,int>,Budget>();
        var order=new Queue<Tuple<int,double,int>>();
        var settings=m.waterSettings;
        for(int i=0;i<n;i++){
            if(i%r.w==0)token.ThrowIfCancellationRequested();
            if(r.blocked[i])continue;
            if(double.IsNaN(entry[i])||double.IsNaN(r.light[i])){r.root[i]=r.et[i]=r.kgDa[i]=double.NaN;continue;}
            // 1 percentage-point bins bound the number of distinct water simulations.
            int lightBin=(int)Math.Round(100*r.light[i]);double light=lightBin/100.0;
            var key=Tuple.Create(cells[i],r.water[i],lightBin);Budget b;
            if(!budgets.TryGetValue(key,out b)){
                b=m.ParcelWaterBudget(cells[i],k,s.irrigated,day,r.water[i],light,cells[i]==point?s.ph:null,settings);
                if(budgets.Count>=BudgetCacheLimit)budgets.Remove(order.Dequeue());
                budgets.Add(key,b);order.Enqueue(key);
            }
            r.planted++;r.capacity=Math.Max(r.capacity,b.eventApplied?b.eventCapacity:0);r.root[i]=b.eventAfter;r.et[i]=b.ET;
            var ym=maxima[cells[i]];
            r.kgDa[i]=ym>0&&b.completion>=1&&b.ET>=.5?
                ScientificScenarios.LightWaterYield(ym,b.ET,m.crops[k].ky_seasonal,light,ScientificScenarios.LightSaturation(m.crops[k])):double.NaN;
        }
        return r;
    }
}
}
