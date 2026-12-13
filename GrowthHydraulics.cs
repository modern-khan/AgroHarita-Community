using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

namespace AgroHarita {
public sealed class HydraulicSoil {
    public readonly double fieldCapacity,wiltingPoint,saturation,ks;
    public HydraulicSoil(double fc,double wp,double sat,double conductivity){
        if(!(wp>=0&&wp<fc&&fc<sat&&sat<=.8&&conductivity>0&&conductivity<=500))
            throw new ArgumentException("0 ≤ solma < tarla kapasitesi < doygunluk ≤ 0,8; Ks 0–500 mm/saat.");
        fieldCapacity=fc;wiltingPoint=wp;saturation=sat;ks=conductivity;
    }
    public double Available(double depth){return 1000*(fieldCapacity-wiltingPoint)*depth;}
    // Effective conductivity-limited event: no Green-Ampt suction or Richards claim.
    public double Infiltration(double rain,double hours){return Math.Min(rain,ks*hours);}
}
// Shared thermal-stage/root progression for the main engine and hydraulic sandbox.
public sealed class CropPhenology {
    public readonly double baseTemp,target,initialFraction;
    readonly double ini,dev,mid,late,kIni,kMid,kEnd,maxRoot,total;
    public CropPhenology(Crop crop,double t,double target,double fraction){
        baseTemp=t;this.target=target;initialFraction=fraction;
        ini=crop.stage_days["ini"];dev=crop.stage_days["dev"];mid=crop.stage_days["mid"];late=crop.stage_days["late"];
        total=ini+dev+mid+late;kIni=crop.kc["ini"];kMid=crop.kc["mid"];kEnd=crop.kc["end"];maxRoot=crop.root_depth_m;
    }
    public static bool Supports(Crop c){return !c.season_type.StartsWith("perennial_",StringComparison.Ordinal);}
    public static void Validate(Crop c){
        if((c.gdd_base_c.HasValue&&!(c.gdd_base_c.Value>=-20&&c.gdd_base_c.Value<=40))||
            (c.gdd_target.HasValue&&!(c.gdd_target.Value>=50&&c.gdd_target.Value<=10000))||
            (c.initial_root_fraction.HasValue&&!(c.initial_root_fraction.Value>=.01&&c.initial_root_fraction.Value<=1))||
            (c.light_saturation.HasValue&&!(c.light_saturation.Value>=0&&c.light_saturation.Value<=8)))
            throw new InvalidDataException("GDD veya ışık senaryosu parametresi geçersiz: "+c.id);
    }
    public static CropPhenology ForCrop(Crop c){
        double t=c.gdd_base_c??(c.season_type=="winter_cereal"?0:c.season_type.StartsWith("summer_",StringComparison.Ordinal)?10:5);
        // Provisional defaults, not experimentally identified cultivar thermal requirements.
        double total=c.stage_days.Values.Sum();
        double target=c.gdd_target??(c.season_type=="winter_cereal"?1600:Math.Max(50,Math.Min(10000,.8*total*Math.Max(5,(c.ecocrop.temp_min_opt+c.ecocrop.temp_max_opt)/2-t))));
        return new CropPhenology(c,t,target,c.initial_root_fraction??.2);
    }
    public double Advance(double gdd,double temperature){return gdd+Math.Max(0,temperature-baseTemp);}
    public double Progress(double gdd){return TerrainModel.Clamp(gdd/target,0,1);}
    public double Depth(double gdd){double phase=Progress(gdd)*total;return maxRoot*(initialFraction+(1-initialFraction)*TerrainModel.Clamp((phase-ini)/dev,0,1));}
    public double Kc(double gdd,out string stage){
        double fraction=Progress(gdd),phase=fraction*total;
        if(phase<ini){stage="Başlangıç";return kIni;}
        if(phase<ini+dev){stage="Gelişme";return kIni+(kMid-kIni)*(phase-ini)/dev;}
        if(phase<ini+dev+mid){stage="Orta";return kMid;}
        stage=fraction>=1?"Olgun":"Son";return kMid+(kEnd-kMid)*TerrainModel.Clamp((phase-ini-dev-mid)/late,0,1);
    }
}
public sealed class GrowthOptions {
    public readonly double baseTemp,targetGdd,initialFraction,stormHours;
    public readonly HydraulicSoil soil;
    public GrowthOptions(double t,double gdd,double fraction,double hours,HydraulicSoil soil){
        if(!(t>=-20&&t<=60&&gdd>=50&&gdd<=10000&&fraction>=.01&&fraction<=1&&hours>0&&hours<=24)||soil==null)
            throw new ArgumentException("Gelişim girdileri geçersiz.");
        baseTemp=t;targetGdd=gdd;initialFraction=fraction;stormHours=hours;this.soil=soil;
    }
}
public sealed class GrowthResult {
    public double initialDepth,finalDepth,initial,final,rootEntry,rain,runoff,drain,irrigation,demand,actual,gdd,progress;
    public int days;
    public string stage;
    public readonly List<GrowthDay> timeline=new List<GrowthDay>();
    public double Residual{get{return initial+rootEntry+rain+irrigation-runoff-drain-actual-final;}}
    public double ET{get{return demand>0?actual/demand:0;}}
}
public sealed class GrowthDay {
    public int day;public double gdd,depth,kc,store,capacity,demand,actual,runoff;
    public string stage;
}
public partial class TerrainModel {
    public GrowthResult GrowthSeason(int i,int k,bool full,double? ph,GreenhouseScenario cover,GrowthOptions opt,
        SeasonWeather observed=null,int sowingYear=2001){
        if(opt==null||k<0||k>=crops.Length||sowingYear<1900||sowingYear>2200)throw new ArgumentException("Senaryo geçersiz.");
        var site=ReadSite(i,ph);if(!site.valid)throw new InvalidDataException("Arazi verisi eksik.");
        var crop=crops[k];var ws=waterSettings;var soil=opt.soil;
        var phenology=new CropPhenology(crop,opt.baseTemp,opt.targetGdd,opt.initialFraction);
        var r=new GrowthResult{initialDepth=phenology.Depth(0),stage="Başlangıç"};
        double depth=r.initialDepth,capacity=soil.Available(depth),store=capacity*ws.initial/100.0;
        r.initial=store;double offset=cover==null?0:cover.meanTemperatureOffset;
        int year=sowingYear,prev=-1;
        foreach(var d in days[k]){
            if(prev>=0&&d.month<prev)year++;
            prev=d.month;
            var date=new DateTime(year,d.month+1,d.day+1);
            var obs=observed==null?null:observed.At(date);
            double temp=(obs==null?ClimateValue(0,d.month,site.climate):obs.temperature)+offset;
            r.gdd=phenology.Advance(r.gdd,temp);
            double fraction=phenology.Progress(r.gdd);
            double nextDepth=phenology.Depth(r.gdd);
            double nextCapacity=soil.Available(nextDepth);
            double entry=Math.Max(0,nextCapacity-capacity)*ws.initial/100.0;
            store+=entry;r.rootEntry+=entry;capacity=nextCapacity;depth=nextDepth;
            double kc=phenology.Kc(r.gdd,out r.stage);
            double rain=0;
            if(cover==null){
                if(obs!=null)rain=obs.rain;
                else if((d.day+1)*ws.storms/MonthDays[d.month]!=d.day*ws.storms/MonthDays[d.month])
                    rain=ClimateValue(1,d.month,site.climate)/ws.storms;
            }
            double accepted=soil.Infiltration(rain,opt.stormHours),runoff=rain-accepted;
            // Root bucket stores available water up to field capacity. Excess drains the same day.
            store+=accepted;double drain=Math.Max(0,store-capacity);store-=drain;
            double et0=obs==null?ClimateValue(2,d.month,site.climate)/MonthDays[d.month]:obs.et0;
            double demand=et0*kc*ScientificScenarios.ShadedDemand(cover==null?1:cover.lightFraction);
            double critical=(1-Clamp(crop.depletion_fraction_p+.04*(5-demand),.1,.8))*capacity;
            double supplement=full?Math.Max(0,Math.Max(demand,critical)-store):0;
            store+=supplement;
            double actual=Math.Min(store,full?demand:demand*Math.Min(1,store/critical));store-=actual;
            // High ET0 on a very shallow root system can require more than bucket capacity;
            // irrigation is applied within the day, and any residual excess is drained.
            double more=Math.Max(0,store-capacity);store-=more;drain+=more;
            r.days++;r.rain+=rain;r.runoff+=runoff;r.drain+=drain;r.irrigation+=supplement;r.demand+=demand;r.actual+=actual;
            r.timeline.Add(new GrowthDay{day=r.days,gdd=r.gdd,depth=depth,kc=kc,store=store,capacity=capacity,
                demand=demand,actual=actual,runoff=runoff,stage=r.stage});
            r.progress=fraction;if(fraction>=1)break;
        }
        r.final=store;r.finalDepth=depth;return r;
    }
}
public sealed partial class DesktopWindow {
    void AddGrowthTab(TabControl pages,int i,int k,bool full,double? ph,GreenhouseScenario cover){
        var page=new TabPage("Kök gelişimi / toprak");pages.TabPages.Add(page);
        var panel=ScrollPage(page);
        panel.Controls.Add(Caption("Deneysel GDD + kök su dengesi. Katalog evre oranları kullanılır; GDD eşiğini çeşide göre girin. Sera ET talebi ışık geçirgenliğiyle yaklaşık ölçeklenir. Bu özel hidrolik sekmenin girdileri haritayı değiştirmez; ana motor modu Sezon ve referans sekmesindedir."));
        var profile=CropPhenology.ForCrop(model.crops[k]);
        var t=Input("Taban sıcaklık",-20,60,profile.baseTemp,1);var gdd=Input("Olgunluk GDD",50,10000,profile.target,1);
        var root=Input("İlk kök %",1,100,100*profile.initialFraction,1);var hours=Input("Olay süresi saat",1,24,4,1);
        panel.Controls.Add(Group(Caption("Taban °C"),t,Caption("Hedef °C-gün"),gdd,Caption("İlk kök %"),root));
        var soilType=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=180};
        soilType.Items.AddRange(new object[]{"Kum (örnek)","Tın (örnek)","Kil (örnek)","Ölçülen / özel"});
        var fc=Input("Tarla kapasitesi %",1,79,28,1);var wp=Input("Solma noktası %",0,78,12,1);
        var sat=Input("Doygunluk %",2,80,43,1);var ks=Input("Ks mm/saat",1,500,12,1);
        soilType.SelectedIndexChanged+=(o,e)=>{
            int n=soilType.SelectedIndex;
            if(n==0){fc.Value=15;wp.Value=5;sat.Value=40;ks.Value=60;}
            if(n==1){fc.Value=28;wp.Value=12;sat.Value=43;ks.Value=12;}
            if(n==2){fc.Value=40;wp.Value=25;sat.Value=50;ks.Value=3;}
        };soilType.SelectedIndex=1;
        panel.Controls.Add(Group(Caption("Toprak senaryosu"),soilType,Caption("Yağış saat"),hours));
        panel.Controls.Add(Group(Caption("FC %"),fc,Caption("WP %"),wp,Caption("SAT %"),sat,Caption("Ks mm/h"),ks));
        panel.Controls.Add(Caption("Örnek değerler ölçüm değildir. AWC=1000(FC−WP). Ks×olay süresi sızmayı sınırlar. Doygunluk doğrulama girdisidir; dinamik doygunluk çözülmez."));
        var year=Input("Ekim yılı",1900,2200,DateTime.Now.Year);
        panel.Controls.Add(Group(Caption("CSV ekim yılı"),year));
        var report=Caption("");panel.Controls.Add(report);
        GrowthResult last=null;
        Action<SeasonWeather> run=weather=>{
            try{
                var soil=new HydraulicSoil((double)fc.Value/100,(double)wp.Value/100,(double)sat.Value/100,(double)ks.Value);
                last=model.GrowthSeason(i,k,full,ph,cover,new GrowthOptions((double)t.Value,(double)gdd.Value,(double)root.Value/100,(double)hours.Value,soil),weather,(int)year.Value);
                report.Text=string.Format("Gün {0} | GDD {1:F1} | Evre {2} | Hedef %{3:F1}\nKök {4:F2} → {5:F2} m | AWC {6:F1} mm/m\nET %{7:F1} | Sulama {8:F1} | Akış {9:F1} | Drenaj {10:F1} mm\nYeni kök bölgesinden su {11:F1} mm | Bakiye {12:F6} mm\n{13}",
                    last.days,last.gdd,last.stage,100*last.progress,last.initialDepth,last.finalDepth,soil.Available(1),100*last.ET,last.irrigation,last.runoff,last.drain,last.rootEntry,last.Residual,
                    last.progress<1?"Katalog sezonunda hedef GDD tamamlanmadı; hasat tahmini yok.":"Termal hedef tamamlandı (kalibre edilmemiş).");
            }catch(Exception ex){last=null;report.Text=ex.Message;}
        };
        panel.Controls.Add(ButtonFor("İklim normaliyle hesapla",()=>run(null)));
        panel.Controls.Add(ButtonFor("Günlük / saatlik CSV ile hesapla",()=>{
            using(var d=new OpenFileDialog{Filter="CSV (*.csv)|*.csv"})if(d.ShowDialog(this)==DialogResult.OK)
                try{run(SeasonWeather.Load(d.FileName));}catch(Exception ex){last=null;report.Text=ex.Message;}
        }));
        panel.Controls.Add(ButtonFor("Günlük sonuçları CSV kaydet",()=>{
            if(last==null)return;
            using(var d=new SaveFileDialog{Filter="CSV (*.csv)|*.csv",FileName="growth.csv"})if(d.ShowDialog(this)==DialogResult.OK)
                try{using(var w=new StreamWriter(d.FileName)){
                    w.WriteLine("day,gdd,stage,root_m,kc,water_mm,capacity_mm,et_demand_mm,et_actual_mm,runoff_mm");
                    foreach(var a in last.timeline)w.WriteLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                        "{0},{1:R},{2},{3:R},{4:R},{5:R},{6:R},{7:R},{8:R},{9:R}",a.day,a.gdd,a.stage,a.depth,a.kc,a.store,a.capacity,a.demand,a.actual,a.runoff));
                }}catch(Exception ex){report.Text=ex.Message;}
        }));
    }
}
}
