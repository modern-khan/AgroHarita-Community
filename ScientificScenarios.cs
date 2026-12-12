using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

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
public static class ScientificScenarios {
    // Explicit sensitivity assumptions, not fitted crop parameters.
    public static double ShadedDemand(double light){
        if(!(light>=0&&light<=1))throw new ArgumentOutOfRangeException("light");
        return .35+.65*light;
    }
    public static double LightWaterYield(double ym,double et,double ky,double light){
        if(!(ym>=0&&light>=0&&light<=1&&et>=0&&et<=1&&ky>0&&ky<=3))return double.NaN;
        return ym*light*TerrainModel.Response(et,ky);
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
            double phHalfWidth,int awcHalfWidth,double kyRelative,double tempHalfWidth,double rainRelative,double petRelative){
        if(count<10||count>5000||!(phHalfWidth>=0&&phHalfWidth<=3&&awcHalfWidth>=0&&awcHalfWidth<=150&&
            kyRelative>=0&&kyRelative<=.9&&tempHalfWidth>=0&&tempHalfWidth<=10&&rainRelative>=0&&rainRelative<=.9&&petRelative>=0&&petRelative<=.9))
            throw new ArgumentOutOfRangeException("Belirsizlik aralıkları");
        var site=ReadSite(i,ph);if(!site.valid)throw new InvalidDataException("Arazi verisi eksik.");
        var ws=waterSettings;var random=new Random(seed);var scores=new double[count];var et=new double[count];int eligible=0;
        Func<double,double> sample=h=>(random.NextDouble()*2-1)*h;
        for(int n=0;n<count;n++){
            double p=Clamp(site.ph+sample(phHalfWidth),.01,14);
            int awc=(int)Math.Round(Clamp(ws.awc+sample(awcHalfWidth),20,300));
            double ky=Clamp(crops[k].ky_seasonal*(1+sample(kyRelative)),.01,3);
            Budget b;var r=Trial(i,k,full,p,cover,new WaterSettings(awc,ws.initial,ws.storms),ky,out b,
                sample(tempHalfWidth),1+sample(rainRelative),1+sample(petRelative));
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
        int missing=0;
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
                if(!Available(i,ph)){missing++;continue;}
                var r=Evaluate(i,k,wet,ph);
                if(!(r.score>0&&r.et>=.5&&r.response>0)){missing++;continue;}
                double y=ym*r.response;observed.Add(ya);predicted.Add(y);
                List<Tuple<double,double>> list;if(!groups.TryGetValue(a[3],out list)){list=new List<Tuple<double,double>>();groups.Add(a[3],list);}
                list.Add(Tuple.Create(ya,y));
            }
        }
        string report=string.Format("İklim normali taraması; gerçek sezon meteorolojisi değildir.\nTahmin kapsaması: {0}/{1}; hesap dışı: {2}.\n",observed.Count,observed.Count+missing,missing);
        if(observed.Count==0)return report+"Eşleşmiş geçerli tahmin yok.";
        var all=ScientificScenarios.Metrics(observed.ToArray(),predicted.ToArray());
        report+=string.Format("MAE {0:F2} | RMSE {1:F2} | Sapma {2:+0.00;-0.00;0.00} kg/da\n",all.mae,all.rmse,all.bias);
        foreach(var g in groups.OrderBy(v=>v.Key)){
            var m=ScientificScenarios.Metrics(g.Value.Select(v=>v.Item1).ToArray(),g.Value.Select(v=>v.Item2).ToArray());
            report+=string.Format("{0}: n={1}, MAE={2:F1}, RMSE={3:F1}, sapma={4:F1}\n",g.Key,m.count,m.mae,m.rmse,m.bias);
        }
        return report+"Yalnız geçerli tahminler değerlendirilir. Referans verim ve örnekler eğitim/kalibrasyondan bağımsız olmalıdır.";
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
        panel.Controls.Add(Caption("Bağımsız düzgün dağılımlar, sabit tohum 20261212. Girdi sınırları varsayımsaldır; güven aralığı değildir."));
        panel.Controls.Add(Group(Caption("Örnek"),samples,Caption("pH ±"),phRange,Caption("AWC ±"),awc));
        panel.Controls.Add(Group(Caption("Ky ± %"),ky,Caption("Sıcaklık ± °C"),temp));
        panel.Controls.Add(Group(Caption("Yağış ± %"),rain,Caption("PET ± %"),pet));
        var u=Caption("");panel.Controls.Add(u);
        panel.Controls.Add(ButtonFor("Simülasyonu çalıştır",()=>{
            try{
                var r=model.Uncertainty(i,k,full,ph,cover,(int)samples.Value,20261212,(double)phRange.Value,(int)awc.Value,
                    (double)ky.Value/100,(double)temp.Value,(double)rain.Value/100,(double)pet.Value/100);
                u.Text=string.Format("Puan P05 / P50 / P95: {0:F1} / {1:F1} / {2:F1}\nET %: {3:F1} / {4:F1} / {5:F1}\n35 puan ve üzeri senaryo: %{6:F1}",
                    r.low,r.median,r.high,r.etLow,r.etMedian,r.etHigh,100*r.eligibleFraction);
            }catch(Exception ex){u.Text=ex.Message;}
        }));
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
