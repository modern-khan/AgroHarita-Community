using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AgroHarita {
public sealed class Map : Control {
    public Layer layer;
    public Satellite satellite;
    public TerrainModel model;
    public event Action ViewChanged;
    public bool showSatellite,showClasses;

    public bool showFlow=true;
    int lastTrace=-1;
    PointF[] trace;
    PointF pinPosition;
    public PointF PinPosition{get{return pinPosition;}}
    public double Zoom {get;private set;}
    public PointF centreMarker;
    public bool showCentre=true;
    public int pinned=-1,hover=-1;
    public event Action PositionChanged;
    public event Action PinChosen;
    public event Action HoverChanged;
    double left,top;
    Point down; double initialLeft,initialTop; bool pressed,moved;
    public Map(){DoubleBuffered=true;ResizeRedraw=true;BackColor=Color.FromArgb(TerrainModel.ExteriorColour|unchecked((int)0xff000000));Zoom=1;Cursor=Cursors.Cross;TabStop=true;}
    RectangleF Frame{
        get{if(model==null)return RectangleF.Empty;
            double ratio=(double)model.region.width/model.region.height*Math.Cos(40.2*Math.PI/180);
            float w=(float)Math.Min(ClientSize.Width,ClientSize.Height*ratio),h=(float)(w/ratio);
            return new RectangleF((Width-w)/2,(Height-h)/2,w,h);}
    }
    public Viewport CurrentView(){
        var f=Frame;
        return new Viewport{x=left,y=top,width=1/Zoom,height=1/Zoom,screenWidth=(int)f.Width,screenHeight=(int)f.Height,
            cols=(int)Math.Max(1,Math.Min(f.Width,model.region.width/Zoom)),rows=(int)Math.Max(1,Math.Min(f.Height,model.region.height/Zoom))};
    }
    void NewView(){if(ViewChanged!=null)ViewChanged();Notify();}
    protected override void OnResize(EventArgs e){base.OnResize(e);if(IsHandleCreated&&Visible&&model!=null)NewView();}
    void Notify(){Invalidate();if(PositionChanged!=null)PositionChanged();}
    void SetOrigin(double x,double y){left=TerrainModel.Clamp(x,0,1-1/Zoom);top=TerrainModel.Clamp(y,0,1-1/Zoom);}
    void SetScale(double value,double x,double y){
        double prev=Zoom;Zoom=TerrainModel.Clamp(value,1,128);SetOrigin(left+x*(1/prev-1/Zoom),top+y*(1/prev-1/Zoom));
    }
    public void ScaleAt(double value,double x=.5,double y=.5){SetScale(value,x,y);NewView();}
    public void FocusLocation(double x,double y,int cell){
        pinned=hover=cell;pinPosition=new PointF((float)x,(float)y);
        Zoom=Math.Max(12,Zoom);SetOrigin(x-.5/Zoom,y-.5/Zoom);NewView();
    }
    protected override bool IsInputKey(Keys key){
        if(key==Keys.Left||key==Keys.Right||key==Keys.Up||key==Keys.Down)return true;
        return base.IsInputKey(key);
    }
    protected override void OnKeyDown(KeyEventArgs e){
        base.OnKeyDown(e);
        if(e.KeyCode==Keys.Escape){pinned=-1;Notify();return;}
        if(e.KeyCode==Keys.Add||e.KeyCode==Keys.Oemplus){ScaleAt(Zoom*1.5);return;}
        if(e.KeyCode==Keys.Subtract||e.KeyCode==Keys.OemMinus){ScaleAt(Zoom/1.5);return;}
        int dx=e.KeyCode==Keys.Left?-1:e.KeyCode==Keys.Right?1:0;
        int dy=e.KeyCode==Keys.Up?-1:e.KeyCode==Keys.Down?1:0;
        if(dx==0&&dy==0)return;
        int w=model.region.width,h=model.region.height;
        int cell=pinned>=0?pinned:hover>=0?hover:model.grids["terrain"].Cell(model.region.center.lat,model.region.center.lon);
        int x=(int)TerrainModel.Clamp(cell%w+dx,0,w-1),y=(int)TerrainModel.Clamp(cell/w+dy,0,h-1);
        double nx=(x+.5)/w,ny=(y+.5)/h;
        if(Zoom<12||nx<left||nx>left+1/Zoom||ny<top||ny>top+1/Zoom)FocusLocation(nx,ny,y*w+x);
        else{pinned=hover=y*w+x;pinPosition=new PointF((float)nx,(float)ny);Notify();}
        if(PinChosen!=null)PinChosen();
        e.Handled=true;
    }
    public void ShowCentre(){
        double x=centreMarker.X,y=centreMarker.Y;
        Zoom=12;SetOrigin(x-.5/Zoom,y-.5/Zoom);
        pinned=hover=(int)(y*model.region.height)*model.region.width+(int)(x*model.region.width);
        pinPosition=centreMarker;NewView();
    }
    int Cell(Point p){
        var f=Frame;if(!f.Contains(p)||layer==null)return -1;
        int w=model.region.width,h=model.region.height;int x=(int)((left+(p.X-f.Left)/f.Width/Zoom)*w);
        int y=(int)((top+(p.Y-f.Top)/f.Height/Zoom)*h);
        return Math.Min(h-1,y)*w+Math.Min(w-1,x);
    }
    // Use the displayed sample for the colour readout. Point details still use the exact cell.
    public int SampleAt(Point p){
        var f=Frame;if(layer==null||!f.Contains(p))return -1;
        var v=layer.view;
        double x=(left+(p.X+.5-f.X)/(Zoom*f.Width)-v.x)/v.width;
        double y=(top+(p.Y+.5-f.Y)/(Zoom*f.Height)-v.y)/v.height;
        if(x<0||y<0||x>=1||y>=1)return -1;
        return (int)(y*v.rows)*v.cols+(int)(x*v.cols);
    }
    protected override void OnMouseWheel(MouseEventArgs e){
        var f=Frame;if(!f.Contains(e.Location))return;
        SetScale(Zoom*Math.Pow(1.3,e.Delta/120.0),(e.X-f.X)/f.Width,(e.Y-f.Y)/f.Height);
        hover=Cell(e.Location);NewView();
    }
    protected override void OnMouseDown(MouseEventArgs e){
        if(e.Button!=MouseButtons.Left||Cell(e.Location)<0)return;
        Focus();down=e.Location;initialLeft=left;initialTop=top;pressed=true;moved=false;Capture=true;
    }
    protected override void OnMouseMove(MouseEventArgs e){
        if(pressed){int dx=e.X-down.X,dy=e.Y-down.Y;if(Math.Abs(dx)+Math.Abs(dy)>4)moved=true;
            if(moved){var f=Frame;SetOrigin(initialLeft-dx/f.Width/Zoom,initialTop-dy/f.Height/Zoom);Cursor=Cursors.SizeAll;Invalidate();}}
        base.OnMouseMove(e);
        int next=Cell(e.Location);
        if(hover==next)return;
        hover=next;
        if(!pressed&&pinned<0&&HoverChanged!=null)HoverChanged();
    }
    protected override void OnMouseUp(MouseEventArgs e){
        if(!pressed||e.Button!=MouseButtons.Left)return;
        if(!moved){pinned=Cell(e.Location);var f=Frame;
            pinPosition=new PointF((float)(left+(e.X-f.X)/f.Width/Zoom),(float)(top+(e.Y-f.Y)/f.Height/Zoom));}
        pressed=false;Capture=false;Cursor=Cursors.Cross;
        if(moved)NewView();
        else{if(pinned>=0&&PinChosen!=null)PinChosen();Notify();}
    }
    protected override void OnMouseCaptureChanged(EventArgs e){if(!Capture){pressed=false;Cursor=Cursors.Cross;}base.OnMouseCaptureChanged(e);}
    protected override void OnPaint(PaintEventArgs e){
        if(layer==null)return;
        var g=e.Graphics;var f=Frame;if(f.Width<1||f.Height<1)return;
        g.SetClip(f);g.PixelOffsetMode=PixelOffsetMode.Half;
        g.InterpolationMode=InterpolationMode.NearestNeighbor;
        bool hasImagery=showSatellite||layer.showUnderlay;
        if(hasImagery)satellite.Draw(g,f,CurrentView());
        if(!showSatellite){
            var v=layer.view;
            var bounds=new RectangleF(f.Left+(float)((v.x-left)*Zoom*f.Width),f.Top+(float)((v.y-top)*Zoom*f.Height),
                (float)(v.width*Zoom*f.Width),(float)(v.height*Zoom*f.Height));
            g.DrawImage(layer.image,bounds,new RectangleF(0,0,layer.image.Width,layer.image.Height),GraphicsUnit.Pixel);
            if(showClasses&&layer.scoreClasses!=null)DrawClasses(g,f,bounds);
        }
        if(showFlow&&pinned>=0)DrawFlow(g,f);
        if(showCentre)Marker(g,f,centreMarker.X,centreMarker.Y,model.package.IsAnkara?"Dağyaka":"Paket merkezi");
        if(pinned>=0)Marker(g,f,pinPosition.X,pinPosition.Y,null);
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,Rectangle.Round(f));
    }
    void DrawClasses(Graphics g,RectangleF frame,RectangleF bounds){
        int spacing=4*Font.Height;
        for(float y=frame.Top+spacing/2;y<frame.Bottom-Font.Height;y+=spacing)
        for(float x=frame.Left+spacing/2;x<frame.Right-Font.Height;x+=spacing){
            if(!bounds.Contains(x,y))continue;
            int col=(int)((x-bounds.X)/bounds.Width*layer.view.cols);
            int row=(int)((y-bounds.Y)/bounds.Height*layer.view.rows);
            int grade=layer.scoreClasses[row*layer.view.cols+col];
            if(grade==0)continue;
            g.FillRectangle(Brushes.White,x,y,Font.Height*1.5f,Font.Height+2);
            g.DrawString(TerrainModel.ClassName(grade),Font,Brushes.Black,x,y);
        }
    }
    void DrawFlow(Graphics g,RectangleF f){
        if(lastTrace!=pinned){trace=model.Inside(pinned)?model.Trace(pinned):new PointF[0];lastTrace=pinned;}
        if(trace.Length<2)return;
        var screen=new PointF[trace.Length];
        for(int j=0;j<trace.Length;j++)screen[j]=new PointF(f.Left+(float)((trace[j].X-left)*Zoom*f.Width),f.Top+(float)((trace[j].Y-top)*Zoom*f.Height));
        using(var outline=new Pen(Color.DarkSlateGray,4))
        using(var line=new Pen(Color.Aqua,2)){g.DrawLines(outline,screen);g.DrawLines(line,screen);}
    }
    void Marker(Graphics g,RectangleF f,double nx,double ny,string label){
        float x=f.Left+(float)((nx-left)*Zoom*f.Width),y=f.Top+(float)((ny-top)*Zoom*f.Height);
        g.SmoothingMode=SmoothingMode.AntiAlias;g.DrawEllipse(Pens.Black,x-7,y-7,14,14);g.DrawEllipse(Pens.White,x-6,y-6,12,12);
        if(label!=null){var pos=new PointF(x+10,y-9);g.FillRectangle(Brushes.DarkSlateGray,pos.X,pos.Y,g.MeasureString(label,Font).Width,Font.Height+2);g.DrawString(label,Font,Brushes.White,pos);}
    }
}
public sealed partial class DesktopWindow : Form {
    readonly TerrainModel model;
    readonly Map map=new Map();
    readonly Timer hoverTimer=new Timer{Interval=40};
    readonly Label renderStatus=Caption("Harita hesaplanıyor…");
    readonly Button annualButton,microButton;
    BuildingSet localBuildings;
    System.Threading.CancellationTokenSource renderRequest;
    int inspectedCell=-1;
    readonly ComboBox crop=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=150};
    readonly CheckBox imagery=Check(TerrainModel.IsDemo?"Örnek zemin":"Tam uydu görünümü",false);
    readonly CheckBox frostMap=Check("Don haritası",false);
    readonly ComboBox frostLimit=new ComboBox{Name="frostLimit",AccessibleName="Don eşiği",DropDownStyle=ComboBoxStyle.DropDownList,Width=74};
    readonly Label frostInfo=Caption("");
    readonly Label frostLegend=Caption("Krem %0   •   Mor %100   •   Altlık: dönem dışı veya veri eksik");
    readonly CheckBox flowPath=Check("Seçili noktadan akış yolu",true);
    readonly ComboBox climateMonth=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=130};
    readonly ComboBox mapPeriod=new ComboBox{Name="mapPeriod",AccessibleName="Harita dönemi",DropDownStyle=ComboBoxStyle.DropDownList,Width=120};
    readonly Label climateInfo=Caption("");
    readonly TextBox latitude=new TextBox{Name="latitude",AccessibleName="Enlem",Width=95};
    readonly TextBox longitude=new TextBox{Name="longitude",AccessibleName="Boylam",Width=95};
    readonly Label coordinateMessage=Caption("");
    readonly CheckBox irrigation=Check("Sulu tarım",false),relief=Check("Kabartma",true),water=Check("Islaklık indisi",true),centre=Check("Merkez",true),lab=Check("pH ölçümü",false);
    readonly CheckBox greenhouse=Check("Sera senaryosu",false);
    readonly NumericUpDown heat=new NumericUpDown{AccessibleName="Sera içi ortalama sıcaklık farkı",DecimalPlaces=1,Minimum=-5,Maximum=15,Value=2,Increment=.5M,Width=58};
    readonly NumericUpDown transmission=new NumericUpDown{AccessibleName="Seraya geçen ışık yüzdesi",Minimum=10,Maximum=100,Value=80,Width=55};
    GreenhouseScenario cover;
    readonly NumericUpDown ph=new NumericUpDown{Minimum=4,Maximum=10,Value=7.2M,DecimalPlaces=1,Increment=.1M,Width=54,Enabled=false};
    readonly Label zoom=Caption("1×"),summary=Caption(""),info=Caption("");
    static CheckBox Check(string s,bool v){return new CheckBox{Text=s,Checked=v,AutoSize=true,Margin=new Padding(6,8,4,3)};}
    static Label Caption(string s){return new Label{Text=s,AutoSize=true,Margin=new Padding(6,6,6,6)};}
    static readonly Color Ink=Color.FromArgb(23,53,54),Teal=Color.FromArgb(9,102,89),Pale=Color.FromArgb(235,244,240);
    readonly CheckBox classLabels=Check("Sınıf kodları",false);
    readonly ToolTip hints=new ToolTip();
    readonly Button clearPin;
    static Button ButtonFor(string s,Action act){
        var b=new Button{Text=s,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Padding=new Padding(6,2,6,2),
            FlatStyle=FlatStyle.Flat,BackColor=Color.White,ForeColor=Ink,Cursor=Cursors.Hand};
        b.FlatAppearance.BorderColor=Color.FromArgb(169,193,187);
        b.Click+=(o,e)=>act();return b;
    }
    static FlowLayoutPanel Bar(){return new FlowLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Dock=DockStyle.Top,Padding=new Padding(8,3,8,3),WrapContents=true,BackColor=Color.White};}
    static FlowLayoutPanel Group(params Control[] items){
        var group=new FlowLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,WrapContents=false,Margin=new Padding(0,1,5,1)};
        group.Controls.AddRange(items);return group;
    }
    void ConfigureCompactBars(Control brand,params Control[] groups){
        var compact=Bar();compact.BackColor=Ink;compact.ForeColor=Color.White;
        compact.Controls.Add(Caption("AgroHarita   /   "+model.package.name));compact.Visible=false;Controls.Add(compact);
        var names=new[]{"Konum","Yetiştirme","Katmanlar"};
        var buttons=new Button[groups.Length];int active=1;
        Action update=()=>{
            bool narrow=ClientSize.Width<Font.Height*60;
            SuspendLayout();
            compact.Visible=narrow;brand.Visible=!narrow;
            for(int n=0;n<groups.Length;n++){
                groups[n].Visible=!narrow||active==n;
                buttons[n].Text=(active==n?"−  ":"+  ")+names[n];
                buttons[n].BackColor=active==n?Teal:Color.White;
                buttons[n].ForeColor=active==n?Color.White:Ink;
            }
            ResumeLayout(true);
        };
        for(int n=0;n<groups.Length;n++){
            int group=n;
            buttons[n]=ButtonFor(names[n],()=>{active=active==group?-1:group;update();});
            compact.Controls.Add(buttons[n]);
        }
        Resize+=(o,e)=>update();
        update();
    }
    public DesktopWindow(TerrainModel m){
        model=m;map.model=m;Text="AgroHarita "+model.package.name+" • "+ReleaseInfo.Version+(TerrainModel.IsDemo?TerrainModel.DemoLabel:model.package.open_ankara?" • İl geneli • Açık veri":model.package.study_area?" • Açık veri kesiti":" • İl geneli");Font=new Font("Segoe UI",10);BackColor=Color.White;ForeColor=Ink;
        var icon=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets","agroharita.ico");if(File.Exists(icon))Icon=new Icon(icon);
        Size=new Size(1300,840);MinimumSize=new Size(790,570);StartPosition=FormStartPosition.CenterScreen;AutoScaleMode=AutoScaleMode.Dpi;
        var body=new Panel{Dock=DockStyle.Fill};Controls.Add(body);
        annualButton=ButtonFor("Yıllık grafikler",OpenAnnual);
        microButton=ButtonFor("3B parsel",OpenMicro);
        CreateResultsPanels(body);
        climateMonth.Items.AddRange(new object[]{"Ocak","Şubat","Mart","Nisan","Mayıs","Haziran","Temmuz","Ağustos","Eylül","Ekim","Kasım","Aralık"});
        climateMonth.SelectedIndex=6;climateMonth.AccessibleName="Arazi ve iklim ayı";
        climateMonth.SelectedIndexChanged+=(o,e)=>{if(MapMonth<0)Inspect();};

        var layers=Bar();Controls.Add(layers);
        layers.Controls.Add(Heading("Harita"));layers.Controls.Add(cropMap);
        frostLimit.Items.AddRange(new object[]{"0 °C","−2 °C","−4 °C"});frostLimit.SelectedIndex=0;
        layers.Controls.Add(Group(frostMap,frostLimit));
        layers.Controls.AddRange(new Control[]{imagery,relief,water,flowPath,centre,classLabels});
        flowPath.Text="Akış yolu";centre.Text=model.package.IsAnkara?"Dağyaka işareti":"Paket merkezi işareti";
        hints.SetToolTip(flowPath,"Bir noktayı sabitleyerek suyun izlediği yolu görün.");
        hints.SetToolTip(frostLimit,"Dış ortam donu için sıcaklık eşiği");
        hints.SetToolTip(classLabels,"Haritada örneklenen noktalara S1, S2, S3 ve N kodlarını ekler.");
        hints.SetToolTip(renderStatus,"Noktayı tıklayıp sabitleyin. Tekerlekle yakınlaştırın, sürükleyerek gezinin. Ok tuşlarıyla hücre değiştirin.");
        map.AccessibleName=model.package.name+" haritası";
        map.AccessibleDescription="Ok tuşlarıyla hücre seçin. Artı ve eksiyle yakınlaşın veya uzaklaşın. Esc seçimi kaldırır.";
        flowPath.CheckedChanged+=(o,e)=>{map.showFlow=flowPath.Checked;map.Invalidate();};
        classLabels.CheckedChanged+=(o,e)=>{map.showClasses=classLabels.Checked;ShowMapContext();map.Invalidate();};
        var settings=Bar();settings.BackColor=Pale;Controls.Add(settings);
        foreach(var c in model.crops)crop.Items.Add(c.name_tr);crop.Items.Add("En uygun ürün");crop.SelectedIndex=0;
        crop.Width=196;crop.DropDownWidth=250;crop.AccessibleName="Haritada incelenen ürün";
        crop.AutoCompleteSource=AutoCompleteSource.ListItems;crop.AutoCompleteMode=AutoCompleteMode.SuggestAppend;
        mapPeriod.Items.Add("Tüm sezon");foreach(var mth in climateMonth.Items)mapPeriod.Items.Add(mth);mapPeriod.SelectedIndex=0;
        settings.Controls.Add(Group(Heading("Ürün"),crop,ButtonFor("En uygun",()=>crop.SelectedIndex=model.crops.Length)));
        settings.Controls.Add(Group(Caption("Dönem"),mapPeriod));
        settings.Controls.AddRange(new Control[]{irrigation,greenhouse,Group(lab,ph)});
        ph.AccessibleName="Ölçülen toprak pH değeri";
        hints.SetToolTip(lab,"Bir nokta sabitleyin. Değer yalnızca o arazi hücresinde kullanılır.");
        hints.SetToolTip(ph,"Konum değişirse ölçüm devreden çıkar.");
        var greenhouseBar=Group(Caption("İç − dış (°C)"),heat,Caption("Geçen ışık (%)"),transmission);
        settings.Controls.Add(greenhouseBar);greenhouseBar.Visible=false;
        hints.SetToolTip(heat,"Yetiştirme döneminde sera içi ve dışı ortalama sıcaklık farkı.");
        var location=Bar();location.BackColor=Ink;location.ForeColor=Color.White;Controls.Add(location);
        var brand=Caption("AgroHarita   /   "+model.package.name);brand.Font=new Font(Font.FontFamily,12,FontStyle.Bold);
        brand.Margin=new Padding(6,6,20,4);location.Controls.Add(brand);
        ResetCoordinates();
        var go=ButtonFor("Konuma git",GoToCoordinate);go.BackColor=Teal;go.ForeColor=Color.White;
        location.Controls.Add(Group(Caption("Enlem"),latitude,Caption("Boylam"),longitude,go));
        var minus=ButtonFor("−",()=>map.ScaleAt(map.Zoom/1.5));minus.AccessibleName="Uzaklaştır";
        var plus=ButtonFor("+",()=>map.ScaleAt(map.Zoom*1.5));plus.AccessibleName="Yakınlaştır";
        clearPin=ButtonFor("Seçimi kaldır",()=>{map.pinned=-1;map.Invalidate();Inspect();});
        location.Controls.Add(Group(minus,zoom,plus,ButtonFor(TerrainModel.IsDemo?"Tüm örnek":"Tüm "+model.package.name,()=>map.ScaleAt(1)),
            ButtonFor(model.package.IsAnkara?"Dağyaka":"Paket merkezi",()=>{ResetCoordinates();tabs.SelectedIndex=0;map.ShowCentre();}),clearPin));
        location.Controls.Add(ButtonFor("Veri paketleri",()=>{
            string next=PackageManager.Select(this);
            if(next==null)return;
            try{
                var info=new System.Diagnostics.ProcessStartInfo(Application.ExecutablePath,"--region"){UseShellExecute=false,WorkingDirectory=AppDomain.CurrentDomain.BaseDirectory};
                info.EnvironmentVariables["AGROHARITA_DATA"]=next;
                using(var process=System.Diagnostics.Process.Start(info)){if(process==null)throw new InvalidOperationException("Yeni oturum başlatılamadı.");}
                Close();
            }catch(Exception ex){MessageBox.Show(this,ex.Message,"Veri paketi");}
        }));
        location.Controls.Add(coordinateMessage);
        coordinateMessage.Name="coordinateMessage";coordinateMessage.ForeColor=Color.FromArgb(255,220,148);
        foreach(var input in new[]{latitude,longitude}){
            hints.SetToolTip(input,"WGS84 ondalık derece. Virgül veya nokta kullanabilirsiniz.");
            input.KeyDown+=(o,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;GoToCoordinate();}};
        }
        location.TabIndex=1;settings.TabIndex=2;layers.TabIndex=3;body.TabIndex=4;
        ConfigureCompactBars(brand,location,settings,layers);
        EventHandler changeCover=(o,e)=>{
            cover=greenhouse.Checked?new GreenhouseScenario((double)heat.Value,(int)transmission.Value):null;
            greenhouseBar.Visible=greenhouse.Checked;
            microButton.Text=greenhouse.Checked?"3B açık arazi":"3B parsel";
            frostMap.Text=greenhouse.Checked?"Dış ortam donu":"Don haritası";
            RefreshLayer();
        };
        greenhouse.CheckedChanged+=changeCover;heat.ValueChanged+=changeCover;transmission.ValueChanged+=changeCover;
        var r=m.region;map.centreMarker=new PointF((float)(((r.center.lon-r.bbox.west)*3600+.5)/r.width),(float)(((r.bbox.north-r.center.lat)*3600+.5)/r.height));
        map.satellite=new Satellite(m);
        foreach(var mode in new[]{imagery,frostMap,cropMap})
            mode.CheckedChanged+=(o,e)=>ChangeMode((CheckBox)o);
        frostLimit.SelectedIndexChanged+=(o,e)=>{if(frostMap.Checked)RefreshLayer();else Inspect();};
        map.PositionChanged+=Inspect;map.ViewChanged+=()=>{if(Visible&&IsHandleCreated)RefreshLayer();};
        map.PinChosen+=()=>{
            if(tabs.SelectedIndex==1||tabs.SelectedTab==colourPage)tabs.SelectedIndex=0;
            var p=map.PinPosition;
            latitude.Text=(r.bbox.north-(p.Y*(double)r.height-.5)/3600).ToString("F6");
            longitude.Text=(r.bbox.west+(p.X*(double)r.width-.5)/3600).ToString("F6");
            coordinateMessage.Text="";
        };
        map.HoverChanged+=()=>hoverTimer.Start();
        hoverTimer.Tick+=(o,e)=>{hoverTimer.Stop();if(map.pinned<0&&map.hover!=inspectedCell)Inspect();};
        crop.SelectedIndexChanged+=(o,e)=>{
            if(cropMap.Checked&&SelectedCrop>=0)cropMap.Checked=false;
            else RefreshLayer();
        };
        mapPeriod.SelectedIndexChanged+=(o,e)=>{
            climateMonth.Enabled=MapMonth<0;
            if(MapMonth>=0){climateMonth.SelectedIndex=MapMonth;imagery.Checked=false;}
            RefreshLayer();
        };
        foreach(var b in new[]{irrigation,relief,water})b.CheckedChanged+=(o,e)=>RefreshLayer();
        centre.CheckedChanged+=(o,e)=>{map.showCentre=centre.Checked;map.Invalidate();};
        lab.Enabled=false;
        lab.CheckedChanged+=(o,e)=>{
            labCell=lab.Checked?map.pinned:-1;ph.Enabled=lab.Checked;lab.Text=lab.Checked?"Noktada pH":"pH ölçümü";
            RefreshLayer();
        };ph.ValueChanged+=(o,e)=>RefreshLayer();
        Load+=(o,e)=>{
            var screen=Screen.FromControl(this).WorkingArea;
            if(StartPosition==FormStartPosition.CenterScreen&&(Width>screen.Width||Height>screen.Height))
                WindowState=FormWindowState.Maximized;
        };
        Shown+=(o,e)=>{
            if(Environment.GetCommandLineArgs().Contains("--urun-renkleri"))cropMap.Checked=true;
            else RefreshLayer();
        };
        FormClosed+=(o,e)=>{if(renderRequest!=null)renderRequest.Cancel();hoverTimer.Dispose();hints.Dispose();if(map.layer!=null)map.layer.Dispose();map.satellite.Dispose();};
    }
    void ResetCoordinates(){
        latitude.Text=model.region.center.lat.ToString("0.######",CultureInfo.CurrentCulture);
        longitude.Text=model.region.center.lon.ToString("0.######",CultureInfo.CurrentCulture);
        coordinateMessage.Text="";
    }
    void GoToCoordinate(){
        double lat,lon;
        if(!Centre.TryCoordinate(latitude.Text,90,out lat)||!Centre.TryCoordinate(longitude.Text,180,out lon)){
            coordinateMessage.Text="Enlem ve boylamı ondalık derece olarak girin.";return;
        }
        var r=model.region;
        double x=(lon-r.bbox.west)*3600+.5,y=(r.bbox.north-lat)*3600+.5;
        if(x<0||x>=r.width||y<0||y>=r.height||!model.Contains(lat,lon)){
            coordinateMessage.Text=TerrainModel.IsDemo?"Bu koordinat demo alanı dışında.":"Bu koordinat seçilen çalışma alanı dışında.";return;
        }
        coordinateMessage.Text="";tabs.SelectedIndex=0;map.FocusLocation(x/r.width,y/r.height,(int)y*r.width+(int)x);
    }
    int labCell=-1;
    double? LabPh{get{return lab.Checked&&inspectedCell==labCell?(double?)ph.Value:null;}}
    int MapMonth{get{return mapPeriod.SelectedIndex-1;}}
    int SelectedCrop{get{return crop.SelectedIndex==model.crops.Length?-1:crop.SelectedIndex;}}
    int Threshold{get{return -2*frostLimit.SelectedIndex;}}
    void OpenMicro(){
        if(map.layer==null||renderRequest!=null)return;
        int i=map.pinned>=0?map.pinned:inspectedCell;if(i<0||!model.Available(i,LabPh))return;
        var r=model.region;
        double x=i%r.width,y=i/r.width;
        var centre=map.centreMarker;
        if(map.pinned>=0){x=map.PinPosition.X*(double)r.width-.5;y=map.PinPosition.Y*(double)r.height-.5;}
        else if(i==(int)(centre.Y*r.height)*r.width+(int)(centre.X*r.width)){
            x=(r.center.lon-r.bbox.west)*3600;y=(r.bbox.north-r.center.lat)*3600;
        }
        int k=SelectedCrop<0?LeadingCrop(i,currentRanking):SelectedCrop;
        if(k<0)return;
        var scene=new ParcelScene{lat=r.bbox.north-y/3600,lon=r.bbox.west+x/3600,crop=model.crops[k].id,irrigated=irrigation.Checked,ph=LabPh};
        try{
            if(localBuildings==null)localBuildings=new BuildingSet(Path.Combine(TerrainModel.Data,"buildings","index.json"));
            using(var window=new MicroWindow(model,localBuildings,scene))window.ShowDialog(this);
        }catch(Exception ex){MessageBox.Show(this,ex.Message,"Mikroparsel açılamadı");}
    }
    void OpenAnnual(){
        if(map.layer==null||inspectedCell<0||renderRequest!=null)return;
        int k=SelectedCrop<0?LeadingCrop(inspectedCell,currentRanking):SelectedCrop;
        using(var charts=new AnnualWindow(model,inspectedCell,k,irrigation.Checked,LabPh,Threshold,frostMap.Checked,cover)){
            charts.ShowDialog(this);
        }
    }
    async void RefreshLayer(){
        if(switchingMode)return;
        if(renderRequest!=null)renderRequest.Cancel();
        var request=new System.Threading.CancellationTokenSource();
        renderRequest=request;
        int idx=crop.SelectedIndex,month=MapMonth;
        int? frost=frostMap.Checked?(int?)Threshold:null;
        bool irrigated=irrigation.Checked,shading=relief.Checked,runon=water.Checked;
        double? measuredPh=LabPh;int measurementCell=labCell;
        var shelter=cover;
        bool categorical=cropMap.Checked;
        int preferred=PreferredCrop;
        if(categorical){colourGrid.Visible=false;colourTitle.Text="Renkler hesaplanıyor…";ResetColourReadout();}
        annualButton.Enabled=microButton.Enabled=compare.Enabled=balanceButton.Enabled=false;
        areaGrid.Visible=false;summary.Text="Görünen alan hesaplanıyor…";
        renderStatus.Text="Harita hesaplanıyor…";renderStatus.Visible=true;
        var currentView=map.CurrentView();
        Layer result=null;
        try{
            await Task.Delay(35,request.Token);
            result=await Task.Run(()=>model.Render(currentView,idx==model.crops.Length?-1:idx,irrigated,measuredPh,shading,runon,month,frost,request.Token,shelter,categorical,preferred,measurementCell),request.Token);
            if(request.IsCancellationRequested||IsDisposed)return;
            var old=map.layer;map.layer=result;result=null;
            renderRequest=null;renderStatus.Text="";annualButton.Enabled=microButton.Enabled=compare.Enabled=true;
            if(old!=null)old.Dispose();
            if(old==null&&map.pinned<0)map.hover=model.grids["terrain"].Cell(model.region.center.lat,model.region.center.lon);
            map.Invalidate();Inspect();ShowMapContext();
            var a=map.layer;
            if(frostMap.Checked){
                summary.Text=a.frostCells==0?renderStatus.Text:string.Format("{0} • Dış ortamda don\nTakvim içinde don görülen yılların ortalaması  %{1:F1}\nDeğerlendirilen örneklerin payı  %{2:F1}",mapPeriod.Text,a.frostPercent,100.0*a.frostCells/Math.Max(1,a.domain))
                    +(SelectedCrop<0?"\nOrtak birincilikte en yüksek don sıklığı alınır.":"");
                return;
            }
            ShowArea(a);
            if(categorical)ShowColours(a);
        }catch(OperationCanceledException){if(!request.IsCancellationRequested)throw;}
        catch(Exception ex){
            if(!request.IsCancellationRequested&&!IsDisposed){
                renderStatus.Text="Harita güncellenemedi";summary.Text=ex.Message;
                if(categorical)colourTitle.Text=renderStatus.Text;
                if(map.layer!=null){map.layer.Dispose();map.layer=null;}map.Invalidate();
                ClearResults("");
            }
        }finally{
            if(renderRequest==request)renderRequest=null;
            if(result!=null)result.Dispose();
            request.Dispose();
        }
    }
    void Inspect(){
        zoom.Text=map.Zoom.ToString("0.#")+"×";if(map.layer==null)return;
        clearPin.Enabled=map.pinned>=0;
        int i=map.pinned>=0?map.pinned:map.hover;if(i<0)i=inspectedCell;if(i<0)return;
        inspectedCell=i;
        if(lab.Checked&&map.pinned!=labCell)lab.Checked=false;
        lab.Enabled=map.pinned>=0&&model.Inside(i)&&model.LandAt(i)!=LandType.Built&&model.LandAt(i)!=LandType.Water;
        if(!model.Inside(i)){
            ClearResults("Harita sınırları içinde bir nokta seçin.");return;
        }
        bool available=model.Available(i,LabPh);
        annualButton.Enabled=renderRequest==null;
        var all=model.RankedAt(i,MapMonth,irrigation.Checked,LabPh,cover,model.crops.Length,true);
        var ranked=all.TakeWhile(r=>r.period.score>=TerrainModel.RecommendationThreshold).ToArray();
        ShowRanking(ranked,available,all);
        var land=model.LandAt(i);var soil=model.SoilAt(i,LabPh);
        int leading=ranked.Count(v=>v.rank==1);
        int k=SelectedCrop<0?LeadingCrop(i,ranked):model.Best(i,SelectedCrop,MapMonth,irrigation.Checked,LabPh,cover);
        int compared=SelectedCrop>=0?SelectedCrop:k;
        ShowFrost(i,compared,ranked);
        context.Text=string.Format("{0}   ·   Hücre   {1:F5}° K   {2:F5}° D",map.pinned>=0?"Sabit":"Önizleme",model.Lat(i),model.Lon(i));
        string landNote=land==LandType.Other?"WorldCover tarla sınıfı dışında. Ekilebilirlik doğrulanmadı.":"";
        nearField.Visible=!available;balanceButton.Visible=available&&compared>=0;
        microButton.Enabled=balanceButton.Enabled=available&&compared>=0&&renderRequest==null;
        if(soil.estimated!=SoilEstimate.None)landNote+=" Komşu tarla tahmini · "+SoilValues.Fields(soil.estimated);
        pointNote.Text=landNote.Trim();
        pointNote.Visible=pointNote.Text.Length>0;
        pointHeadline.Text=compared<0?crop.Text:model.crops[compared].name_tr;
        string result="";
        if(!available){
            pointHeadline.Text=land==LandType.Water?"Kalıcı su yüzeyi":land==LandType.Built?"Yapılaşmış alan":"Veri eksik";
            result=(land==LandType.Water||land==LandType.Built)?"Arazi örtüsü sınıfına göre bu hücre puanlanmaz.":MissingInputs(i,soil);
            if(land!=LandType.Water&&land!=LandType.Built&&(soil.Missing&SoilEstimate.Ph)!=0)
                result+="\nÖlçümünüz varsa üstte pH ölçümü seçeneğini açın.";
        }else{
            if(SelectedCrop<0&&leading>1)pointHeadline.Text+=" · ortak birinci";
            if(k<0)result=SelectedCrop<0?"Bu dönem 35 puana ulaşan aday yok.\nSu dengesi ve 3B parsel için bir ürün seçin.":mapPeriod.Text+" · Takvim dışında veya dinlenmede";
            else{
                var v=model.ForPeriod(i,k,MapMonth,irrigation.Checked,LabPh,cover).Value;
                result=string.Format("{0}   ·   {1}   ·   {2:F1}/100  ({3})",cover==null?"Açık tarla":"Sera",mapPeriod.Text,v.score,TerrainModel.ClassName(TerrainModel.ScoreClass(v.score)));
                result+=string.Format("\nIsı %{0:F0}   Su %{1:F0}   pH %{2:F0}   Eğim %{3:F0}",v.thermal*100,v.water*100,v.soil*100,v.topo*100);
            }
            if(compared>=0)result+="\n"+model.Production(i,compared,irrigation.Checked,LabPh,cover);
            if(leading==1){
                bool fragile=model.Sensitive(i,MapMonth,irrigation.Checked,LabPh,cover);
                tieInfo.Text=(fragile?"Birinci hassas · puan farkı veya pH.":"Birinci, pH testlerinde en az 1 puan önde.")+
                    (ranked.Length>1?string.Format(" İlk fark {0:F2} puan.",ranked[0].period.score-ranked[1].period.score):"");
            }
        }
        info.Text=result;
        int month=climateMonth.SelectedIndex;
        terrainInfo.Text="Yükseklik   "+Number(model.Elevation(i),"F1")+" m"
            +"\nEğim   "+Number(model.Slope(i),"F1")+"°    Bakı   "+Number(model.Aspect(i),"F0")+"°"
            +"\npH   "+Number(soil.ph,"F1")+(LabPh.HasValue?" (ölçüm)":"")
            +"\nAzot   "+Number(soil.nitrogen,"F2")+" g/kg"
            +"\nOrg. karbon   "+Number(soil.carbon,"F1")+" g/kg"
            +"\nCEC   "+Number(soil.cec,"F1")+" cmol(c)/kg"
            +"\n\n35 mm yağışta yüzey akışı\n"+Number(model.StormRunoff(soil.cn),"F1")+" mm (ortalama ön nem)"
            +"\nÜstten gelen su   "+Number(model.Incoming(i),"N0")+" m³\n"+(model.package.LocalD8?"(D8 · veri alanı içinden)":"(90 m hücreye, il içi katkı)")
            +(TerrainModel.IsDemo?"\nÖrnek akış   ":"\n2021 ort. akış   ")+Number(model.Runoff(i),"F3")+" mm/gün"
            +"\nIslaklık indisi   "+Number(model.Twi(i),"F1")
            +"\n\nToprak nemi • "+climateMonth.Text+(TerrainModel.IsDemo?"\nÖrnek değerler (m³/m³)":"\n1991–2020 ortalaması (m³/m³)")
            +"\n0–7 cm   "+Number(model.Moisture(i,0,month),"F3")
            +"\n7–28 cm   "+Number(model.Moisture(i,1,month),"F3")
            +"\n28–100 cm   "+Number(model.Moisture(i,2,month),"F3");
        climateInfo.Text=string.Format("Sıcaklık   {0} °C     Yağış   {1} mm\nGüneş ışınımı   {2} W/m²\nRüzgâr   {3} m/s     Nem   %{4}\nPotansiyel ET   {5} mm/ay",
            Number(model.WeatherAt(0,month,i),"F1"),Number(model.WeatherAt(1,month,i),"F0"),Number(model.WeatherAt(3,month,i),"F0"),
            Number(model.WeatherAt(4,month,i),"F1"),Number(model.WeatherAt(5,month,i),"F0"),Number(model.WeatherAt(2,month,i),"F0"));
    }
    void ClearResults(string message){
        context.Text=pointHeadline.Text=pointNote.Text=frostInfo.Text=airDetail.Text=climateInfo.Text=terrainInfo.Text="";
        ShowRanking(new RankedCrop[0],false);info.Text=message;
        nearField.Visible=balanceButton.Visible=false;microButton.Enabled=annualButton.Enabled=false;
    }
    // Use the same winning calendar as the map for point details and charts.
    int LeadingCrop(int i,RankedCrop[] ranked){
        if(ranked.Length==0)return -1;
        if(cropMap.Checked&&PreferredCrop>=0&&ranked.Any(r=>r.rank==1&&r.crop==PreferredCrop))return PreferredCrop;
        int k=ranked[0].crop,high=-1;
        if(frostMap.Checked)foreach(var entry in ranked){
            if(entry.rank!=1)break;
            int hits=model.FrostHits(i,model.crops[entry.crop],MapMonth,Threshold);
            if(hits!=FrostProfile.Outside&&hits>high){high=hits;k=entry.crop;}
        }
        return k;
    }
    void ShowFrost(int i,int compared,RankedCrop[] ranked){
        byte air=model.FrostHits(i,null,MapMonth,Threshold);
        byte hits=compared<0?FrostProfile.Outside:model.FrostHits(i,model.crops[compared],MapMonth,Threshold);
        string title=compared<0?"Ürün maruziyeti":model.crops[compared].name_tr+" takvimi";
        if(frostMap.Checked&&SelectedCrop<0&&ranked.Length>1&&ranked[1].rank==1){
            title="Ortak birincilerde en yüksek";
        }
        string exposure=compared<0?"Aktif ürün yok":hits==FrostProfile.Outside?"Dönem dışı":Frequency(hits);
        frostInfo.Text=air==FrostProfile.Outside?"Don arşivinde veri eksik.":string.Format(
            "Dış hava ≤ {0} °C   ·   {1}\n{2}   {3}\n{4}   {5}",Threshold,MapMonth<0?"Yıl / ürün sezonu":mapPeriod.Text,
            MapMonth<0?"Yıl içinde":"Ay içinde",Frequency(air),title,exposure)+
            "\nSıklık, en az bir don görülen yılların payıdır. Bitki zararını göstermez. Çeşit ve gelişme evresi önemlidir.";
        airDetail.Text=frostInfo.Text+(TerrainModel.IsDemo?"\nDemo • 30 yıllık sentetik seri":"\nERA5-Land 1991–2020   ·   ~9 km   ·   2 m yüksekliğinde");
    }
    static string Frequency(byte hits){return string.Format("%{0:F0}  ({1}/{2} yıl)",100.0*hits/FrostHistory.Years,hits,FrostHistory.Years);}
    string MissingInputs(int i,SoilValues soil){
        var fields=new List<string>();
        var required=soil.Missing&(SoilEstimate.Ph|SoilEstimate.Curve);if(required!=SoilEstimate.None)fields.Add(SoilValues.Fields(required));
        if(double.IsNaN(model.WeatherAt(0,0,i)))fields.Add("iklim");

        return fields.Count>0?"Puanlama için eksik • "+string.Join(", ",fields.ToArray()):"Puanlama için gerekli iklim veya arazi verisi eksik.";
    }
    static string Number(double value,string format){return double.IsNaN(value)?"—":value.ToString(format);}
    void EditCatalog(){
        var path=TerrainModel.CatalogPath;
        using(var dialog=new Form{Text="Bitki kataloğu",Size=new Size(740,590),StartPosition=FormStartPosition.CenterParent}){
            var editor=new TextBox{Multiline=true,MaxLength=0,Dock=DockStyle.Fill,ScrollBars=ScrollBars.Both,WordWrap=false,Font=new Font("Consolas",10),Text=File.ReadAllText(path).Replace("\r\n","\n").Replace("\n","\r\n")};
            var save=ButtonFor("Kaydet ve yeniden aç",()=>{
                try{
                    string local=TerrainModel.LocalCatalog;
                    string temp=local+"."+Guid.NewGuid().ToString("N")+".tmp";
                    try{
                        File.WriteAllText(temp,editor.Text);
                        DataPackage.Catalogue(temp);
                        if(File.Exists(local))File.Replace(temp,local,local+".bak");else File.Move(temp,local);
                    }finally{if(File.Exists(temp))File.Delete(temp);}
                    Environment.SetEnvironmentVariable("AGROHARITA_DEFAULT_CATALOG",null);
                    dialog.Close();Application.Restart();
                }catch(Exception ex){MessageBox.Show(dialog,ex.Message);}
            });save.Dock=DockStyle.Bottom;dialog.Controls.Add(editor);dialog.Controls.Add(save);dialog.ShowDialog(this);
        }
    }
}
static class Program {
    static DialogResult ChooseData(string area){
        using(var form=new Form{Text="AgroHarita "+ReleaseInfo.Version,StartPosition=FormStartPosition.CenterScreen,
            Font=new Font("Segoe UI",10),AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,
            FormBorderStyle=FormBorderStyle.FixedDialog,MinimizeBox=false,MaximizeBox=false,BackColor=Color.White}){
            var list=new FlowLayoutPanel{AutoSize=true,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(20)};
            list.Controls.Add(new Label{AutoSize=true,Text="Çalışma alanı seçin",Font=new Font(form.Font.FontFamily,15,FontStyle.Bold)});
            var open=new Button{Text="Ankara il geneli   ·   25 ilçe   ·   Açık veri",DialogResult=DialogResult.OK,
                BackColor=Color.FromArgb(12,100,84),ForeColor=Color.White,Enabled=File.Exists(Path.Combine(area,"region.json"))};
            var other=new Button{Text="Bilgisayarımdaki bir il paketini aç",DialogResult=DialogResult.Yes};
            var demo=new Button{Text="Sentetik demoyu dene",DialogResult=DialogResult.No};
            foreach(var button in new[]{open,other,demo}){
                button.FlatStyle=FlatStyle.Flat;button.Size=new Size(form.Font.Height*24,form.Font.Height*2+8);
                list.Controls.Add(button);
            }
            var guide=new LinkLabel{AutoSize=true,Text="Veri kaynakları ve indirme adımları",Padding=new Padding(0,7,0,7)};
            guide.LinkClicked+=(s,e)=>ShowGuide(form);
            list.Controls.Add(guide);
            list.Controls.Add(new Label{AutoSize=true,Text="Ön değerlendirme içindir. Saha doğrulaması tamamlanmadı."});
            form.Controls.Add(list);form.AcceptButton=open;
            return form.ShowDialog();
        }
    }
    public static void ShowGuide(Form parent){
        var path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"VERI_ERISIMI.md");
        if(!File.Exists(path)){MessageBox.Show(parent,"VERI_ERISIMI.md bulunamadı. Paketin tamamını çıkarın.");return;}
        using(var form=new Form{Text="Veriye erişim  •  AgroHarita",Size=new Size(790,650),StartPosition=FormStartPosition.CenterParent,
            Padding=new Padding(20),BackColor=Color.White}){
            var box=new RichTextBox{Dock=DockStyle.Fill,BorderStyle=BorderStyle.None,ReadOnly=true,BackColor=Color.White,
                Font=new Font("Segoe UI",11),DetectUrls=true,AccessibleName="Veri kaynakları ve indirme adımları"};
            form.Controls.Add(box);
            using(var bold=new Font(box.Font.FontFamily,13,FontStyle.Bold)){
                foreach(var line in File.ReadAllLines(path)){
                    bool heading=line.StartsWith("#");
                    box.SelectionFont=heading?bold:box.Font;
                    box.SelectionColor=heading?Color.FromArgb(12,100,84):Color.FromArgb(28,50,56);
                    box.AppendText(System.Text.RegularExpressions.Regex.Replace(line.TrimStart('#',' ').Replace("`",""),
                        @"\[([^\]]+)\]\((https://[^)]+)\)","$1\n$2\n")+"\n");
                }
                box.LinkClicked+=(s,e)=>{
                    Uri url;
                    if(Uri.TryCreate(e.LinkText,UriKind.Absolute,out url)&&url.Scheme=="https"){
                        try{System.Diagnostics.Process.Start(url.AbsoluteUri);}
                        catch(Exception ex){MessageBox.Show(form,ex.Message);}
                    }
                };
                box.Select(0,0);box.ScrollToCaret();form.ShowDialog(parent);
            }
        }
    }
    [DllImport("user32.dll")]static extern bool SetProcessDpiAwarenessContext(IntPtr value);
    [STAThread]static void Main(string[] args){
        try{SetProcessDpiAwarenessContext(new IntPtr(-4));}catch(EntryPointNotFoundException){}
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        try{
            string path=Environment.GetEnvironmentVariable("AGROHARITA_DATA");
            bool noDefault=string.IsNullOrWhiteSpace(path)&&
                !File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"demo-data","SYNTHETIC"));
            var open=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ankara-data");
            if(args.Contains("--choose")||(args.Length==0&&string.IsNullOrWhiteSpace(path)&&Directory.Exists(open))){
                var answer=ChooseData(open);
                if(answer!=DialogResult.OK&&answer!=DialogResult.Yes&&answer!=DialogResult.No)return;
                path=answer==DialogResult.OK?open:null;
                Environment.SetEnvironmentVariable("AGROHARITA_DATA",path);
                if(answer!=DialogResult.No)args=args.Concat(new[]{"--region"}).ToArray();
                noDefault=!File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"demo-data","SYNTHETIC"));
            }
            if(args.Contains("--ankara")||args.Contains("--region")||noDefault){
                if(string.IsNullOrWhiteSpace(path)){
                    path=PackageManager.Select(null);
                    if(path==null)return;
                }
                if(File.Exists(Path.Combine(path,"SYNTHETIC")))
                    throw new InvalidDataException("Bu klasör sentetik örnek içeriyor. Ankara veri klasörünü seçin veya demo.bat kullanın.");
                Environment.SetEnvironmentVariable("AGROHARITA_DATA",Path.GetFullPath(path));
            }
            if(TerrainModel.CatalogPath==TerrainModel.LocalCatalog){
                try{DataPackage.Catalogue(TerrainModel.LocalCatalog);}
                catch(Exception ex){
                    if(MessageBox.Show("Yerel katalog okunamadı.\n"+ex.Message+
                        "\n\nDosyayı koruyarak bu oturumda varsayılan katalogla devam edilsin mi?",
                        "Bitki kataloğu",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes)return;
                    Environment.SetEnvironmentVariable("AGROHARITA_DEFAULT_CATALOG","1");
                }
            }
            Application.Run(new DesktopWindow(new TerrainModel()));
        }
        catch(Exception e){MessageBox.Show(e.Message,"AgroHarita Ankara açılamadı",MessageBoxButtons.OK,MessageBoxIcon.Error);}
    }
}}
