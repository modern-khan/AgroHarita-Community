using System;
using System.Linq;
using System.IO;
using System.Threading;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;

namespace AgroHarita {
public sealed class WaterSettings {
    public readonly int awc,initial,storms;
    public readonly bool dynamicPhenology;
    public WaterSettings(int available=120,int filled=50,int events=4,bool dynamicPhenology=false){
        if(available<20||available>300||filled<0||filled>100||events<1||events>28)throw new ArgumentOutOfRangeException();
        awc=available;initial=filled;storms=events;this.dynamicPhenology=dynamicPhenology;
    }
}
internal struct Drivers {
    public float thermal,water,et,response;
    public double completion;
    public bool active;
}
public sealed class Budget {
    public double capacity,initial,final,precip,runoff,extra,drain,irrigation,demand,actual,shortwave;
    public double eventBefore,eventAfter,eventDrain,eventCapacity,rootEntry,gdd,completion=1;
    public int seasonDays;
    public bool eventApplied;
    public readonly double[] store=new double[12],use=new double[12],need=new double[12],supply=new double[12];
    public readonly bool[] active=new bool[12];
    public double Residual {get{return initial+rootEntry+precip+extra+irrigation-final-runoff-drain-actual;}}
    public double ET {get{return demand>0?actual/demand:0;}}
}
public partial class TerrainModel {
    public static void ValidateCrops(Crop[] plants){
        if(plants==null||plants.Length<1||plants.Length>254)throw new InvalidDataException("Katalog 1–254 ürün içermeli.");
        var ids=new HashSet<string>();
        foreach(var c in plants){
            if(c==null||c.ecocrop==null||c.stage_days==null||c.kc==null||string.IsNullOrWhiteSpace(c.id)||!ids.Add(c.id)||
                string.IsNullOrWhiteSpace(c.name_tr)||string.IsNullOrWhiteSpace(c.season_type)||c.sowing_doy<1||c.sowing_doy>365||
                !new[]{"ini","dev","mid","late"}.All(s=>c.stage_days.ContainsKey(s)&&c.stage_days[s]>=1&&c.stage_days[s]%1==0)||
                c.stage_days.Count!=4||c.stage_days.Values.Sum()>365||
                !new[]{"ini","mid","end"}.All(s=>c.kc.ContainsKey(s)&&c.kc[s]>0&&c.kc[s]<=3)||
                !(c.ky_seasonal>0&&c.ky_seasonal<=3&&c.root_depth_m>0&&c.root_depth_m<=6&&
                  c.depletion_fraction_p>0&&c.depletion_fraction_p<1&&c.reference_yield_t_ha>=0&&c.reference_yield_t_ha<10000))
                throw new InvalidDataException("Geçersiz kimlik, takvim, Kc, Ky, kök veya referans. "+(c==null?"":c.id));
            CropPhenology.Validate(c);
            var e=c.ecocrop;
            if(!(0<e.ph_min_abs&&e.ph_min_abs<e.ph_min_opt&&e.ph_min_opt<=e.ph_max_opt&&e.ph_max_opt<e.ph_max_abs&&e.ph_max_abs<=14&&
                -80<=e.temp_min_abs&&e.temp_min_abs<e.temp_min_opt&&e.temp_min_opt<=e.temp_max_opt&&e.temp_max_opt<e.temp_max_abs&&
                e.temp_max_abs<=70&&e.kill_temp_c>=-80&&e.kill_temp_c<=20&&e.max_slope_deg>0&&e.max_slope_deg<=90))
                throw new InvalidDataException("Geçersiz ekolojik eşik. "+c.id);
        }
    }
    public volatile WaterSettings waterSettings=new WaterSettings();
    bool[] weatherValid;
    double[] maxRain;
    void PrepareWeather(){
        int size=grids["climate"].Size;weatherValid=new bool[size];maxRain=new double[size];
        for(int j=0;j<size;j++){
            bool ok=true;
            for(int m=0;m<12;m++){
                double t=ClimateValue(0,m,j),r=ClimateValue(1,m,j),pet=ClimateValue(2,m,j);
                ok&=t>-90&&t<65&&r>=0&&r<5000&&pet>=0&&pet<1500;
                maxRain[j]=Math.Max(maxRain[j],r);
            }
            weatherValid[j]=ok;
        }
    }
    public static double EventRunoff(double mm,double cn){
        if(!(cn>0&&cn<=100&&mm>=0))return double.NaN;
        double retention=25400/cn-254,excess=mm-.2*retention;
        return excess<=0?0:excess*excess/(excess+retention);
    }
    public double HydroArea(int i){
        var hg=grids["hydro"];int index=Index("hydro",i);
        if(index<0)return double.NaN;
        double lat=(hg.north-(index/hg.cols+.5)*hg.dy)*Math.PI/180,e2=.0066943799901413165;
        return 6378137.0*6378137*(1-e2)*Math.Cos(lat)/Math.Pow(1-e2*Math.Pow(Math.Sin(lat),2),2)*hg.dx*hg.dy*Math.Pow(Math.PI/180,2);
    }
    public static double Response(double et,double ky){return Clamp(1-ky*(1-et),0,1);}
    // FAO-56 single Kc with a fixed effective rooting depth. A normal month
    // contains evenly spaced synthetic rain events, not observed daily weather.
    Drivers Simulate(Site s,int k,int month,bool full,GreenhouseScenario cover,WaterSettings ws,
            Budget log=null,int extraDay=0,double extra=0,double lightFraction=1,WeatherDay[] forcing=null,
            double temperatureDelta=0,double rainScale=1,double petScale=1){
        var c=crops[k];var e=c.ecocrop;int climate=s.climate;
        if(month>=0&&calendars[k][month].days==0)return new Drivers();
        bool dynamic=ws.dynamicPhenology&&CropPhenology.Supports(c);
        var phenology=dynamic?CropPhenology.ForCrop(c):null;
        double gdd=0,completion=1,thermalDays=0,thermalSum=0,monthThermalSum=0,monthThermalDays=0;
        int seasonDays=0,monthActiveDays=0;
        double capacity=ws.awc*(dynamic?phenology.Depth(0):c.root_depth_m),store=capacity*ws.initial/100.0;
        if(log!=null){log.capacity=capacity;log.initial=store;}
        int active=0;double thermal=0,monthSuit=-1,offset=cover==null?0:cover.meanTemperatureOffset;
        for(int m=0;m<12;m++){
            int count=calendars[k][m].days;if(count==0)continue;
            double t=ClimateValue(0,m,climate)+offset+temperatureDelta;
            if(c.season_type=="winter_cereal"&&t<=2)continue;
            double suitability=Suit(t,e.temp_min_abs,e.temp_min_opt,e.temp_max_opt,e.temp_max_abs);
            thermal+=count*suitability;active+=count;
            if(m==month)monthSuit=suitability;
        }
        if(forcing!=null){
            if(month>=0||forcing.Length!=days[k].Length)throw new ArgumentException("Günlük seri yalnız sezon hesabında kullanılır.");
            thermal=0;active=0;
            foreach(var day in forcing){
                double t=day.temperature+offset+temperatureDelta;
                if(c.season_type=="winter_cereal"&&t<=2)continue;
                thermal+=Suit(t,e.temp_min_abs,e.temp_min_opt,e.temp_max_opt,e.temp_max_abs);active++;
            }
        }
        if(!dynamic&&month>=0&&monthSuit<0)return new Drivers();
        thermal=active>0?thermal/active:0;
        var response=new Drivers{active=true,thermal=(float)(month<0?thermal:Math.Min(thermal,monthSuit)),water=1,et=1,response=1,completion=1};
        if(full&&log==null&&!dynamic)return response; // no water stress by definition
        double need=0,use=0,monthNeed=0,monthUse=0,pet=0,pulse=0,loss=0;
        int prev=-1;var schedule=days[k];
        int events=ws.storms;int length=0;
        for(int d=0;d<schedule.Length;d++){
            var stage=schedule[d];int m=stage.month;
            if(dynamic&&d>0&&completion>=1)break;
            seasonDays++;if(m==month)monthActiveDays++;
            if(m!=prev){
                prev=m;length=MonthDays[m];pet=ClimateValue(2,m,climate)/length*petScale;
                pulse=cover==null?ClimateValue(1,m,climate)/events*rainScale:0;
                loss=pulse>0?EventRunoff(pulse,s.cn):0;
            }
            // Integer arithmetic puts exactly 'events' pulses in each complete month.
            bool rains=pulse>0&&((stage.day+1)*events+length/2)/length!=(stage.day*events+length/2)/length;
            double rain=rains?pulse:0,runoff=rains?loss:0,et=pet*stage.kc;
            if(forcing!=null){
                rain=cover==null?forcing[d].rain*rainScale:0;
                runoff=rain>0?EventRunoff(rain,s.cn):0;
                et=forcing[d].et0*petScale*stage.kc;
            }
            if(dynamic){
                double t=(forcing==null?ClimateValue(0,m,climate):forcing[d].temperature)+offset+temperatureDelta;
                gdd=phenology.Advance(gdd,t);completion=phenology.Progress(gdd);
                double nextCapacity=ws.awc*phenology.Depth(gdd);
                double entry=Math.Max(0,nextCapacity-capacity)*ws.initial/100.0;
                store+=entry;capacity=nextCapacity;
                if(log!=null)log.rootEntry+=entry;
                string phase;double dynamicKc=phenology.Kc(gdd,out phase);
                et=(forcing==null?pet:forcing[d].et0*petScale)*dynamicKc;
                if(c.season_type!="winter_cereal"||t>2){
                    double fit=Suit(t,e.temp_min_abs,e.temp_min_opt,e.temp_max_opt,e.temp_max_abs);
                    thermalSum+=fit;thermalDays++;
                    if(m==month){monthThermalSum+=fit;monthThermalDays++;}
                }
            }
            et*=ScientificScenarios.ShadedDemand(lightFraction*(cover==null?1:cover.lightFraction));
            double incoming=store+rain-runoff;
            double dp=Math.Max(0,incoming-capacity);
            store=incoming-dp;
            if(d==extraDay&&log!=null){
                log.eventApplied=true;log.eventCapacity=capacity;log.eventBefore=store;log.extra=extra;
                log.eventDrain=Math.Max(0,store+extra-capacity);dp+=log.eventDrain;
                store=Math.Min(capacity,store+extra);log.eventAfter=store;
            }
            double p=Clamp(c.depletion_fraction_p+.04*(5-et),.1,.8);
            double critical=(1-p)*capacity;
            double supplement=full?Math.Max(0,Math.Max(et,critical)-store):0;
            store+=supplement;
            double actual=Math.Min(store,full?et:et*Math.Min(1,store/critical));
            store=Math.Max(0,store-actual);use+=actual;need+=et;
            if(m==month){monthNeed+=et;monthUse+=actual;}
            if(log!=null){
                log.active[m]=true;log.store[m]=store;log.use[m]+=actual;log.need[m]+=et;log.supply[m]+=supplement;
                log.shortwave+=ClimateValue(3,m,climate)*.0864*(cover==null?1:cover.lightFraction)*lightFraction;
                log.precip+=rain;log.runoff+=runoff;log.drain+=dp;log.irrigation+=supplement;
            }
        }
        if(log!=null){
            log.final=store;log.actual=use;log.demand=need;log.capacity=capacity;log.gdd=gdd;log.completion=completion;log.seasonDays=seasonDays;
            if(!log.eventApplied)log.eventBefore=log.eventAfter=log.eventCapacity=double.NaN;
        }
        if(dynamic){
            if(month>=0&&(monthActiveDays==0||monthThermalDays==0))return new Drivers();
            double fit=thermalDays>0?thermalSum/thermalDays:0;
            if(month>=0)fit=Math.Min(fit,monthThermalSum/monthThermalDays);
            response.thermal=(float)Math.Min(fit,completion);response.completion=completion;
        }
        double ratio=need>0?Clamp(use/need,0,1):0;
        response.et=(float)ratio;response.response=(float)Response(ratio,c.ky_seasonal);
        response.water=(float)Math.Min(Math.Min(ratio,response.response),monthNeed>0?monthUse/monthNeed:1);
        return response;
    }
    public Budget WaterBudget(int i,int k,bool full,GreenhouseScenario cover=null,int day=0,double extra=0,double lightFraction=1,double? ph=null){
        if(!(lightFraction>=0&&lightFraction<=1))throw new ArgumentOutOfRangeException("lightFraction");
        var s=ReadSite(i,ph);
        if(s.climate<0||!weatherValid[s.climate]||!(s.cn>0&&s.cn<=100)||day<0||day>=days[k].Length||!(extra>=0&&extra<=1e8))
            throw new ArgumentException("Su dengesi için geçerli hücre, CN ve olay günü gerekli.");
        var log=new Budget();Simulate(s,k,-1,full,cover,waterSettings,log,day,extra,lightFraction);return log;
    }
    public int Length(int k){return days[k].Length;}
    public Result Trial(int i,int k,bool full,double? ph,GreenhouseScenario cover,WaterSettings ws,double ky,out Budget budget,double temperatureDelta=0,double rainScale=1,double petScale=1){
        if(!(ky>0&&ky<=3&&temperatureDelta>=-20&&temperatureDelta<=20&&rainScale>=0&&rainScale<=3&&petScale>0&&petScale<=3))throw new ArgumentOutOfRangeException("senaryo");
        var s=ReadSite(i,ph);budget=new Budget();
        if(!s.valid)throw new ArgumentException("Geçerli arazi hücresi gerekli.");
        var drivers=Simulate(s,k,-1,full,cover,ws,budget,temperatureDelta:temperatureDelta,rainScale:rainScale,petScale:petScale);
        drivers.response=(float)Response(budget.ET,ky);
        drivers.water=(float)Math.Min(budget.ET,drivers.response);
        s.drivers=new Drivers[crops.Length];s.drivers[k]=drivers;
        return Period(s,k,-1,full,cover).Value;
    }
    public double DailyLight(int i,int k,GreenhouseScenario cover){
        double total=0;
        for(int m=0;m<12;m++)if(calendars[k][m].days>0){
            double radiation=WeatherAt(3,m,i);
            if(!(radiation>=0&&radiation<double.PositiveInfinity))return double.NaN;
            total+=calendars[k][m].days*radiation;
        }
        return total*.0864/days[k].Length*(cover==null?1:cover.lightFraction);
    }
    // Cache identical climate + runoff forcing. Climate and CN stay at source precision.
    sealed class Cache {
        internal readonly ConcurrentDictionary<long,Drivers[]> groups=new ConcurrentDictionary<long,Drivers[]>();
        internal int month,n;internal bool wet;internal GreenhouseScenario cover;internal WaterSettings ws;
    }
    volatile Cache cache;
    readonly object guard=new object();
    Cache CacheFor(int month,bool irr,GreenhouseScenario cover){
        lock(guard){
            if(cache==null||cache.month!=month||cache.wet!=irr||cover!=cache.cover||cache.ws!=waterSettings)
                cache=new Cache{month=month,wet=irr,cover=cover,ws=waterSettings};
            return cache;
        }
    }
    Drivers[] Group(Site s,Cache settings){
        if(!s.valid)return null;
        bool same=settings.wet||settings.cover!=null||EventRunoff(maxRain[s.climate]/settings.ws.storms,s.cn)==0;
        long key=((long)s.climate<<32)|(same?0:(BitConverter.DoubleToInt64Bits(s.cn)>>29)&0xffffffffL);
        Drivers[] group;
        if(settings.groups.TryGetValue(key,out group))return group;
        group=new Drivers[crops.Length];
        for(int k=0;k<crops.Length;k++)group[k]=Simulate(s,k,settings.month,settings.wet,settings.cover,settings.ws);
        if(settings.n<Math.Min(160000,6000000/crops.Length)&&settings.groups.TryAdd(key,group))Interlocked.Increment(ref settings.n);
        return group;
    }
    static double PhFit(double ph,Ecology e){return Suit(ph,e.ph_min_abs,e.ph_min_opt,e.ph_max_opt,e.ph_max_abs);}
    Result? Period(Site s,int k,int month,bool irrigated,GreenhouseScenario cover){
        if(!s.valid)return null;
        var f=s.drivers==null?Simulate(s,k,month,irrigated,cover,waterSettings):s.drivers[k];
        if(!f.active)return null;
        var c=crops[k];var e=c.ecocrop;
        double temp=f.thermal;
        // Conservative perennial winter screen. No assumed protection by the roof.
        if((c.season_type=="perennial_orchard"||c.season_type=="perennial_herb")&&s.cold<e.kill_temp_c)temp=0;
        double topo=s.slope>e.max_slope_deg?0:1,ph=PhFit(s.ph,e);
        return new Result{score=(float)(100*Math.Min(Math.Min(topo,temp),Math.Min(ph,f.water))),
            thermal=temp,topo=topo,soil=ph,water=f.water,et=f.et,response=f.response,completion=f.completion};
    }
    // Relative ET deficit beyond 50%: no absolute extrapolation. A local Ym
    // is applicable only at this cell, crop, pH and greenhouse setting.
    readonly Dictionary<string,double> maxima=new Dictionary<string,double>();
    string YieldKey(int i,int k,double? ph,GreenhouseScenario cover){
        return string.Format(CultureInfo.InvariantCulture,"{0}|{1}|{2:R}|{3:R}|{4:R}|{5}",i,k,ph,
            cover==null?double.NaN:cover.meanTemperatureOffset,cover==null?1:cover.lightFraction,waterSettings.dynamicPhenology&&CropPhenology.Supports(crops[k]));
    }
    public double Maximum(int i,int k,double? ph,GreenhouseScenario cover){
        if(maxima.Count==0)return 0;double val;maxima.TryGetValue(YieldKey(i,k,ph,cover),out val);return val;
    }
    public void SetMaximum(int i,int k,double? ph,GreenhouseScenario cover,double kgDa){
        if(!(kgDa>=0&&kgDa<=100000))throw new ArgumentOutOfRangeException("kgDa");
        string key=YieldKey(i,k,ph,cover);if(kgDa==0)maxima.Remove(key);else maxima[key]=kgDa;
    }
    public double KgDa(int i,int k,double? ph,GreenhouseScenario cover,Result r){
        double y=Maximum(i,k,ph,cover);
        return y>0&&r.completion>=1&&r.et>=.5&&r.score>0&&r.response>0?y*r.response:double.NaN;
    }
    public string Production(int i,int k,bool irr,double? ph,GreenhouseScenario cover){
        var field=Evaluate(i,k,irr,ph);
        if(float.IsNaN(field.score))return "Üretim için veri veya uygun arazi yok.";
        var r=cover==null?field:Evaluate(i,k,irr,ph,cover);
        double y=KgDa(i,k,ph,cover,r);
        string note=r.completion<1?"Termal olgunluk hedefi tamamlanmadı. kg/da hesaplanmadı.":r.score<=0?"Kritik kısıt var. kg/da hesaplanmadı.":r.et<.5?"Su açığı %50’den fazla. kg/da hesaplanmadı.":
            double.IsNaN(y)?string.Format("Suya göre bağıl verim  %{0:F1}\nkg/da için yerel referans girin.",100*r.response):
            string.Format("Suya göre sezon verimi   {0:N1} kg/da",y);
        if(cover==null)return note;
        double open=KgDa(i,k,ph,null,field);
        double light=DailyLight(i,k,cover);
        string a=string.Format("Sezon puanı   Tarla {0:F1}   Sera {1:F1}\nSera ışınımı   ",field.score,r.score)+
            (light>=0?light.ToString("F1")+" MJ/m²/gün":"Veri eksik");
        if(!double.IsNaN(y)&&!double.IsNaN(open))
            return a+string.Format("\nTarla {0:N1}   Sera {1:N1} kg/da\nSenaryo farkı  {2:+0.0;-0.0;0} kg/da",open,y,y-open);
        return a+"\n"+note;
    }
}}
