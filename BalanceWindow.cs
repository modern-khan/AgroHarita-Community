using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
namespace AgroHarita {
public sealed partial class DesktopWindow {
    int Nearby(int i){
        int w=model.region.width,x=i%w,y=i/w,found=-1;
        double best=double.MaxValue,scale=Math.Cos(model.Lat(i)*Math.PI/180);
        for(int b=-60;b<=60;b++)for(int a=-80;a<=80;a++){
            double d=b*b+a*a*scale*scale;
            if(d>=best||x+a<0||x+a>=w)continue;
            int j=(y+b)*w+x+a;
            if(model.Inside(j)&&model.LandAt(j)==LandType.Cropland&&model.Available(j,null)){found=j;best=d;}
        }
        return found;
    }
    void FindField(){
        int j=Nearby(inspectedCell);
        if(j<0){MessageBox.Show(this,"Yakın çevrede verisi tam tarla hücresi bulunamadı.");return;}
        latitude.Text=model.Lat(j).ToString("F7");longitude.Text=model.Lon(j).ToString("F7");GoToCoordinate();
    }
    NumericUpDown Input(string name,int min,int max,double value,int decimals=0){
        return new NumericUpDown{AccessibleName=name,Minimum=min,Maximum=max,DecimalPlaces=decimals,
            Value=(decimal)value,Width=92,ThousandsSeparator=true};
    }
    DateTimePicker StageDate(int day){
        return new DateTimePicker{Format=DateTimePickerFormat.Custom,CustomFormat="dd MMMM",
            MinDate=new DateTime(2001,1,1),MaxDate=new DateTime(2001,12,31),
            Value=new DateTime(2001,1,1).AddDays(day-1),ShowUpDown=true,Width=126};
    }
    void AddStageTab(TabControl pages,int cell,int k){
        var page=new TabPage("Hassas dönemde don");pages.TabPages.Add(page);
        var panel=ScrollPage(page);
        var c=model.crops[k];
        var from=StageDate(c.sowing_doy);var to=StageDate((c.sowing_doy+model.Length(k)-2)%365+1);
        var threshold=Input("Dış hava eşiği °C",-50,10,Threshold,1);threshold.Increment=.1M;
        panel.Controls.Add(Heading("Çiçeklenme, fide veya seçtiğiniz başka bir dönem"));
        panel.Controls.Add(Caption("Başlangıçta ürünün tüm takvimi seçilidir. Çeşidinizin hassas günlerini ve eşiği girin.\nİki uç gün de dahildir. Bitiş daha erkense dönem yıl sonunu aşar."));
        panel.Controls.Add(Group(Caption("Başlangıç"),from,Caption("Bitiş"),to,Caption("Eşik (°C)"),threshold));
        var summary=Heading("");panel.Controls.Add(summary);
        panel.Controls.Add(Caption(TerrainModel.IsDemo?"Sentetik don serisi. Gerçek don riskini veya hasarı göstermez.":"ERA5-Land, 1991–2020. Yaklaşık 8,5 × 11 km hücrede 2 m dış hava minimumu.\nBu sıklık bir hasar olasılığı değildir. Çukurda soğuk hava birikmesi, gerçek çiçeklenme\ntarihi ve sera içi gece sıcaklığı bilinmiyor. Puanı ve verimi değiştirmez."));
        Action recalc=()=>{
            byte value=model.FrostWindow(cell,from.Value.DayOfYear,to.Value.DayOfYear,(double)threshold.Value);
            summary.Text=value==FrostProfile.Outside?"Don arşivi eksik":string.Format(
                "En az bir gün ≤ {0:F1} °C   ·   {1} / {2} yıl   ·   %{3:F1}",threshold.Value,value,FrostHistory.Years,100.0*value/FrostHistory.Years);
        };
        from.ValueChanged+=(o,e)=>recalc();to.ValueChanged+=(o,e)=>recalc();threshold.ValueChanged+=(o,e)=>recalc();
        recalc();
    }
    Action AddTrials(TabControl pages,int cell,int k,bool full,double? measured,GreenhouseScenario roof){
        var page=new TabPage("Suya duyarlılık");pages.TabPages.Add(page);
        var c=model.crops[k];var grid=ResultGrid("Sezon senaryolarını karşılaştır");
        Column(grid,"Değişen girdi",160,null);Column(grid,"Puan",60,"F1");
        Column(grid,"ET %",60,"F1");Column(grid,"Sulama mm",80,"F1");
        Column(grid,"Verim %",74,"F1");Column(grid,"kg/da",78,"N1");
        grid.Dock=DockStyle.Fill;page.Padding=new Padding(10);page.Controls.Add(grid);
        bool maize=roof==null&&c.id=="maize";
        var note=Caption("Her satır yalnızca yazan girdiyi değiştirir. Bu örnekler bir güven aralığı vermez.\n"+
            "ET % karşılanan su talebidir. Verim % tam sulamadaki referansa göredir.\n"+
            "Açık %50’yi aşarsa veya kritik kısıt varsa verim yazılmaz."+
            (maize?"\nAnkara mısır denemesi Ky = 0,96 (Yıldırım ve Kodal, 1998). FAO-66 Ky = 1,25.":""));
        note.Dock=DockStyle.Top;note.Padding=new Padding(4,6,2,12);page.Controls.Add(note);
        return ()=>{
            grid.Rows.Clear();var w=model.waterSettings;
            Action<string,WaterSettings,double> add=(title,settings,ky)=>{
                Budget b;var r=model.Trial(cell,k,full,measured,roof,settings,ky,out b);
                double y=model.KgDa(cell,k,measured,roof,r);
                grid.Rows.Add(title,r.score,r.et*100,b.irrigation,(r.et>=.5&&r.score>0)?(object)(100*r.response):null,
                    double.IsNaN(y)?null:(object)y);
            };
            add("Uygulanan ayarlar",w,c.ky_seasonal);
            foreach(int a in new[]{90,170})if(a!=w.awc)add("Depo "+a+" mm/m",new WaterSettings(a,w.initial,w.storms,w.dynamicPhenology),c.ky_seasonal);
            foreach(int p in new[]{25,75})if(p!=w.initial)add("Başlangıç %"+p,new WaterSettings(w.awc,p,w.storms,w.dynamicPhenology),c.ky_seasonal);
            if(roof==null)foreach(int n in new[]{2,8})if(n!=w.storms)add(n+" yağış/ay",new WaterSettings(w.awc,w.initial,n,w.dynamicPhenology),c.ky_seasonal);
            if(maize){add("Ankara Ky 0,96",w,.96);if(c.ky_seasonal!=1.25)add("FAO Ky 1,25",w,1.25);}
            grid.ClearSelection();
        };
    }
    void OpenBalance(){
        int i=inspectedCell;if(renderRequest!=null||!model.Available(i,LabPh))return;
        int k=SelectedCrop<0?LeadingCrop(i,currentRanking):SelectedCrop;
        if(k<0)return;
        var c=model.crops[k];var ws=model.waterSettings;var measured=LabPh;var roof=cover;
        bool full=irrigation.Checked;
        using(var window=new Form{Text="Su dengesi ve yerel verim"+TerrainModel.DemoLabel,Font=Font,BackColor=Color.White,ForeColor=Ink,
            Size=new Size(770,690),MinimumSize=new Size(630,450),StartPosition=FormStartPosition.CenterParent,Padding=new Padding(12)}){
            var pages=new TabControl{Dock=DockStyle.Fill};
            TabPage summaryPage=new TabPage("Sezon ve referans"),runonPage=new TabPage("35 mm ek yağış");
            pages.TabPages.Add(summaryPage);pages.TabPages.Add(runonPage);window.Controls.Add(pages);
            AddStageTab(pages,i,k);
            var trials=AddTrials(pages,i,k,full,measured,roof);
            AddScientificTabs(pages,i,k,full,measured,roof);
            AddGrowthTab(pages,i,k,full,measured,roof);
            AddSpectralTab(pages,i);
            var caption=Heading(string.Format("{0}   /   {1:F5}° K   {2:F5}° D   /   {3}",c.name_tr,model.Lat(i),model.Lon(i),roof==null?"Açık tarla":"Sera"));
            caption.Dock=DockStyle.Top;caption.Padding=new Padding(5,5,4,9);window.Controls.Add(caption);
            var panel=ScrollPage(summaryPage);var eventPanel=ScrollPage(runonPage);
            var field=Input("Açık tarla referansı kg/da",0,100000,model.Maximum(i,k,measured,null),1);
            var indoor=Input("Sera referansı kg/da",0,100000,roof==null?0:model.Maximum(i,k,measured,roof),1);
            var awc=Input("Kullanılabilir su mm/m",20,300,ws.awc);
            var initial=Input("İlk doluluk %",0,100,ws.initial);
            var events=Input("Yağış olayı/ay",1,28,ws.storms);
            var dynamic=new CheckBox{Text="Dinamik GDD / kök / Kc (deneysel, tüm harita)",AutoSize=true,Checked=ws.dynamicPhenology};
            var profile=CropPhenology.ForCrop(c);
            panel.Controls.Add(Heading("Kök bölgesi   /   Tüm harita için senaryo"));
            panel.Controls.Add(Group(Caption("Depo (mm/m)"),awc,Caption("İlk doluluk (%)"),initial,Caption("Yağış/ay"),events));
            panel.Controls.Add(dynamic);
            panel.Controls.Add(Caption(CropPhenology.Supports(c)?string.Format("Bu ürün: taban {0:F1} °C, hedef {1:F0} °C-gün, ilk kök %{2:F0}. Katalog takvimi üst sınırdır. Varsayımsal grup değerleri; crops.local.json içinde gdd_base_c, gdd_target, initial_root_fraction değiştirilebilir.",profile.baseTemp,profile.target,100*profile.initialFraction):"Çok yıllık bitkiler ana motorda sabit takvim/kök ile kalır; GDD olgunluğu uygulanmaz."));
            panel.Controls.Add(Caption("Depo, tarla kapasitesi ile solma noktası farkıdır. Her ayın yağışı eşit olaylara bölünür."));
            panel.Controls.Add(Caption(string.Format("Kök {0:0.##} m ({3})   ·   Eşik p = {1:0.##}   ·   Ky = {2:0.##} ({4})",
                c.root_depth_m,c.depletion_fraction_p,c.ky_seasonal,c.root_source=="FAO56_T22"?"FAO-56":"benzer grup",
                c.ky_source=="FAO66_T1"?"FAO-66":"senaryo katsayısı")));
            panel.Controls.Add(Heading("Susuzluk stresi olmayan yerel verim   /   kg/da"));
            panel.Controls.Add(Caption("Aynı konum, çeşit, takvim ve ortamda tam sulama ile ulaşılabilir sezon verimini girin.\n0 boş bırakır. Girdi yalnızca bu oturum, ürün, konum, pH ve sera ayarları için geçerlidir."));
            indoor.Enabled=roof!=null;
            panel.Controls.Add(Group(Caption("Açık tarla"),field,Caption("Sera"),indoor));
            panel.Controls.Add(Caption((c.reference_kind=="ankara_2024"?"2024 Ankara il ortalaması":"Önceki katalog değeri")+"   "+
                (c.reference_yield_t_ha*100).ToString("N0")+" kg/da   ·   Yalnızca karşılaştırma için"));
            var report=Caption("");report.ForeColor=Teal;panel.Controls.Add(report);
            var day=Input("Olay günü",1,model.Length(k),Math.Ceiling(model.Length(k)*.5));
            var limit=Input("Sızma sınırı mm/olay",0,250,45);
            var capture=Input("Üstten gelen suyun yayılan yüzdesi",0,100,10);
            eventPanel.Controls.Add(Heading("Üst havzadan gelen su   /   Tek alıcı hücre"));
            eventPanel.Controls.Add(Caption("Açık tarlada normal yağışa eklenen 35 mm’lik tek olay. Girdiler varsayımsaldır.\nEtkisi yalnızca burada hesaplanır. Ekim veya gelişim başlangıcı 1. gündür."));
            eventPanel.Controls.Add(Group(Caption("Gün"),day,Caption("Sızma sınırı (mm)"),limit,Caption("Yayılan (%)"),capture));
            eventPanel.Controls.Add(Caption("Çalışma alanındaki üst komşulardan geçen suyun seçtiğiniz payı hücreye eşit yayılır.\nYukarı havzada yeniden sızma ve alan dışından giriş hesaplanmaz. Kalan su geçer."));
            var eventResult=Caption("");eventResult.ForeColor=Teal;eventPanel.Controls.Add(eventResult);
            Action describe=()=>{
                var budget=model.WaterBudget(i,k,full,roof);
                report.Text=string.Format("Sezon bütçesi (mm)   ·   Depo {0:F1}   ·   Başlangıç {1:F1}   ·   Son {2:F1}\nYağış {3:F1}   ·   Net sulama {4:F1}   ·   Akış {5:F1}   ·   Drenaj {6:F1}\nET {7:F1} / {8:F1}   ·   Karşılanan %{9:F1}   ·   Bütçe farkı {10:F3} mm\n",
                    budget.capacity,budget.initial,budget.final,budget.precip,budget.irrigation,budget.runoff,budget.drain,budget.actual,budget.demand,budget.ET*100,budget.Residual)
                    +string.Format("Kök su girişi {0:F1} mm | Aktif gün {1} | GDD {2:F1} | Tamamlanma %{3:F1}\n",budget.rootEntry,budget.seasonDays,budget.gdd,100*budget.completion)
                    +model.Production(i,k,full,measured,roof)+
                    (roof==null?"":"\nSera ET talebi dış PET × Kc × (0,35 + 0,65 × ışık geçirgenliği) ile yaklaşık hesaplanır; havalandırma ve nem çözülmez. Sera referans verimine tekrar ışık çarpanı uygulanmaz.");
                double volume=model.Incoming(i),area=model.HydroArea(i);
                if(!(volume>=0&&area>0)){eventResult.Text="Üst havza değeri eksik.";return;}
                var flux=StormScenario.ForCell(35,model.SoilAt(i,measured).cn,volume,area,(double)capture.Value/100,(double)limit.Value);
                var local=model.WaterBudget(i,k,full,null,(int)day.Value-1,flux.local);
                var upper=model.WaterBudget(i,k,full,null,(int)day.Value-1,flux.local+flux.runon);
                if(!local.eventApplied||!upper.eventApplied){eventResult.Text="Seçilen olay günü termal olgunluk sonrası; sezon su bütçesine eklenmedi.";return;}
                eventResult.Text=string.Format("Üstten gelen  {0:N1} m³   ·   Alıcı alan  {1:N0} m²\nYerelde sızan  {2:F2} mm   ·   Üstten ek sızma  {3:F2} mm\nYüzeyde kalan veya geçen su  {4:N1} m³\n\nOlaydan hemen sonra depodaki kullanılabilir su\nÜstten giriş yokken  {5:F1} mm   ·   Girişle  {6:F1} mm\nKök bölgesindeki hacimsel nem farkı  {7:F4} m³/m³\n\nSezon boyunca değişim (mm)\nET  {8:+0.00;-0.00;0}    Drenaj  {9:+0.00;-0.00;0}    Sulama  {10:+0.00;-0.00;0}\nSezon sonu depolama  {11:+0.00;-0.00;0}",
                    volume,area,flux.local,flux.runon,flux.outflow,local.eventAfter,upper.eventAfter,
                    (upper.eventAfter-local.eventAfter)/(1000*local.eventCapacity/model.waterSettings.awc),upper.actual-local.actual,upper.drain-local.drain,upper.irrigation-local.irrigation,upper.final-local.final);
                double ym=model.Maximum(i,k,measured,null);
                if(local.completion>=1&&upper.completion>=1&&local.ET>=.5&&upper.ET>=.5&&model.Evaluate(i,k,full,measured).score>0){
                    double delta=TerrainModel.Response(upper.ET,c.ky_seasonal)-TerrainModel.Response(local.ET,c.ky_seasonal);
                    eventResult.Text+=string.Format("\nSuya bağlı verim farkı  {0:+0.00;-0.00;0} yüzde puan",delta*100)+
                        (ym>0?string.Format("   ·   {0:+0.0;-0.0;0} kg/da",delta*ym):"");
                }else eventResult.Text+="\nKritik kısıt veya yüksek açık. Verim farkı hesaplanmadı.";
            };
            foreach(var control in new[]{day,limit,capture})control.ValueChanged+=(o,e)=>describe();
            var bottom=Bar();bottom.Dock=DockStyle.Bottom;
            var save=ButtonFor("Ayarları uygula",()=>{
                bool modeChanged=dynamic.Checked!=model.waterSettings.dynamicPhenology;
                if(awc.Value!=model.waterSettings.awc||initial.Value!=model.waterSettings.initial||events.Value!=model.waterSettings.storms||modeChanged)
                    model.waterSettings=new WaterSettings((int)awc.Value,(int)initial.Value,(int)events.Value,dynamic.Checked);
                if(modeChanged){
                    field.Value=(decimal)model.Maximum(i,k,measured,null);
                    if(roof!=null)indoor.Value=(decimal)model.Maximum(i,k,measured,roof);
                    MessageBox.Show(window,"Fenoloji modu değişti. Yeni modun yerel referans verimini ayrı girin ve tekrar uygulayın.");
                }else{
                    model.SetMaximum(i,k,measured,null,(double)field.Value);
                    if(roof!=null)model.SetMaximum(i,k,measured,roof,(double)indoor.Value);
                }
                describe();trials();
            });
            var close=ButtonFor("Kapat",window.Close);window.CancelButton=close;
            bottom.Controls.Add(save);bottom.Controls.Add(close);window.Controls.Add(bottom);
            foreach(var p in new[]{panel,eventPanel})foreach(Label label in p.Controls.OfType<Label>())label.MaximumSize=new Size(650,0);
            describe();trials();window.ShowDialog(this);
            if(ws!=model.waterSettings)RefreshLayer();else Inspect();
        }
    }
}
public struct StormScenario {
    public double local,runon,outflow;
    public static StormScenario ForCell(double rain,double cn,double incomingM3,double area,double capture,double limit){
        if(!(incomingM3>=0&&area>0&&capture>=0&&capture<=1&&limit>=0&&cn>0&&cn<=100&&rain>=0))throw new ArgumentOutOfRangeException();
        double local=Math.Min(limit,rain-TerrainModel.EventRunoff(rain,cn));
        double runon=Math.Min(limit-local,incomingM3*(1000/area)*capture);
        return new StormScenario{local=local,runon=runon,outflow=Math.Max(0,incomingM3+(rain-local-runon)*area/1000)};
    }
}}
