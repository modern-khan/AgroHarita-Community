using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Threading;
using System.Threading.Tasks;

namespace AgroHarita {
public sealed class WeatherDay {
    public readonly double temperature,rain,et0;
    public WeatherDay(double temperature,double rain,double et0){
        if(!(temperature>=-90&&temperature<=65&&rain>=0&&rain<=1000&&et0>=0&&et0<=50))
            throw new InvalidDataException("Meteoroloji fiziksel sınır dışında.");
        this.temperature=temperature;this.rain=rain;this.et0=et0;
    }
}
// Input is local standard time (UTC+03), with no DST transitions. Hourly fluxes are increments, not rates.
public sealed class SeasonWeather {
    readonly Dictionary<DateTime,WeatherDay> values;
    public readonly bool hourly;
    SeasonWeather(Dictionary<DateTime,WeatherDay> v,bool h){values=v;hourly=h;}
    sealed class Hours {public int mask;public double t,p,e;}
    public WeatherDay At(DateTime date){
        WeatherDay day;if(!values.TryGetValue(date.Date,out day))
            throw new InvalidDataException("Meteoroloji günü eksik: "+date.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture));
        return day;
    }
    public static SeasonWeather Load(string path){
        var days=new Dictionary<DateTime,WeatherDay>();var hours=new Dictionary<DateTime,Hours>();
        using(var reader=new StreamReader(path)){
            string header=reader.ReadLine();bool hourly=header=="timestamp,temp_c,rain_mm,et0_mm";
            if(!hourly&&header!="date,temp_c,rain_mm,et0_mm")throw new InvalidDataException("Meteoroloji CSV başlığı geçersiz.");
            string line;int row=1;
            while((line=reader.ReadLine())!=null){
                if(string.IsNullOrWhiteSpace(line))continue;
                if(++row>200000)throw new InvalidDataException("Meteoroloji dosyası çok büyük.");
                var a=line.Split(',');DateTime date;
                if(a.Length!=4||!DateTime.TryParseExact(a[0],hourly?"yyyy-MM-dd'T'HH:mm":"yyyy-MM-dd",
                    CultureInfo.InvariantCulture,DateTimeStyles.None,out date)||date.Minute!=0)
                    throw new InvalidDataException("Meteoroloji tarih biçimi hatalı, satır "+row);
                var w=new WeatherDay(ScientificScenarios.Number(a[1]),ScientificScenarios.Number(a[2]),ScientificScenarios.Number(a[3]));
                if(!hourly){
                    if(days.ContainsKey(date))throw new InvalidDataException("Tekrarlanan meteoroloji günü.");
                    days.Add(date,w);
                }else{
                    Hours h;if(!hours.TryGetValue(date.Date,out h)){h=new Hours();hours.Add(date.Date,h);}
                    int bit=1<<date.Hour;if((h.mask&bit)!=0)throw new InvalidDataException("Tekrarlanan meteoroloji saati.");
                    h.mask|=bit;h.t+=w.temperature;h.p+=w.rain;h.e+=w.et0;
                }
            }
            if(hourly)foreach(var p in hours){
                if(p.Value.mask!=0xffffff)throw new InvalidDataException("Her gün 24 saat içermeli: "+p.Key.ToString("yyyy-MM-dd"));
                days.Add(p.Key,new WeatherDay(p.Value.t/24,p.Value.p,p.Value.e));
            }
            if(days.Count==0)throw new InvalidDataException("Meteoroloji serisi boş.");
            return new SeasonWeather(days,hourly);
        }
    }
}
public sealed class UncertaintyResult {
    public double low,median,high,eligibleFraction,etLow,etMedian,etHigh;
    public int samples;
}
public sealed class ValidationMetrics {
    public int count;
    public double mae,rmse,bias;
}
public sealed class ValidationCoverage {
    public int total,accepted,noData,zeroScore,lowEt,zeroResponse,incomplete;
    public double acceptedObservedSum,excludedObservedSum;
    public int Excluded{get{return total-accepted;}}
    public void Record(double observed,string reason){
        if(!(observed>=0&&observed<=100000))throw new ArgumentOutOfRangeException("observed");
        switch(reason){
            case "valid":accepted++;acceptedObservedSum+=observed;break;
            case "data":noData++;break;
            case "score":zeroScore++;break;
            case "et":lowEt++;break;
            case "response":zeroResponse++;break;
            case "maturity":incomplete++;break;
            default:throw new ArgumentException("Unknown exclusion reason");
        }
        total++;if(reason!="valid")excludedObservedSum+=observed;
    }
    public string Describe(){
        return string.Format("Kapsama: {0}/{1} (%{2:F1}); veri eksik/dışarıda: {3}; puan=0: {4}; ET<0,5: {5}; tepki=0: {6}; olgunlaşmamış: {9}.\nÖlçülen ortalama kg/da — dahil: {7}, hariç: {8}.",
            accepted,total,total>0?100.0*accepted/total:0,noData,zeroScore,lowEt,zeroResponse,
            accepted>0?(acceptedObservedSum/accepted).ToString("F1"):"—",Excluded>0?(excludedObservedSum/Excluded).ToString("F1"):"—",incomplete);
    }
}
public static class ScientificScenarios {
    // Explicit sensitivity assumptions, not fitted crop parameters.
    public static double ShadedDemand(double light){
        if(!(light>=0&&light<=1))throw new ArgumentOutOfRangeException("light");
        return .35+.65*light;
    }
    public static double LightSaturation(Crop c){
        if(c.light_saturation.HasValue)return c.light_saturation.Value;
        if(c.id=="lettuce_iceberg"||c.id=="spinach")return 2.5;
        if(c.id=="maize"||c.id=="sunflower"||c.id=="safflower"||c.id=="melon"||c.id=="watermelon")return .75;
        return 1.5;
    }
    public static double LightResponse(double light,double saturation){
        if(!(light>=0&&light<=1&&saturation>=0&&saturation<=8))throw new ArgumentOutOfRangeException("light");
        if(light==0||light==1||saturation<1e-6)return light;
        return (1-Math.Exp(-saturation*light))/(1-Math.Exp(-saturation));
    }
    public static double LightWaterYield(double ym,double et,double ky,double light,double saturation=0){
        if(!(ym>=0&&light>=0&&light<=1&&et>=0&&et<=1&&ky>0&&ky<=3))return double.NaN;
        return ym*LightResponse(light,saturation)*TerrainModel.Response(et,ky);
    }
    public static int Secondary(Result r){
        return (int)Math.Round(100*Math.Pow(Math.Max(0,r.thermal*r.water*r.soil*r.topo),.25),MidpointRounding.AwayFromZero);
    }
    public static int Compare(Result a,Result b){
        int primary=a.score.CompareTo(b.score);return primary!=0?primary:Secondary(a).CompareTo(Secondary(b));
    }
    internal static double Number(string value){
        double n;if(!double.TryParse(value,NumberStyles.Float,CultureInfo.InvariantCulture,out n)||double.IsNaN(n)||double.IsInfinity(n))
            throw new InvalidDataException("Sonlu ondalık sayı gerekli (nokta kullanın).");
        return n;
    }
    internal static double Quantile(double[] sorted,double p){
        double pos=(sorted.Length-1)*p;int low=(int)pos;return sorted[low]+(sorted[Math.Min(low+1,sorted.Length-1)]-sorted[low])*(pos-low);
    }
    // Mixture copula: uniform marginals; correlation rho in expectation before clipping.
    // A shared draw with probability |rho|, reflected for negative rho.
    public static double CorrelatedUniform(Random random,double first,double rho){
        if(random==null||!(first>=-1&&first<=1&&rho>=-1&&rho<=1))throw new ArgumentOutOfRangeException("rho");
        double chance=random.NextDouble(),independent=2*random.NextDouble()-1;
        return chance<Math.Abs(rho)?(rho<0?-first:first):independent;
    }
    public static ValidationMetrics Metrics(double[] observed,double[] predicted){
        if(observed==null||predicted==null||observed.Length!=predicted.Length||observed.Length==0)throw new ArgumentException("Eşleşmiş ölçüm gerekli.");
        double abs=0,sq=0,bias=0;
        for(int i=0;i<observed.Length;i++){
            if(!(observed[i]>=0&&observed[i]<=100000&&predicted[i]>=0&&predicted[i]<=100000))throw new ArgumentException("Verim sınır dışında.");
            double e=predicted[i]-observed[i];abs+=Math.Abs(e);sq+=e*e;bias+=e;
        }
        return new ValidationMetrics{count=observed.Length,mae=abs/observed.Length,rmse=Math.Sqrt(sq/observed.Length),bias=bias/observed.Length};
    }
}
public partial class TerrainModel {
    internal Budget ParcelWaterBudget(int i,int k,bool full,int day,double extra,double light,double? ph,WaterSettings ws){
        var s=ReadSite(i,ph);if(!s.valid)throw new InvalidDataException("Parsel su bütçesi için veri eksik.");
        var budget=new Budget();Simulate(s,k,-1,full,null,ws,budget,day,extra,light);return budget;
    }
    public Result WeatherSeason(int i,int k,bool full,double? ph,GreenhouseScenario cover,SeasonWeather weather,int sowingYear,out Budget budget){
        if(weather==null||sowingYear<1900||sowingYear>2200)throw new ArgumentException("Meteoroloji ve ekim yılı gerekli.");
        var s=ReadSite(i,ph);if(!s.valid)throw new InvalidDataException("Arazi verisi eksik.");
        var forcing=new List<WeatherDay>();int year=sowingYear,prev=-1;
        // Preserve catalog's 365-day calendar; leap day is explicitly excluded.
        foreach(var stage in days[k]){
            if(prev>=0&&stage.month<prev)year++;
            forcing.Add(weather.At(new DateTime(year,stage.month+1,stage.day+1)));prev=stage.month;
        }
        budget=new Budget();
        // The normal shortwave summary is not an observed weather value.
        var d=Simulate(s,k,-1,full,cover,waterSettings,budget,forcing:forcing.ToArray());
        budget.shortwave=double.NaN;
        s.drivers=new Drivers[crops.Length];s.drivers[k]=d;
        return Period(s,k,-1,full,cover).Value;
    }
    public UncertaintyResult Uncertainty(int i,int k,bool full,double? ph,GreenhouseScenario cover,int count,int seed,
            double phHalfWidth,int awcHalfWidth,double kyRelative,double tempHalfWidth,double rainRelative,double petRelative,
            double rainPetCorrelation=0,CancellationToken token=default(CancellationToken)){
        if(count<10||count>5000||!(rainPetCorrelation>=-1&&rainPetCorrelation<=1)||!(phHalfWidth>=0&&phHalfWidth<=3&&awcHalfWidth>=0&&awcHalfWidth<=150&&
            kyRelative>=0&&kyRelative<=.9&&tempHalfWidth>=0&&tempHalfWidth<=10&&rainRelative>=0&&rainRelative<=.9&&petRelative>=0&&petRelative<=.9))
            throw new ArgumentOutOfRangeException("Belirsizlik aralıkları");
        var site=ReadSite(i,ph);if(!site.valid)throw new InvalidDataException("Arazi verisi eksik.");
        var ws=waterSettings;var random=new Random(seed);var scores=new double[count];var et=new double[count];int eligible=0;
        Func<double,double> sample=h=>(random.NextDouble()*2-1)*h;
        for(int n=0;n<count;n++){
            token.ThrowIfCancellationRequested();
            double p=Clamp(site.ph+sample(phHalfWidth),.01,14);
            int awc=(int)Math.Round(Clamp(ws.awc+sample(awcHalfWidth),20,300));
            double ky=Clamp(crops[k].ky_seasonal*(1+sample(kyRelative)),.01,3);
            double temperature=sample(tempHalfWidth),rainDraw=sample(1);
            double petDraw=rainPetCorrelation==0?sample(1):ScientificScenarios.CorrelatedUniform(random,rainDraw,rainPetCorrelation);
            Budget b;var r=Trial(i,k,full,p,cover,new WaterSettings(awc,ws.initial,ws.storms,ws.dynamicPhenology),ky,out b,
                temperature,1+rainDraw*rainRelative,1+petDraw*petRelative);
            scores[n]=r.score;et[n]=100*b.ET;if(r.score>=RecommendationThreshold)eligible++;
        }
        Array.Sort(scores);Array.Sort(et);
        return new UncertaintyResult{samples=count,low=ScientificScenarios.Quantile(scores,.05),median=ScientificScenarios.Quantile(scores,.5),
            high=ScientificScenarios.Quantile(scores,.95),eligibleFraction=(double)eligible/count,
            etLow=ScientificScenarios.Quantile(et,.05),etMedian=ScientificScenarios.Quantile(et,.5),etHigh=ScientificScenarios.Quantile(et,.95)};
    }
    // Real observations only. Reference yield must come from independent local calibration.
    public string ValidateFields(string path){
        if(IsDemo)throw new InvalidOperationException("Saha doğrulaması gerçek il paketi gerektirir.");
        var observed=new List<double>();var predicted=new List<double>();
        var ids=new HashSet<string>(StringComparer.Ordinal);var groups=new Dictionary<string,List<Tuple<double,double>>>();
        var coverage=new ValidationCoverage();var cropCoverage=new Dictionary<string,ValidationCoverage>(StringComparer.Ordinal);
        using(var reader=new StreamReader(path)){
            if(reader.ReadLine()!="sample_id,lat,lon,crop_id,irrigated,ph,reference_kg_da,observed_kg_da")
                throw new InvalidDataException("Saha CSV başlığı geçersiz.");
            string line;int n=1;
            while((line=reader.ReadLine())!=null){
                if(string.IsNullOrWhiteSpace(line))continue;
                if(++n>100001)throw new InvalidDataException("Saha dosyası çok büyük.");
                var a=line.Split(',');
                if(a.Length!=8||string.IsNullOrWhiteSpace(a[0])||!ids.Add(a[0])||(a[4]!="0"&&a[4]!="1"))
                    throw new InvalidDataException("Saha satırı veya tekrarlanan örnek: "+n);
                double lat=ScientificScenarios.Number(a[1]),lon=ScientificScenarios.Number(a[2]);
                int k=Array.FindIndex(crops,c=>c.id==a[3]);bool wet=a[4]=="1";
                double? ph=string.IsNullOrWhiteSpace(a[5])?(double?)null:ScientificScenarios.Number(a[5]);
                double ym=ScientificScenarios.Number(a[6]),ya=ScientificScenarios.Number(a[7]);
                if(k<0||!(lat>=-90&&lat<=90&&lon>=-180&&lon<=180&&ym>0&&ym<=100000&&ya>=0&&ya<=100000)||
                    (ph.HasValue&&!(ph.Value>0&&ph.Value<=14)))throw new InvalidDataException("Saha girdisi geçersiz, satır "+n);
                int i=grids["terrain"].Cell(lat,lon);
                ValidationCoverage cc;if(!cropCoverage.TryGetValue(a[3],out cc)){cc=new ValidationCoverage();cropCoverage.Add(a[3],cc);}
                string reason="valid";Result r=new Result();
                if(!Available(i,ph))reason="data";
                else{
                    r=Evaluate(i,k,wet,ph);
                    if(!(r.score>0))reason="score";
                    else if(!(r.et>=.5))reason="et";
                    else if(!(r.completion>=1))reason="maturity";
                    else if(!(r.response>0))reason="response";
                }
                coverage.Record(ya,reason);cc.Record(ya,reason);
                if(reason!="valid")continue;
                double y=ym*r.response;observed.Add(ya);predicted.Add(y);
                List<Tuple<double,double>> list;if(!groups.TryGetValue(a[3],out list)){list=new List<Tuple<double,double>>();groups.Add(a[3],list);}
                list.Add(Tuple.Create(ya,y));
            }
        }
        string report="İklim normali taraması; gerçek sezon meteorolojisi değildir.\n"+coverage.Describe()+"\n";
        if(observed.Count>0){
            var all=ScientificScenarios.Metrics(observed.ToArray(),predicted.ToArray());
            report+=string.Format("Koşullu MAE {0:F2} | RMSE {1:F2} | Sapma {2:+0.00;-0.00;0.00} kg/da\n",all.mae,all.rmse,all.bias);
        }else report+="Eşleşmiş geçerli tahmin yok.\n";
        foreach(var g in cropCoverage.OrderBy(v=>v.Key)){
            report+="\n"+g.Key+": "+g.Value.Describe()+"\n";
            List<Tuple<double,double>> pairs;
            if(groups.TryGetValue(g.Key,out pairs)){
                var m=ScientificScenarios.Metrics(pairs.Select(v=>v.Item1).ToArray(),pairs.Select(v=>v.Item2).ToArray());
                report+=string.Format("Koşullu MAE={0:F1}, RMSE={1:F1}, sapma={2:F1}\n",m.mae,m.rmse,m.bias);
            }else report+="Geçerli tahmin yok; hata metriği hesaplanmadı.\n";
        }
        return report+"Hariç örnekler sıfır tahmin sayılmaz. Koşullu hata tüm tarlalara genellenemez; kapsama ve gözlenen verim farkları seçim yanlılığına işaret edebilir. Referans verim ve örnekler kalibrasyondan bağımsız olmalıdır.";
    }
}
public sealed partial class DesktopWindow {
    void AddScientificTabs(TabControl pages,int i,int k,bool full,double? ph,GreenhouseScenario cover){
        var uncertaintyPage=new TabPage("Monte Carlo");pages.TabPages.Add(uncertaintyPage);
        var panel=ScrollPage(uncertaintyPage);
        var samples=Input("Örnek",10,5000,500);
        var phRange=Input("pH ±",0,3,.3,2);
        var awc=Input("AWC ± mm/m",0,150,30);
        var ky=Input("Ky ± %",0,90,15);
        var temp=Input("Sıcaklık ± °C",0,10,1,1);
        var rain=Input("Yağış ± %",0,90,20);
        var pet=Input("PET ± %",0,90,15);
        var corr=Input("Yağış / PET korelasyonu %",-100,100,0);
        panel.Controls.Add(Caption("Düzgün marjinaller, yağış–PET için isteğe bağlı karışım kopulası, diğer girdiler bağımsız. Korelasyon ve sınırlar varsayımsaldır; güven aralığı değildir."));
        panel.Controls.Add(Group(Caption("Yağış/PET korelasyonu %"),corr));
        panel.Controls.Add(Group(Caption("Örnek"),samples,Caption("pH ±"),phRange,Caption("AWC ±"),awc));
        panel.Controls.Add(Group(Caption("Ky ± %"),ky,Caption("Sıcaklık ± °C"),temp));
        panel.Controls.Add(Group(Caption("Yağış ± %"),rain,Caption("PET ± %"),pet));
        var u=Caption("");panel.Controls.Add(u);
        var start=new Button{Text="Simülasyonu çalıştır",AutoSize=true};
        var stop=new Button{Text="İptal",AutoSize=true,Enabled=false};
        var inputs=new Control[]{samples,phRange,awc,ky,temp,rain,pet,corr};
        CancellationTokenSource running=null;
        var host=pages.FindForm();
        // OpenBalance constructs tabs before attaching them to its modal window.
        pages.HandleCreated+=(o,e)=>{
            host=pages.FindForm();
            if(host!=null)host.FormClosing+=(sender,args)=>{if(running!=null){running.Cancel();args.Cancel=true;}};
        };
        pages.Disposed+=(o,e)=>{if(running!=null)running.Cancel();};
        stop.Click+=(o,e)=>{if(running!=null)running.Cancel();};
        start.Click+=async (o,e)=>{
            if(running!=null)return;
            int count=(int)samples.Value,aw=(int)awc.Value;
            double phr=(double)phRange.Value,kyr=(double)ky.Value/100,tr=(double)temp.Value,
                rr=(double)rain.Value/100,pr=(double)pet.Value/100,rho=(double)corr.Value/100;
            running=new CancellationTokenSource();var token=running.Token;
            start.Enabled=false;stop.Enabled=true;foreach(var input in inputs)input.Enabled=false;
            u.Text="Simülasyon çalışıyor…";
            try{
                var r=await Task.Run(()=>model.Uncertainty(i,k,full,ph,cover,count,20261212,phr,aw,kyr,tr,rr,pr,rho,token));
                if(!u.IsDisposed)u.Text=string.Format("Puan P05 / P50 / P95: {0:F1} / {1:F1} / {2:F1}\nET %: {3:F1} / {4:F1} / {5:F1}\n35 puan ve üzeri senaryo: %{6:F1} | ρ={7:F2}",
                    r.low,r.median,r.high,r.etLow,r.etMedian,r.etHigh,100*r.eligibleFraction,rho);
            }catch(OperationCanceledException){if(!u.IsDisposed)u.Text="Simülasyon iptal edildi.";}
            catch(Exception ex){if(!u.IsDisposed)u.Text=ex.Message;}
            finally{running.Dispose();running=null;if(!start.IsDisposed){start.Enabled=true;stop.Enabled=false;foreach(var input in inputs)input.Enabled=true;}}
        };
        panel.Controls.Add(Group(start,stop));
        var weatherPage=new TabPage("Günlük / saatlik hava");pages.TabPages.Add(weatherPage);
        var wp=ScrollPage(weatherPage);var year=Input("Ekim yılı",1900,2200,DateTime.Now.Year);
        wp.Controls.Add(Caption("Seçili nokta için günlük veya saatlik CSV; sıcaklık °C, yağış ve ET0 mm. Saatlik değerler artış, UTC+03. Eksik gün reddedilir; 29 Şubat katalog takviminde yoktur."));
        wp.Controls.Add(Group(Caption("Ekim yılı"),year));
        var wr=Caption("");wp.Controls.Add(wr);
        wp.Controls.Add(ButtonFor("Meteoroloji CSV seç ve hesapla",()=>{
            using(var dialog=new OpenFileDialog{Filter="CSV (*.csv)|*.csv"}){
                if(dialog.ShowDialog(this)!=DialogResult.OK)return;
                try{
                    var weather=SeasonWeather.Load(dialog.FileName);Budget b;
                    var r=model.WeatherSeason(i,k,full,ph,cover,weather,(int)year.Value,out b);
                    double y=model.KgDa(i,k,ph,cover,r);
                    wr.Text=string.Format("{0} seri | Puan {1:F1} | ET %{2:F1}\nYağış {3:F1}, sulama {4:F1}, akış {5:F1}, drenaj {6:F1} mm\nSu bakiye farkı {7:F6} mm\n{8}",
                        weather.hourly?"Saatlikten günlük":"Günlük",r.score,100*b.ET,b.precip,b.irrigation,b.runoff,b.drain,b.Residual,
                        double.IsNaN(y)?"Yerel verim hesaplanmadı.":"Suya göre "+y.ToString("F1")+" kg/da");
                }catch(Exception ex){wr.Text=ex.Message;}
            }
        }));
        var fieldPage=new TabPage("Saha doğrulaması");pages.TabPages.Add(fieldPage);
        var fp=ScrollPage(fieldPage);fp.Controls.Add(Caption("Bağımsız gerçek hasat ölçümlerini ve yerel referans verimi CSV olarak sağlayın. Normal iklim taraması; tahmin kapsaması ve hata ölçütleri raporlanır."));
        var fr=Caption("");fp.Controls.Add(fr);
        var select=ButtonFor("Saha CSV seç ve değerlendir",()=>{
            using(var dialog=new OpenFileDialog{Filter="CSV (*.csv)|*.csv"}){
                if(dialog.ShowDialog(this)!=DialogResult.OK)return;
                try{fr.Text=model.ValidateFields(dialog.FileName);}catch(Exception ex){fr.Text=ex.Message;}
            }
        });
        select.Enabled=!TerrainModel.IsDemo;fp.Controls.Add(select);
        if(TerrainModel.IsDemo)fp.Controls.Add(Caption("Demo verileriyle gerçek saha doğrulaması yapılamaz."));
    }
}
}
