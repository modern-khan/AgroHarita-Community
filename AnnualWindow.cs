using System;
using System.Drawing;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace AgroHarita {
public sealed class AnnualWindow : Form {
    static readonly string[] Months={"Oca","Şub","Mar","Nis","May","Haz","Tem","Ağu","Eyl","Eki","Kas","Ara"};
    static readonly string[] WeatherNames={"Sıcaklık (°C)","Yağış (mm/ay)","Potansiyel ET (mm/ay)","Güneş ışınımı (W/m²)","Rüzgâr (m/s)","Bağıl nem (%)"};
    readonly TerrainModel model;
    readonly int cell;
    readonly bool irrigated;
    readonly GreenhouseScenario cover;
    readonly double? ph;
    readonly int frostThreshold;
    readonly ComboBox crops=Selector(),weather=Selector();
    readonly Label score=new Label{AutoSize=true,Margin=new Padding(12,7,0,0)};
    readonly Chart suitability=Plot("Aylık yetişme uygunluğu (0–100)",Color.SeaGreen);
    readonly Chart climate=Plot("Aylık iklim",Color.SteelBlue);

    static ComboBox Selector(){return new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=190};}
    static Chart Plot(string title,Color color){
        var chart=new Chart{Dock=DockStyle.Fill,AccessibleName=title};
        var area=new ChartArea();
        area.AxisX.Minimum=.5;area.AxisX.Maximum=12.5;area.AxisX.Interval=1;
        area.AxisX.MajorGrid.Enabled=false;area.AxisX.MajorTickMark.Enabled=false;
        for(int m=0;m<12;m++)area.AxisX.CustomLabels.Add(m+.5,m+1.5,Months[m]);
        area.AxisY.MajorGrid.LineColor=Color.Gainsboro;
        area.AxisY.LabelStyle.Format="0.##";
        chart.ChartAreas.Add(area);
        chart.Series.Add(new Series{ChartType=SeriesChartType.Column,Color=color,IsVisibleInLegend=false});
        chart.Titles.Add(title);chart.Titles[0].Alignment=ContentAlignment.MiddleLeft;
        return chart;
    }

    public AnnualWindow(TerrainModel model,int cell,int crop,bool irrigated,double? ph,int frostThreshold=0,bool showFrost=false,GreenhouseScenario cover=null){
        this.model=model;this.cell=cell;this.irrigated=irrigated;this.ph=ph;
        this.cover=cover;
        this.frostThreshold=frostThreshold;
        Text="Seçili noktanın yıllık grafikleri"+TerrainModel.DemoLabel;Size=new Size(870,740);MinimumSize=new Size(710,565);
        AutoScaleMode=AutoScaleMode.Dpi;StartPosition=FormStartPosition.CenterParent;Font=new Font("Segoe UI",10);
        var grid=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=6,ColumnCount=1,Padding=new Padding(10),BackColor=Color.White};
        foreach(var style in new[]{new RowStyle(SizeType.AutoSize),new RowStyle(SizeType.AutoSize),new RowStyle(SizeType.Percent,50),
            new RowStyle(SizeType.AutoSize),new RowStyle(SizeType.Percent,50),new RowStyle(SizeType.AutoSize)})grid.RowStyles.Add(style);
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));Controls.Add(grid);
        var r=model.region;
        string heading=string.Format("{0:F5}° K   {1:F5}° D   •   {2}   •   {3}",
            r.bbox.north-cell/r.width/3600.0,r.bbox.west+cell%r.width/3600.0,
            irrigated?"Sulu tarım":"Kuru tarım",ph.HasValue?"Ölçülen pH "+ph.Value.ToString("F1"):"Harita pH değeri");
        if(cover!=null)heading+=string.Format("\nSera varsayımı • ortalama sıcaklık farkı {0:+0.#;-0.#;0} °C • geçen ışık %{1:0} • örtü altında doğrudan yağış yok",cover.meanTemperatureOffset,cover.lightFraction*100);
        var soil=model.SoilAt(cell,ph);
        if(soil.estimated!=SoilEstimate.None)heading+="\nKomşu tarla tahmini • "+SoilValues.Fields(soil.estimated);
        if(model.LandAt(cell)==LandType.Built)heading+="\nArazi örtüsü • yapılaşmış alan. Ürün puanlanmaz.";
        if(model.LandAt(cell)==LandType.Water)heading+="\nArazi örtüsü • kalıcı su yüzeyi. Ürün puanlanmaz.";
        grid.Controls.Add(new Label{Text=heading,AutoSize=true,Margin=new Padding(4,4,4,8)},0,0);
        var plantBar=new FlowLayoutPanel{AutoSize=true,Dock=DockStyle.Fill};
        crops.AccessibleName="Grafik ürünü";crops.Items.AddRange(model.crops);
        plantBar.Controls.Add(crops);plantBar.Controls.Add(score);grid.Controls.Add(plantBar,0,1);
        grid.Controls.Add(suitability,0,2);
        if(cover!=null){
            suitability.Legends.Add(new Legend{Docking=Docking.Top,Alignment=StringAlignment.Far});
            var field=suitability.Series[0];field.LegendText="Açık tarla";field.IsVisibleInLegend=true;
            suitability.Series.Add(new Series("Sera"){ChartType=SeriesChartType.Column,Color=Color.SteelBlue});
        }
        suitability.ChartAreas[0].AxisY.Minimum=0;suitability.ChartAreas[0].AxisY.Maximum=100;
        var weatherBar=new FlowLayoutPanel{AutoSize=true,Dock=DockStyle.Fill};
        weather.AccessibleName="İklim değişkeni";weather.Items.AddRange(WeatherNames);weather.Items.Add("Ürün döneminde don (%)");weatherBar.Controls.Add(weather);
        weather.Items.AddRange(new[]{"Toprak nemi 0–7 cm","Toprak nemi 7–28 cm","Toprak nemi 28–100 cm"});
        if(model.Available(cell,ph))weather.Items.AddRange(new[]{"Kök suyu (mm)","Net sulama (mm)","Gerçekleşen ET (mm)"});
        grid.Controls.Add(weatherBar,0,3);grid.Controls.Add(climate,0,4);
        grid.Controls.Add(new Label{AutoSize=true,Dock=DockStyle.Fill,Text=TerrainModel.IsDemo?"Sentetik örnek. İklim ve don grafikleri gözlem verisi içermez.":"İklim ortalamaları CHELSA 1981–2010, don sıklığı ERA5-Land 1991–2020. “—” puanlanmayan ayları gösterir.\nDon yüzdesi, ürün takviminde sıcaklık eşiğine en az bir kez ulaşılan yılların oranıdır."},0,5);
        crops.SelectedIndexChanged+=(o,e)=>ShowCrop();weather.SelectedIndexChanged+=(o,e)=>ShowWeather();
        if(crop>=0)crops.SelectedIndex=crop;
        else score.Text="Otomatik aday yok. Grafiği görmek için ürün seçin.";
        weather.SelectedIndex=showFrost?WeatherNames.Length:0;
    }
    void ShowCrop(){
        int k=crops.SelectedIndex;var plant=model.crops[k];var result=model.Evaluate(cell,k,irrigated,ph);
        score.Text=(cover!=null||float.IsNaN(result.score)?"":string.Format("Sezon puanı {0:F1}/100   ·   ",result.score))+model.Production(cell,k,irrigated,ph,cover);
        if(cover!=null){
            suitability.Series[1].Points.Clear();
        }
        var series=suitability.Series[0];series.Points.Clear();
        for(int m=0;m<12;m++){
            double? value=model.MonthScore(cell,k,m,irrigated,ph);
            var point=new DataPoint(m+1,value.GetValueOrDefault());
            point.Label=value.HasValue?value.Value.ToString("0"):"—";
            point.ToolTip=Months[m]+" • "+(value.HasValue?value.Value.ToString("F1")+"/100":float.IsNaN(result.score)?"Veri eksik":"Gelişim dönemi dışında / dinlenme");
            series.Points.Add(point);
            if(cover!=null){
                var protectedScore=model.MonthScore(cell,k,m,irrigated,ph,cover);
                var coveredPoint=new DataPoint(m+1,protectedScore.GetValueOrDefault());
                coveredPoint.IsEmpty=!protectedScore.HasValue;
                coveredPoint.ToolTip=protectedScore.HasValue?Months[m]+" • Sera "+protectedScore.Value.ToString("F1")+"/100":"Puan yok";
                suitability.Series[1].Points.Add(coveredPoint);
                if(value.HasValue)point.Label="";
            }
        }
        if(weather.SelectedIndex>=WeatherNames.Length)ShowWeather();
    }
    void ShowWeather(){
        int v=weather.SelectedIndex;var series=climate.Series[0];series.Points.Clear();
        bool frost=v==WeatherNames.Length;
        if(crops.SelectedIndex<0&&(frost||v>=10)){
            climate.Titles[0].Text="Bu grafik için üstteki listeden bir ürün seçin.";
            return;
        }
        var axis=climate.ChartAreas[0].AxisY;
        axis.Minimum=frost?0:double.NaN;axis.Maximum=frost?100:double.NaN;
        if(v>=10){
            var log=model.WaterBudget(cell,crops.SelectedIndex,irrigated,cover);
            series.ChartType=SeriesChartType.Column;series.Color=Color.Teal;series.MarkerStyle=MarkerStyle.None;
            climate.Titles[0].Text=weather.Text+" · "+(cover==null?"Tarla":"Sera")+" · Senaryo"+(v==10?" · Ayın son aktif günü":"");
            for(int m=0;m<12;m++){
                double val=v==10?log.store[m]:v==11?log.supply[m]:log.use[m];
                series.Points.Add(new DataPoint(m+1,val){Label=log.active[m]?val.ToString("F0"):"—"});
            }
            climate.ChartAreas[0].RecalculateAxesScale();return;
        }
        if(frost){
            climate.Titles[0].Text=string.Format(TerrainModel.IsDemo?"Sentetik don serisi • ≤ {0} °C olan yıllar (%)":"Dış ortamda don • 2 m sıcaklığı ≤ {0} °C olan yıllar (%) • ERA5-Land 1991–2020",frostThreshold);
            series.ChartType=SeriesChartType.Column;series.Color=Color.DarkMagenta;series.MarkerStyle=MarkerStyle.None;
            for(int m=0;m<12;m++){
                byte hits=model.FrostHits(cell,model.crops[crops.SelectedIndex],m,frostThreshold);
                bool outside=hits==FrostProfile.Outside;
                double percent=outside?0:100.0*hits/FrostHistory.Years;
                bool missing=outside&&model.GrowingDays(crops.SelectedIndex,m)>0;
                series.Points.Add(new DataPoint(m+1,percent){Label=outside?"—":percent.ToString("F0"),
                    ToolTip=Months[m]+" • "+(missing?"Don verisi eksik":outside?"Üretim takvimi dışında":hits+"/"+FrostHistory.Years+" yıl")});
            }
            return;
        }
        series.Color=Color.SteelBlue;
        bool moisture=v>WeatherNames.Length;
        climate.Titles[0].Text=moisture?weather.Text+(TerrainModel.IsDemo?" • m³/m³ • demo":" • m³/m³ • 1991–2020"):WeatherNames[v]+" • Aylık iklim normali";
        if(cover!=null)climate.Titles[0].Text="Dış ortam • "+climate.Titles[0].Text;
        series.ChartType=(v==1||v==2)?SeriesChartType.Column:SeriesChartType.Line;
        series.BorderWidth=2;series.MarkerStyle=series.ChartType==SeriesChartType.Line?MarkerStyle.Circle:MarkerStyle.None;
        for(int m=0;m<12;m++){
            double value=moisture?model.Moisture(cell,v-WeatherNames.Length-1,m):model.WeatherAt(v,m,cell);
            series.Points.Add(new DataPoint(m+1,double.IsNaN(value)?0:value){IsEmpty=double.IsNaN(value),ToolTip=Months[m]+" • "+(double.IsNaN(value)?"Veri eksik":value.ToString("0.###")+"   "+weather.Text)});
        }
        climate.ChartAreas[0].RecalculateAxesScale();
    }
}}
