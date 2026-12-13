using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace AgroHarita {
public sealed partial class DesktopWindow {
    readonly Label rankTitle=Caption(""),terrainInfo=Caption("");
    readonly DataGridView pointGrid=ResultGrid("Noktada uygunluğa göre ilk altı ürün");
    readonly DataGridView areaGrid=ResultGrid("Ürünlere göre görünen alan örnekleri");
    readonly FlowLayoutPanel legend=Bar();

    readonly TabControl tabs=new TabControl{Dock=DockStyle.Fill,AccessibleName="Analiz sonuçları",Padding=new Point(12,6)};
    readonly Label context=Caption(""),pointHeadline=Caption(""),pointNote=Caption(""),airDetail=Caption(""),tieInfo=Caption("");
    Button compare,balanceButton,nearField;
    RankedCrop[] currentRanking=new RankedCrop[0];

    Label Heading(string title){
        var h=Caption(title);h.Font=new Font(Font,FontStyle.Bold);h.ForeColor=Teal;return h;
    }
    static DataGridView ResultGrid(string name){
        var grid=new DataGridView{AccessibleName=name,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,
            AllowUserToResizeRows=false,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,
            AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.AllCells,ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.AutoSize,
            SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,
            CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal,GridColor=Color.FromArgb(219,231,225),
            EnableHeadersVisualStyles=false,ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None,StandardTab=true};
        grid.ColumnHeadersDefaultCellStyle.BackColor=Ink;grid.ColumnHeadersDefaultCellStyle.ForeColor=Color.White;
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor=Ink;
        grid.DefaultCellStyle.ForeColor=Ink;grid.DefaultCellStyle.SelectionBackColor=Teal;
        grid.DefaultCellStyle.SelectionForeColor=Color.White;grid.DefaultCellStyle.Padding=new Padding(1,3,1,3);
        grid.AlternatingRowsDefaultCellStyle.BackColor=Pale;
        grid.DefaultCellStyle.WrapMode=DataGridViewTriState.True;grid.DefaultCellStyle.NullValue="—";
        grid.DataBindingComplete+=(o,e)=>grid.ClearSelection();
        grid.VisibleChanged+=(o,e)=>{if(grid.Visible&&!grid.Focused)grid.ClearSelection();};
        return grid;
    }
    static void Column(DataGridView grid,string title,int weight,string format){
        var column=new DataGridViewTextBoxColumn{HeaderText=title,FillWeight=weight,MinimumWidth=34,SortMode=DataGridViewColumnSortMode.NotSortable};
        if(format!=null){column.DefaultCellStyle.Format=format;column.DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleRight;}
        grid.Columns.Add(column);
    }
    FlowLayoutPanel ScrollPage(TabPage parent){
        var side=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,
            AutoScroll=true,Padding=new Padding(7),BackColor=Color.White};
        parent.Controls.Add(side);return side;
    }
    void CreateResultsPanels(Panel body){
        var sidebar=new Panel{Dock=DockStyle.Right,Width=424,BackColor=Pale,Padding=new Padding(5)};
        var mapPanel=new Panel{Dock=DockStyle.Fill};
        body.Controls.Add(mapPanel);body.Controls.Add(sidebar);
        sidebar.Controls.Add(tabs);
        var actions=Bar();actions.Dock=DockStyle.Bottom;actions.BackColor=Pale;
        actions.Controls.AddRange(new Control[]{annualButton,microButton,ButtonFor("Kaynaklar",ShowSources),
            ButtonFor("Veriye erişim",()=>Program.ShowGuide(this))});
        sidebar.Controls.Add(actions);
        var point=new TabPage("Nokta");var area=new TabPage("Alan özeti");var details=new TabPage("Arazi ve iklim");
        tabs.TabPages.AddRange(new[]{point,area,details});
        var side=ScrollPage(point);
        foreach(var label in new[]{context,pointHeadline,info,pointNote,rankTitle,tieInfo,frostInfo,airDetail,terrainInfo,climateInfo}){
            label.MaximumSize=new Size(361,0);label.Margin=new Padding(5,4,4,3);
        }
        context.ForeColor=Color.FromArgb(62,88,90);
        pointHeadline.Font=new Font(Font.FontFamily,12,FontStyle.Bold);pointHeadline.ForeColor=Teal;
        pointNote.ForeColor=Color.FromArgb(127,69,15);
        rankTitle.Font=new Font(Font,FontStyle.Bold);rankTitle.ForeColor=Teal;
        frostInfo.Name="frostInfo";frostInfo.Visible=false;
        frostInfo.Padding=new Padding(6);frostInfo.BackColor=Color.FromArgb(243,235,250);
        compare=ButtonFor("Tüm ürünleri karşılaştır",OpenComparison);compare.ForeColor=Teal;
        balanceButton=ButtonFor("Su, kg/da ve hassas dönemde don",OpenBalance);
        nearField=ButtonFor("Yakındaki tarlayı göster",FindField);
        side.Controls.AddRange(new Control[]{context,frostInfo,pointHeadline,info,pointNote,balanceButton,nearField,rankTitle,pointGrid,tieInfo,compare,ButtonFor("Analiz CSV dışa aktar",ExportEconomicInputs)});
        RankColumns(pointGrid,false);
        pointGrid.Width=368;pointGrid.Visible=false;
        pointGrid.CellDoubleClick+=(o,e)=>ChooseCrop(e.RowIndex);
        pointGrid.KeyDown+=(o,e)=>{if(e.KeyCode==Keys.Enter&&pointGrid.CurrentRow!=null){ChooseCrop(pointGrid.CurrentRow.Index);e.SuppressKeyPress=true;}};
        var detail=ScrollPage(details);
        detail.Controls.AddRange(new Control[]{Heading(TerrainModel.IsDemo?"Aylık iklim  ·  Sentetik örnek":"Aylık iklim  ·  1981–2010"),climateMonth,climateInfo,Heading("Dış ortamda don"),
            airDetail,Heading("Toprak ve su"),terrainInfo,ButtonFor("Bitki parametrelerini düzenle",EditCatalog)});
        var areaPanel=ScrollPage(area);
        summary.MaximumSize=new Size(361,0);areaPanel.Controls.Add(summary);
        Column(areaGrid,"Ürün",105,null);Column(areaGrid,"Pay %",60,"F1");
        Column(areaGrid,"Tek",72,"N0");Column(areaGrid,"Ortak",72,"N0");Column(areaGrid,"ET %",68,"N0");
        areaGrid.Width=368;areaPanel.Controls.Add(areaGrid);
        areaGrid.Columns[1].ToolTipText="Görünen alandaki tüm örnekler üzerinden hesaplanan pay";
        areaPanel.Resize+=(o,e)=>ResizeArea();
        areaPanel.VisibleChanged+=(o,e)=>{if(areaPanel.Visible)ResizeArea();};
        mapPanel.Controls.Add(map);map.Dock=DockStyle.Fill;
        renderStatus.Name="renderStatus";renderStatus.AutoSize=false;renderStatus.Dock=DockStyle.Top;
        renderStatus.BackColor=Pale;renderStatus.ForeColor=Ink;renderStatus.Font=new Font(Font,FontStyle.Bold);
        renderStatus.Padding=new Padding(10,0,6,0);renderStatus.TextAlign=ContentAlignment.MiddleLeft;renderStatus.AutoEllipsis=true;
        mapPanel.Controls.Add(renderStatus);
        legend.Dock=DockStyle.Bottom;legend.Padding=new Padding(3);
        legend.Controls.Add(ButtonFor("Ölçek",ShowScale));
        legend.Controls.Add(ScaleBar());
        AddKey(Color.FromArgb(unchecked((int)0xff000000)|TerrainModel.InactiveColour),"Dönem dışı");
        AddKey(Color.FromArgb(unchecked((int)0xff000000)|TerrainModel.WaterColour),"Kalıcı su");
        AddKey(Color.FromArgb(unchecked((int)0xff000000)|TerrainModel.BuiltColour),"Yapılaşma");
        var sample=Caption(TerrainModel.IsDemo?"Örnek • veri eksik":"Uydu • veri eksik");sample.Padding=new Padding(25,1,0,1);
        var tile=System.IO.Path.Combine(TerrainModel.Data,"uydu","4","1_1.jpg");
        using(var src=Satellite.ReadTile(tile)){
            if(src!=null&&src.Width>=275&&src.Height>=182){
                var thumb=src.Clone(new Rectangle(230,150,45,32),src.PixelFormat);
                sample.Paint+=(o,e)=>e.Graphics.DrawImage(thumb,0,2,21,15);
                sample.Disposed+=(o,e)=>thumb.Dispose();
            }
        }
        var imageFolder=System.IO.Path.Combine(TerrainModel.Data,"uydu");
        if(!System.IO.Directory.Exists(imageFolder)||!System.IO.Directory.EnumerateFiles(imageFolder,"*.jpg",System.IO.SearchOption.AllDirectories).Any()){
            imagery.Enabled=false;imagery.Text="Görüntü paketi yok";
            sample.Text="Altlık yok • veri eksik";
        }
        legend.Controls.Add(sample);mapPanel.Controls.Add(legend);
        frostLegend.Dock=DockStyle.Bottom;frostLegend.Padding=new Padding(8,5,4,5);
        frostLegend.Visible=false;mapPanel.Controls.Add(frostLegend);
        AddColourControls(mapPanel);
        var credit=new Label{Dock=DockStyle.Bottom,AutoSize=false,Font=new Font(Font.FontFamily,8),ForeColor=Ink,BackColor=Pale,
            TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(5,0,0,0),
            Text=TerrainModel.IsDemo?"DEMO  •  Sentetik arazi ve iklim. Tarımsal kararlar için kullanmayın.":
                model.package.open_ankara?"İl sınırı © OpenStreetMap contributors · ODbL 1.0 · openstreetmap.org/copyright   |   Diğer kaynaklar için Veriye erişim":
                !imagery.Enabled?"Copernicus DEM · ISRIC SoilGrids · CHELSA · ERA5-Land · GCN250 · ESA WorldCover 2021  |  Ayrıntılar için Veriye erişim":
                "EOxCloudless © EOX IT Services GmbH · cloudless.eox.at   |   Contains modified Copernicus Sentinel data 2024"};
        mapPanel.Controls.Add(credit);
        mapPanel.Resize+=(o,e)=>{
            int width=Math.Max(100,mapPanel.ClientSize.Width);
            bool compact=width<Font.Height*30;
            for(int n=2;n<legend.Controls.Count;n++)legend.Controls[n].Visible=!compact;
            credit.Height=TextRenderer.MeasureText(credit.Text,credit.Font,new Size(width-15,0),TextFormatFlags.WordBreak).Height+4;
            renderStatus.Height=Font.Height*(width<540?3:2)+6;
            frostLegend.MaximumSize=new Size(width,0);
        };
    }
    Control ScaleBar(){
        var scale=new Panel{Width=190,Height=33,AccessibleName="Uygunluk, düşük 0 ile yüksek 100 arasında"};
        scale.Paint+=(o,e)=>{
            for(int x=0;x<scale.Width;x++)using(var pen=new Pen(TerrainModel.ScaleColour(100*x/(scale.Width-1))))
                e.Graphics.DrawLine(pen,x,1,x,8);
            var rect=new Rectangle(0,9,scale.Width,scale.Height-9);
            TextRenderer.DrawText(e.Graphics,"Düşük  0",Font,rect,Ink,TextFormatFlags.Left);
            TextRenderer.DrawText(e.Graphics,"100  Yüksek",Font,rect,Ink,TextFormatFlags.Right);
        };
        return scale;
    }
    void UpdateMapMode(){
        bool suitable=!imagery.Checked&&!frostMap.Checked;
        relief.Enabled=water.Enabled=suitable&&!cropMap.Checked;
        classLabels.Enabled=suitable;
        colourBar.Visible=cropMap.Checked;
        legend.Visible=suitable&&!cropMap.Checked;frostInfo.Visible=frostLegend.Visible=frostMap.Checked;
        ShowMapContext();
    }
    void ShowMapContext(){
        if(renderRequest!=null||map.layer==null)return;
        string mode=imagery.Checked?(TerrainModel.IsDemo?"Örnek zemin":"Uydu · 2024"):frostMap.Checked?"Dış ortam donu ≤ "+Threshold+" °C":"Uygunluk";
        string detail=(cover==null?"Açık tarla":"Sera")+"   ·   "+(irrigation.Checked?"Tam sulama":"Sulamasız");
        if(cropMap.Checked){
            renderStatus.Text="En uygun ürün   /   "+mapPeriod.Text+(renderStatus.Width<540?"\n":"   /   ")+detail+
                "\nÇizgi · Ortak     Nokta · Hassas";
            return;
        }
        if(!imagery.Checked&&!frostMap.Checked&&map.layer.showUnderlay)detail+="   ·   Altlık = veri eksik";
        if(!imagery.Checked){
            if(SelectedCrop>=0&&MapMonth>=0&&model.GrowingDays(SelectedCrop,MapMonth)==0)
                detail="Ürün takvimi dışında"+(frostMap.Checked?" · Harita altlığı":"");
            else if(frostMap.Checked&&map.layer.frostCells==0)
                detail="Değerlendirilen takvim yok · Harita altlığı";
            else if(frostMap.Checked&&SelectedCrop<0)
                detail="Ortak birincilerde en yüksek don sıklığı";
            else if(!frostMap.Checked&&classLabels.Checked)
                detail="S1 yüksek · S2 orta · S3 düşük · N uygunsuz";
        }
        renderStatus.Text=mode+"   /   "+crop.Text+"   /   "+mapPeriod.Text+"\n"+detail;
    }
    void AddKey(Color colour,string text){
        var key=Caption(text);
        key.Padding=new Padding(16,1,0,1);
        key.Paint+=(sender,args)=>{using(var brush=new SolidBrush(colour))args.Graphics.FillRectangle(brush,0,(key.Height-11)/2,12,11);};
        legend.Controls.Add(key);
    }
    void ShowScale(){
        MessageBox.Show(this,"Uygunluk puanı 0–100 arasında artar. Renk geçişleri: 0 koyu kırmızı, 35 kırmızı, 62 sarı, 82 açık yeşil ve 100 koyu yeşil.\n\nAlan sınıfları: N < 35, S3 35–<55, S2 55–<75, S1 75–100. Harita altlığının göründüğü yerlerde puanlama için veri eksiktir. Eksik girdileri görmek için noktaya tıklayın. Bej dönem dışını, açık mavi kalıcı suyu ve kahverengi yapılaşmış alanı gösterir.\n\nKabartma tonları değiştirir. Islaklık indisi katmanı yüksek ıslaklık indisinde mavi ton ekler.","Harita renkleri ve puanlar");
    }
    void ShowSources(){
        if(TerrainModel.IsDemo){
            MessageBox.Show(this,"Demo alanı, iklim, toprak, don serileri ve yer örtüsü bilgisayarda üretilmiştir. Koordinatlar yalnızca arayüzü denemek içindir. Ankara il geneli için AcikVeri.bat dosyasını açın.","Sentetik veri");
            return;
        }
        string soil=LabPh.HasValue?string.Format("pH için girdiğiniz {0:F1} ölçümü kullanılıyor.",LabPh.Value):"pH için harita tahmini kullanılıyor.";
        MessageBox.Show(this,"Arazi • Copernicus DEM GLO-30, yaklaşık 30 m. Eğim ve bakı yükseklikten türetilir.\n\n"+
            (model.package.LocalD8?"Toprak • ISRIC SoilGrids 2.0, pH, organik karbon, azot ve katyon değişim kapasitesi. 0–30 cm, 250 m. ":
            "Toprak • OpenLandMap pH ve organik karbon, 0–30 cm, 2020–2022, 30 m. Azot ve katyon değişim kapasitesi SoilGrids 2.0, 0–30 cm, 250 m. ")+soil+"\n\n"+
            (model.package.LocalD8?"Su • Copernicus DEM’den yerel D8 akışı, yaklaşık 90 m. Veri alanı dışından gelen su bilinmiyor. Akış düzlük ve çukurlarda durabilir. ":
            "Su • HydroSHEDS akış yönü yaklaşık 90 m. ")+"GCN250 eğri numarası 250 m. Gelen su 35 mm örnek yağış içindir.\n\n"+
            "İklim • CHELSA 1981–2010 aylık normalleri, yaklaşık 1 km. Dış ortam donu ve toprak nemi ERA5-Land 1991–2020, yaklaşık 9 km.\n\n"+
            (imagery.Enabled?"Görüntü • EOX Sentinel-2, 2024, yaklaşık 10 m. ":"Uydu görüntüsü bu pakette bulunmuyor. ")+"Yakınlaştırma iklim ve toprak girdilerinin çözünürlüğünü artırmaz.\n\n"+
            "Arazi örtüsü • ESA WorldCover 2021 v200, 10 m; arazi hücresine baskın sınıf alınır. Tarla hücrelerinde eksik toprak girdileri en çok iki kaynak hücresi uzaktaki tarla değerinden tahmin edilebilir.\n\n"+
            "Ön eleme • Puan, ısı, su, pH ve eğim bileşenlerinin en düşüğüdür. S1–N eşikleri uygulamaya özgüdür. Azot, karbon, CEC ve ıslaklık indisi ayrı göstergelerdir.\n\n"+
            "Su • Aylık iklimden üretilen günlük senaryo, FAO-56 Kc ve kök stresi. kg/da, yerel susuzluk stresi olmayan verim ve Ky gerektirir. Bağımsız parsel doğrulaması yok. Sera ışınımı ayrı gösterilir.","Veri kaynakları ve model sınırları");
    }
    static string LowestComponent(Result r){
        double min=Math.Min(Math.Min(r.thermal,r.water),Math.Min(r.soil,r.topo));
        if(min>=1)return "—";
        var names=new System.Collections.Generic.List<string>();
        if(r.thermal==min)names.Add("Isı");if(r.water==min)names.Add("Su");
        if(r.soil==min)names.Add("pH");if(r.topo==min)names.Add("Eğim");
        return string.Join(" / ",names.ToArray())+" %"+(100*min).ToString("F0");
    }
    static void RankColumns(DataGridView grid,bool detailed){
        Column(grid,"Sıra",40,"0");Column(grid,"Ürün",110,null);
        Column(grid,"Puan",detailed?98:63,detailed?"F3":"F1");
        Column(grid,detailed?"Yerel kg/da":"ET %",72,detailed?"N1":"N0");Column(grid,"Kısıt",86,null);
        if(detailed){Column(grid,"Hasat türü",95,null);Column(grid,"ET %",56,"N0");}
        grid.Columns[2].ToolTipText="Uygunluk puanı (0–100)";
        grid.Columns[4].ToolTipText="Isı, su, pH ve eğim içindeki en düşük uygunluk";
    }
    // Neutral interoperability format: no commercial pricing or report logic in Community.
    void ExportEconomicInputs(){
        int i=map.pinned;
        if(i<0||renderRequest!=null){MessageBox.Show(this,"Önce bir arazi noktası sabitleyin ve hesaplamanın bitmesini bekleyin.");return;}
        double? measured=lab.Checked&&labCell==i?(double?)ph.Value:null;
        var rows=model.RankedAt(i,-1,irrigation.Checked,measured,cover,model.crops.Length,true);
        if(rows.Length==0){MessageBox.Show(this,"Bu noktada sezon sonucu yok.");return;}
        using(var d=new SaveFileDialog{Filter="CSV (*.csv)|*.csv",FileName="agroharita-season.csv"}){
            if(d.ShowDialog(this)!=DialogResult.OK)return;
            try{
                using(var w=new System.IO.StreamWriter(d.FileName,false,new System.Text.UTF8Encoding(true))){
                    w.WriteLine("crop_id,latitude,longitude,scenario,irrigated,score,et_ratio,yield_kg_da,data_kind");
                    var c=System.Globalization.CultureInfo.InvariantCulture;
                    foreach(var row in rows){
                        double y=row.seasonKgDa;
                        if(!System.Text.RegularExpressions.Regex.IsMatch(model.crops[row.crop].id,@"\A[A-Za-z0-9_-]{1,80}\z"))throw new System.IO.InvalidDataException("CSV için ürün kimliği güvenli değil.");
                        w.WriteLine(string.Format(c,"{0},{1:R},{2:R},{3},{4},{5:R},{6:R},{7},{8}",
                            model.crops[row.crop].id,model.Lat(i),model.Lon(i),cover==null?"field":"greenhouse",
                            irrigation.Checked?1:0,row.period.score,row.period.et,
                            double.IsNaN(y)?"":y.ToString("R",c),TerrainModel.IsDemo?"synthetic":"real_geodata"));
                    }
                }
                MessageBox.Show(this,"Sezon verileri kaydedildi. Verim boşsa bağımsız bir varsayım girilmelidir; bu dosya saha doğrulaması değildir.");
            }catch(Exception ex){MessageBox.Show(this,ex.Message,"CSV");}
        }
    }
    void PopulateRanking(DataGridView grid,RankedCrop[] ranked,int size){
        if(grid.RowCount!=size)grid.RowCount=size;
        for(int n=0;n<size;n++){
            var entry=ranked[n];var row=grid.Rows[n];var plant=model.crops[entry.crop];
            string harvest=(plant.yield_product??"").Replace("açık tarla • ","");
            row.SetValues(entry.rank,plant.name_tr,(double)entry.period.score,grid==pointGrid?(object)(100*entry.period.et):double.IsNaN(entry.seasonKgDa)?null:(object)entry.seasonKgDa,LowestComponent(entry.period));
            row.Cells[2].Style.Format=ScoreFormat(ranked,n,grid!=pointGrid);
            row.Cells[2].ToolTipText="Minimum puan "+entry.period.score.ToString("G9")+"; ikincil geometrik puan "+ScientificScenarios.Secondary(entry.period);
            row.Cells[3].ToolTipText=grid==pointGrid?"Sezonda karşılanan su talebi (ETa / ETm)":"Yerel referans ve su açığıyla hesaplanır. "+harvest;
            if(grid.Columns.Count>6)row.Cells[6].Value=entry.period.et*100;
            if(grid.Columns.Count>5)row.Cells[5].Value=harvest.Length==0?"—":harvest;
        }
        if(!grid.Focused)grid.ClearSelection();
    }
    static string ScoreFormat(RankedCrop[] ranked,int n,bool detailed){
        double value=ranked[n].period.score;
        int left=n-1,right=n+1;
        while(left>=0&&ranked[left].period.score==value)left--;
        while(right<ranked.Length&&ranked[right].period.score==value)right++;
        for(int digits=detailed?3:1;digits<=(detailed?8:2);digits++){
            string format="F"+digits,s=value.ToString(format);
            if(left>=0&&((double)ranked[left].period.score).ToString(format)==s)continue;
            if(right<ranked.Length&&((double)ranked[right].period.score).ToString(format)==s)continue;
            return format;
        }
        return detailed?"G9":"F2";
    }
    RankedCrop[] comparison=new RankedCrop[0];
    void ShowRanking(RankedCrop[] ranked,bool available,RankedCrop[] all=null){
        currentRanking=ranked;int shown=Math.Min(6,ranked.Length);
        comparison=all??ranked;
        pointGrid.Visible=shown>0;
        compare.Visible=comparison.Length>0;
        compare.Text="Tüm puanları karşılaştır  ("+comparison.Length+")";
        rankTitle.Visible=shown>0||available&&SelectedCrop>=0;
        rankTitle.Text=shown>0?"İlk "+shown+" aday   /   "+mapPeriod.Text:"Bu dönemde öneri eşiğini geçen ürün yok.";
        tieInfo.Visible=shown>0;
        tieInfo.Text="";
        if(shown==0){pointGrid.Rows.Clear();return;}
        int tied=ranked.Count(r=>r.rank==1);
        int hidden=ranked.Skip(shown).Count(r=>r.rank==ranked[shown-1].rank);
        if(tied>1)tieInfo.Text=tied+" ürün birinciliği paylaşıyor.";
        if(hidden>0)tieInfo.Text+=tied>shown?" "+shown+" ürün gösteriliyor.":" Son sırayla eşit "+hidden+" ürün daha var.";
        if(tieInfo.Text.Length==0)tieInfo.Text="Sıra: minimum puan; eşitlikte geometrik ortalama (1 puan).";
        PopulateRanking(pointGrid,ranked,shown);
        pointGrid.Height=pointGrid.ColumnHeadersHeight+pointGrid.Rows.GetRowsHeight(DataGridViewElementStates.Visible)+3;
    }
    void ChooseCrop(int row){
        if(renderRequest==null&&row>=0&&row<currentRanking.Length)crop.SelectedIndex=currentRanking[row].crop;
    }
    void OpenComparison(){
        var ranked=comparison;if(renderRequest!=null||ranked.Length==0)return;
        using(var window=new Form{Text="Ürün karşılaştırması"+TerrainModel.DemoLabel,Size=new Size(800,620),MinimumSize=new Size(620,420),
            StartPosition=FormStartPosition.CenterParent,Font=Font,BackColor=Color.White,Padding=new Padding(12)}){
            var grid=ResultGrid("Ayrıntılı uygunluk ve sezon verimi");RankColumns(grid,true);
            grid.Dock=DockStyle.Fill;window.Controls.Add(grid);PopulateRanking(grid,ranked,ranked.Length);
            var heading=Heading(context.Text+"   /   "+mapPeriod.Text+(cover==null?"   /   Açık tarla":"   /   Sera")+
                (irrigation.Checked?"   /   Tam sulama":"   /   Sulamasız"));
            heading.MaximumSize=new Size(window.ClientSize.Width-24,0);
            window.Resize+=(o,e)=>heading.MaximumSize=new Size(Math.Max(300,window.ClientSize.Width-24),0);
            heading.Dock=DockStyle.Top;heading.Padding=new Padding(3,5,0,12);window.Controls.Add(heading);
            var bottom=Bar();bottom.Dock=DockStyle.Bottom;
            var apply=ButtonFor("Seçilen ürünü haritada göster",()=>{
                if(grid.SelectedRows.Count==0)return;
                crop.SelectedIndex=ranked[grid.SelectedRows[0].Index].crop;window.Close();
            });
            grid.SelectionChanged+=(o,e)=>apply.Enabled=grid.SelectedRows.Count>0;
            grid.CellDoubleClick+=(o,e)=>{if(e.RowIndex>=0)apply.PerformClick();};
            var close=ButtonFor("Kapat",window.Close);
            bottom.Controls.Add(apply);bottom.Controls.Add(close);window.CancelButton=close;
            window.Controls.Add(bottom);
            var help=Caption("Puanlanan tüm ürünler listelenir. 35 puanın altındakiler öneri eşiğini geçmez.\nET %, karşılanan sezonluk su talebidir. Yerel kg/da yoksa — gösterilir.");
            help.Dock=DockStyle.Bottom;help.Padding=new Padding(4,8,4,3);
            window.Controls.Add(help);window.Shown+=(o,e)=>{grid.ClearSelection();apply.Enabled=false;};
            window.ShowDialog(this);
        }
    }
    void ShowArea(Layer layer){
        int total=Math.Max(1,layer.domain),active=layer.classes.Sum();
        bool automatic=SelectedCrop<0;
        summary.Text=(cover==null?"Açık tarla":"Sera")+"   /   "+crop.Text+"   /   "+mapPeriod.Text+
            string.Format("\nAlan örneği {0:N0}   ·   Puanlanan {1:N0}\nEksik {2:N0}   ·   Dönem dışı {3:N0}",layer.domain,active,layer.missing,layer.inactive);
        summary.Text+=string.Format("\nSu {0:N0}   ·   Yapılaşma {1:N0}\nKomşu tarla tahmini kullanılan {2:N0}",layer.lakes,layer.built,layer.estimated);
        if(LabPh.HasValue)summary.Text+="\nTek hücrede ölçülen pH   "+LabPh.Value.ToString("F1");
        if(active>0)summary.Text+=string.Format("\nOrtalama uygunluk {0:F1}/100\nS1 %{1}   S2 %{2}   S3 %{3}   N %{4}",layer.averageScore,
            Share(100.0*layer.classes[0]/total),Share(100.0*layer.classes[1]/total),Share(100.0*layer.classes[2]/total),Share(100.0*layer.classes[3]/total));
        summary.Text+=automatic?string.Format("\n\nOrtak birincilik olan örnek  {0:N0}\nBirincilik payı alandaki tüm örneklere göredir. Eşit birinciler bir örneği eşit paylaşır. 35 altı pay almaz. ET %, karşılanan sezonluk su talebidir.",layer.tiedCells):
            "\nPay, görünen alandaki örneklerin puanlanan yüzdesidir.";
        areaGrid.Rows.Clear();areaGrid.Columns[3].Visible=automatic;
        areaGrid.Columns[2].HeaderText=automatic?"Tek":"Örnek";
        areaGrid.Columns[1].HeaderText=automatic?"Birinci %":"Pay %";
        foreach(int k in Enumerable.Range(0,layer.byCrop.Length).OrderByDescending(k=>layer.byCrop[k].shareWeight)){
            var a=layer.byCrop[k];if(a.count==0)continue;
            int n=areaGrid.Rows.Add(model.crops[k].name_tr,Share(100.0*a.shareWeight/total),a.count-a.shared,a.shared,a.seasonEtSum/a.count);
            areaGrid.Rows[n].Cells[4].ToolTipText="Sezonluk ETa / ETm ortalaması";
        }
        areaGrid.Visible=areaGrid.Rows.Count>0;areaGrid.ClearSelection();
        ResizeArea();
    }
    static string Share(double percent){
        return percent>0&&percent<0.1?"<"+0.1.ToString("F1"):percent.ToString("F1");
    }
    void ResizeArea(){
        areaGrid.Height=Math.Max(140,areaGrid.Parent.ClientSize.Height-summary.Height-40);
    }
}}
