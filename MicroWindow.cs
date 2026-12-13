using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace AgroHarita {
public sealed class ParcelView : Control {
    ParcelResult result;
    Bitmap texture;
    public bool tilted,placing;
    public int layer;
    public Action<double,double> Place;
    public Action<ParcelSolid> PickBuilding;
    double scale,cx,cy;
    public ParcelView(){DoubleBuffered=true;ResizeRedraw=true;BackColor=Color.FromArgb(235,240,232);}
    static Color Blend(Color a,Color b,double t){
        t=TerrainModel.Clamp(t,0,1);
        return Color.FromArgb((int)(a.R+(b.R-a.R)*t),(int)(a.G+(b.G-a.G)*t),(int)(a.B+(b.B-a.B)*t));
    }
    public void Display(ParcelResult value){
        result=value;if(texture!=null){texture.Dispose();texture=null;}
        if(result==null){Invalidate();return;}
        int n=result.w*result.h;var rgb=new int[n];
        double peak=result.capacity,water=Math.Max(1,result.water.Max());
        for(int i=0;i<n;i++){
            Color c;
            if(result.blocked[i])c=Color.FromArgb(87,83,78);
            else if(double.IsNaN(result.et[i])||(layer==0&&double.IsNaN(result.root[i]))||(layer==1&&double.IsNaN(result.light[i])))c=Color.Bisque;
            else if(layer==2)c=Blend(Color.FromArgb(245,238,204),Color.SteelBlue,result.water[i]/water);
            else if(layer==1)c=Blend(Color.FromArgb(48,54,90),Color.FromArgb(255,224,126),(result.light[i]-.30)/.70);
            else c=Blend(Color.FromArgb(241,197,124),Color.FromArgb(42,120,78),peak>0?result.root[i]/peak:0);
            rgb[i]=c.ToArgb();
        }
        texture=new Bitmap(result.w,result.h,PixelFormat.Format32bppArgb);
        var data=texture.LockBits(new Rectangle(0,0,result.w,result.h),ImageLockMode.WriteOnly,texture.PixelFormat);
        try{Marshal.Copy(rgb,0,data.Scan0,n);}finally{texture.UnlockBits(data);}
        Invalidate();
    }
    protected override void Dispose(bool disposing){if(disposing&&texture!=null)texture.Dispose();base.Dispose(disposing);}
    PointF Project(double x,double y,double z=0){
        return new PointF((float)(cx+scale*(tilted?x-.60*y:x)),(float)(cy+scale*(tilted?.38*x+.63*y-.85*z:y)));
    }
    PointF GroundPoint(Point p){
        double a=(p.X-cx)/scale,b=(p.Y-cy)/scale;
        double y=tilted?(b-.38*a)/.858:b;
        return new PointF((float)(tilted?a+.60*y:a),(float)y);
    }
    protected override void OnMouseClick(MouseEventArgs e){
        if(result==null||scale<=0||e.Button!=MouseButtons.Left)return;
        var p=GroundPoint(e.Location);
        if(placing&&Place!=null&&Math.Abs(p.X)<=result.w*.5+ParcelScene.PlacementMargin&&Math.Abs(p.Y)<=result.h*.5+ParcelScene.PlacementMargin)Place(p.X,-p.Y);
        else if(!placing){
            if(!tilted&&PickBuilding!=null){
                var building=result.solids.LastOrDefault(o=>o.mapped&&o.bounds.Contains(p)&&Inside(o,p));
                PickBuilding(building);
            }
            int x=(int)Math.Floor(p.X+result.w*.5),y=(int)Math.Floor(p.Y+result.h*.5);
            if(x>=0&&x<result.w&&y>=0&&y<result.h&&ReadCell!=null)ReadCell(y*result.w+x);
        }
    }
    public Action<int> ReadCell;
    static bool Inside(ParcelSolid obj,PointF p){
        bool inside=false;
        foreach(var ring in obj.rings){
            var a=ring[ring.Length-1];foreach(var b in ring){
                if((a.Y>p.Y)!=(b.Y>p.Y)&&p.X<a.X+(p.Y-a.Y)*(b.X-a.X)/(b.Y-a.Y))inside=!inside;
                a=b;
            }
        }
        return inside;
    }
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);if(result==null)return;
        double w=result.w,h=result.h;
        var bounds=new RectangleF((float)(-w*.5-8),(float)(-h*.5-8),(float)(w+16),(float)(h+16));
        var near=result.solids.Where(o=>o.bounds.IntersectsWith(bounds)).OrderBy(o=>o.bounds.Bottom+.6*o.bounds.Right).ToArray();
        double roofSpace=tilted&&near.Length>0?Math.Min(85,near.Max(o=>o.height))*.85:0;
        scale=Math.Max(.1,Math.Min((Width-24)/((tilted?w+.6*h:w)+16),(Height-55)/((tilted?.38*w+.63*h:h)+16+roofSpace)));
        cx=Width*.5;cy=Height*.5+(tilted?roofSpace*scale*.5:0);
        var g=e.Graphics;g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;
        var nw=Project(-w/2,-h/2);var ne=Project(w/2,-h/2);var sw=Project(-w/2,h/2);
        g.DrawImage(texture,new[]{nw,ne,sw},new RectangleF(0,0,result.w,result.h),GraphicsUnit.Pixel);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        foreach(var obj in near){
            var colour=obj.mapped?Color.FromArgb(119,113,105):Color.FromArgb(192,111,62);
            using(var brush=new SolidBrush(colour))
            using(var sides=new SolidBrush(ControlPaint.Dark(colour)))
            using(var roof=new GraphicsPath(FillMode.Alternate)){
                foreach(var ring in obj.rings){
                    var top=ring.Select(p=>Project(p.X,p.Y,tilted?obj.height:0)).ToArray();roof.AddPolygon(top);
                    if(tilted){
                        for(int i=0;i<ring.Length;i++){
                            int j=(i+1)%ring.Length;
                            var face=new[]{Project(ring[i].X,ring[i].Y),Project(ring[j].X,ring[j].Y),top[j],top[i]};
                            g.FillPolygon(sides,face);
                        }
                    }
                }
                g.FillPath(brush,roof);g.DrawPath(Pens.DimGray,roof);
            }
        }
        g.DrawPolygon(Pens.DarkSlateGray,new[]{nw,ne,Project(w/2,h/2),sw});
        g.DrawString(tilted?"3B • kuzey sağ üste":"Kuzey ↑",Font,Brushes.DarkSlateGray,10,9);
        if(!tilted){
            int metres=w<30?2:w<200?10:50;float bar=(float)(metres*scale);
            g.DrawLine(Pens.DarkSlateGray,12,Height-15,12+bar,Height-15);
            g.DrawString(metres+" m",Font,Brushes.DarkSlateGray,12,Height-35);
        }
    }
}

public sealed class MicroWindow : Form {
    readonly TerrainModel model;
    readonly BuildingSet buildings;
    ParcelScene scene;
    ParcelResult result;
    readonly ParcelView view=new ParcelView{Dock=DockStyle.Fill};
    readonly ComboBox crop=Combo(170),layer=Combo(170),items=Combo(205),shape=Combo(125);
    readonly NumericUpDown width=Num(6,ParcelScene.MaxSide,ParcelScene.MaxSide),depth=Num(6,ParcelScene.MaxSide,ParcelScene.MaxSide),rain=Num(0,150,35),capacity=Num(0,200,45),defaultH=Num(1,50,6);
    readonly TextBox latitude=new TextBox{Name="parcelLatitude",AccessibleName="Merkez enlemi",Width=98};
    readonly TextBox longitude=new TextBox{Name="parcelLongitude",AccessibleName="Merkez boylamı",Width=98};
    readonly Label coordinateError=LabelFor("");
    readonly NumericUpDown objW=Num(1,100,5),objD=Num(1,100,5),objH=Num(1,80,4),angle=Num(0,360,0);
    readonly CheckBox mapped=new CheckBox{Text="Çevredeki binaları kullan",AutoSize=true},irrigated=new CheckBox{Text="Sulu tarım",AutoSize=true};
    readonly CheckBox tilt=new CheckBox{Text="3B görünüm",AutoSize=true};
    readonly Label summary=LabelFor(""),waterInfo=LabelFor(""),cellInfo=LabelFor(""),status=LabelFor(""),coords=LabelFor("");
    readonly Label colourKey=LabelFor(""),picked=LabelFor("Planda bir binaya tıklayarak yüksekliğini düzenleyin.");
    readonly NumericUpDown pickedH=Num(1,80,6);
    readonly FlowLayoutPanel pickedRow;
    string pickedId;
    readonly Button place,move,apply,remove;
    CancellationTokenSource running;
    bool syncing,moving;
    const string Filter="AgroHarita mikroparsel (*.agroparsel)|*.agroparsel";
    static NumericUpDown Num(int min,int max,int value){return new NumericUpDown{Minimum=min,Maximum=max,Value=value,Width=60};}
    static ComboBox Combo(int width){return new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=width};}
    static Label LabelFor(string text){return new Label{AutoSize=true,Text=text,Margin=new Padding(3,4,3,4),MaximumSize=new Size(300,0)};}
    static Button Btn(string name,Action act){var b=new Button{Text=name,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink};b.Click+=(s,e)=>act();return b;}
    static FlowLayoutPanel Row(params Control[] values){var p=new FlowLayoutPanel{AutoSize=true,WrapContents=false,Margin=Padding.Empty};p.Controls.AddRange(values);return p;}
    static Label Heading(string text){var l=LabelFor(text);l.Font=new Font("Segoe UI",10,FontStyle.Bold);l.Margin=new Padding(3,10,3,2);return l;}
    static JavaScriptSerializer Json(){return new JavaScriptSerializer{MaxJsonLength=1000000};}
    public MicroWindow(TerrainModel model,BuildingSet buildings,ParcelScene scene){
        this.model=model;this.buildings=buildings;this.scene=scene;Text="AgroHarita • Mikroparsel"+TerrainModel.DemoLabel;
        Size=new Size(1130,820);MinimumSize=new Size(810,560);StartPosition=FormStartPosition.CenterParent;
        AutoScaleMode=AutoScaleMode.Dpi;Font=new Font("Segoe UI",10);BackColor=Color.White;
        var side=new FlowLayoutPanel{Dock=DockStyle.Right,Width=338,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,Padding=new Padding(8)};
        Controls.Add(view);Controls.Add(side);
        var bar=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,BackColor=Color.White,Padding=new Padding(5)};
        Controls.Add(bar);layer.Items.AddRange(new[]{"Olay sonrası kök suyu","Alınan ışınım","Toprağa sızan su"});layer.SelectedIndex=0;
        bar.Controls.Add(layer);bar.Controls.Add(tilt);bar.Controls.Add(Btn("Senaryo aç",LoadScene));bar.Controls.Add(Btn("Farklı kaydet",SaveScene));
        side.Controls.Add(Heading("Kök bölgesi ve sezon"));side.Controls.Add(summary);side.Controls.Add(waterInfo);side.Controls.Add(cellInfo);
        side.Controls.Add(Heading("Parsel merkezi"));side.Controls.Add(coords);
        side.Controls.Add(Row(LabelFor("Enlem"),latitude,LabelFor("Boylam"),longitude));
        side.Controls.Add(Btn("Koordinata git",ApplyCentre));
        coordinateError.ForeColor=Color.Maroon;coordinateError.Visible=false;side.Controls.Add(coordinateError);
        foreach(var field in new[]{latitude,longitude})field.KeyDown+=(s,e)=>{
            if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;ApplyCentre();}
        };
        side.Controls.Add(Row(LabelFor("En (m)"),width,LabelFor("Boy (m)"),depth));
        crop.Items.AddRange(model.crops);side.Controls.Add(Row(crop,irrigated));
        mapped.Enabled=buildings.HasRecords;
        if(!mapped.Enabled)mapped.Text="Bina verisi yok · Elle nesne ekleyin";
        side.Controls.Add(mapped);side.Controls.Add(Row(LabelFor("Bilinmeyen bina yüksekliği (m)"),defaultH));
        side.Controls.Add(picked);pickedRow=Row(LabelFor("Bina (m)"),pickedH,Btn("Yüksekliği uygula",()=>{
            if(pickedId!=null){scene.buildingHeights[pickedId]=(double)pickedH.Value;Calculate();}
        }));side.Controls.Add(pickedRow);pickedRow.Visible=false;
        side.Controls.Add(Heading("Örnek yağış olayı"));
        side.Controls.Add(Row(LabelFor("Yağış (mm)"),rain));side.Controls.Add(Row(LabelFor("Toprağın olaylık sızma sınırı (mm)"),capacity));
        side.Controls.Add(Heading("Kullanıcı nesneleri"));side.Controls.Add(items);
        shape.Items.AddRange(new[]{"Dikdörtgen prizma","Silindir"});shape.SelectedIndex=0;side.Controls.Add(shape);
        side.Controls.Add(Row(LabelFor("En (m)"),objW,LabelFor("Boy (m)"),objD));
        side.Controls.Add(Row(LabelFor("Yükseklik (m)"),objH,LabelFor("Açı (°)"),angle));
        place=Btn("Haritaya ekle",()=>Arm(false));move=Btn("Taşı",()=>Arm(true));
        apply=Btn("Uygula",EditObject);remove=Btn("Kaldır",RemoveObject);
        side.Controls.Add(Row(place,move,apply,remove));
        side.Controls.Add(status);
        bar.Controls.Add(colourKey);ShowKey();
        side.Controls.Add(LabelFor(TerrainModel.IsDemo?"Demo parseli sentetik topografya ve iklim kullanır.":"Hücre 1 m². Topografya ~30 m, iklim ~1 km. Olay sezon ortasına eklenir. Gölge: ET talebinde %65 ışınım payı ve bitkiye göre üstel doygunluk senaryosu. Kalibre edilmedi. Dinamik fenolojide olgunluk sonrası olay kök deposuna eklenmez."));
        if(buildings.HasRecords)side.Controls.Add(LabelFor("Bina ayak izleri © Microsoft Global ML Building Footprints • CDLA Permissive 2.0."));
        foreach(var field in new[]{width,depth,rain,capacity,defaultH})field.ValueChanged+=(s,e)=>ControlsChanged();
        crop.SelectedIndexChanged+=(s,e)=>ControlsChanged();mapped.CheckedChanged+=(s,e)=>ControlsChanged();irrigated.CheckedChanged+=(s,e)=>ControlsChanged();
        items.SelectedIndexChanged+=(s,e)=>SelectObject();
        layer.SelectedIndexChanged+=(s,e)=>{view.layer=layer.SelectedIndex;view.Display(result);ShowKey();};
        tilt.CheckedChanged+=(s,e)=>{view.tilted=tilt.Checked;view.Invalidate();};
        view.Place=PlaceAt;view.ReadCell=InspectCell;
        view.PickBuilding=b=>{
            pickedId=b==null?null:b.sourceId;pickedRow.Visible=b!=null;
            picked.Text=b==null?"Planda bir binaya tıklayarak yüksekliğini düzenleyin.":"Seçili bina • "+(b.assumed?"varsayılan yükseklik":"senaryo yüksekliği");
            if(b!=null)pickedH.Value=(decimal)TerrainModel.Clamp(b.height,(double)pickedH.Minimum,(double)pickedH.Maximum);
        };
        LoadControls();Shown+=(s,e)=>Calculate();FormClosed+=(s,e)=>{if(running!=null)running.Cancel();};
    }
    void ShowKey(){
        colourKey.Text=layer.SelectedIndex==0?"Sarı · Boş kök deposu     Yeşil · Dolu depo":layer.SelectedIndex==1?"Mor: %30  •  Sarı: %100 ışınım":"Açık: 0  •  Mavi: "+(result==null?"en yüksek":result.water.Max().ToString("0.#")+" mm");
    }
    void LoadControls(){
        syncing=true;
        width.Value=scene.width;depth.Value=scene.depth;rain.Value=(decimal)scene.rain;capacity.Value=(decimal)scene.capacity;defaultH.Value=(decimal)scene.defaultHeight;
        crop.SelectedIndex=Array.FindIndex(model.crops,c=>c.id==scene.crop);mapped.Checked=buildings.HasRecords&&scene.buildings;irrigated.Checked=scene.irrigated;
        scene.buildings=mapped.Checked;
        ShowCentre();
        ListObjects(-1);syncing=false;
        if(view.PickBuilding!=null)view.PickBuilding(null);
    }
    void ShowCentre(){
        coords.Text=string.Format("Seçili   {0:F6}° K   {1:F6}° D",scene.lat,scene.lon);
        latitude.Text=scene.lat.ToString("0.######",CultureInfo.CurrentCulture);
        longitude.Text=scene.lon.ToString("0.######",CultureInfo.CurrentCulture);
        coordinateError.Visible=false;
    }
    void ApplyCentre(){
        double lat,lon;
        if(!Centre.TryCoordinate(latitude.Text,90,out lat)||!Centre.TryCoordinate(longitude.Text,180,out lon)){
            coordinateError.Text="Enlem ve boylamı ondalık derece olarak girin.";
            coordinateError.Visible=true;return;
        }
        if(!scene.Fits(model.region,lat,lon)){
            coordinateError.Text="Parselin tamamı seçili il veri alanına sığmalı. Merkezi veya boyutları değiştirin.";
            coordinateError.Visible=true;return;
        }
        var g=model.grids["terrain"];
        if(g.Cell(lat,lon)!=g.Cell(scene.lat,scene.lon))scene.ph=null;
        scene.lat=lat;scene.lon=lon;ShowCentre();view.PickBuilding(null);
        Calculate();
    }
    void ControlsChanged(){
        if(syncing)return;
        scene.width=(int)width.Value;scene.depth=(int)depth.Value;scene.rain=(double)rain.Value;scene.capacity=(double)capacity.Value;
        scene.defaultHeight=(double)defaultH.Value;scene.crop=((Crop)crop.SelectedItem).id;scene.buildings=mapped.Checked;scene.irrigated=irrigated.Checked;
        Calculate();
    }
    void ListObjects(int selected){
        items.Items.Clear();items.Items.Add("Yeni nesne");
        for(int j=0;j<scene.objects.Count;j++)items.Items.Add((j+1)+". "+(scene.objects[j].shape=="box"?"Prizma":"Silindir"));
        items.SelectedIndex=selected+1;
    }
    void SelectObject(){
        int j=items.SelectedIndex-1;move.Enabled=remove.Enabled=apply.Enabled=j>=0;
        if(j<0)return;var o=scene.objects[j];
        objW.Value=(decimal)o.width;objD.Value=(decimal)o.depth;objH.Value=(decimal)o.height;angle.Value=(decimal)o.rotation;shape.SelectedIndex=o.shape=="box"?0:1;
    }
    void Arm(bool relocate){
        if(result==null||(!relocate&&scene.objects.Count>=100))return;
        moving=relocate;view.placing=true;view.Cursor=Cursors.Cross;tilt.Checked=false;
        status.Text="Nesnenin merkezini planda tıklayın.";
    }
    void Configure(ParcelObject o){o.shape=shape.SelectedIndex==0?"box":"cylinder";o.width=(double)objW.Value;o.depth=(double)objD.Value;o.height=(double)objH.Value;o.rotation=(double)angle.Value;}
    void PlaceAt(double east,double north){
        int j=items.SelectedIndex-1;
        if(!moving){var o=new ParcelObject();Configure(o);scene.objects.Add(o);j=scene.objects.Count-1;}
        if(j<0)return;
        scene.objects[j].east=east;scene.objects[j].north=north;ListObjects(j);Calculate();
    }
    void EditObject(){int j=items.SelectedIndex-1;if(j>=0){Configure(scene.objects[j]);ListObjects(j);Calculate();}}
    void RemoveObject(){int j=items.SelectedIndex-1;if(j>=0){scene.objects.RemoveAt(j);ListObjects(-1);Calculate();}}
    void InspectCell(int i){
        if(result==null)return;
        cellInfo.Text=result.blocked[i]?"Seçili hücre • yapı tabanı":double.IsNaN(result.et[i])?"Su, yapılaşma veya veri eksikliği. Hesap dışı.":string.Format("Kök deposu  {0}   ·   Sezon ET %{1:F1}\nIşınım {2}   ·   Sızma {3:F1} mm",double.IsNaN(result.root[i])?"olgunluk sonrası olay":result.root[i].ToString("F1")+" mm",100*result.et[i],double.IsNaN(result.light[i])?"veri eksik":"%"+(100*result.light[i]).ToString("F0"),result.water[i])+
            (double.IsNaN(result.kgDa[i])?"":string.Format("\nIşık ve su senaryosu {0:F1} kg/da",result.kgDa[i]));
    }
    async void Calculate(){
        if(running!=null)running.Cancel();
        var request=new CancellationTokenSource();running=request;var token=request.Token;
        view.placing=false;view.Cursor=Cursors.Default;place.Enabled=false;
        result=null;view.Display(null);cellInfo.Text=waterInfo.Text="";summary.Text=status.Text="Simülasyon hesaplanıyor…";
        try{
            var snapshot=Json().Deserialize<ParcelScene>(Json().Serialize(scene));
            await Task.Delay(50,token);
            var output=await Task.Run(()=>MicroModel.Run(model,buildings,snapshot,token),token);
            if(token.IsCancellationRequested||IsDisposed)return;
            result=output;view.Display(result);ShowKey();place.Enabled=true;cellInfo.Text="";
            if(pickedId!=null)view.PickBuilding(result.solids.FirstOrDefault(o=>o.sourceId==pickedId));
            summary.Text=string.Format("Olay günü {0}   ·   En yüksek olay günü kök kapasitesi {1:F1} mm\nHesap alanı {2} / {3} m². Bej alanlar hariç.",result.eventDay,result.capacity,result.planted,result.w*result.h);
            waterInfo.Text=string.Format("Olay su bütçesi (litre)\nSızan {0:F0}  •  Yüzeyde {1:F0}\nÇıkış {2:F0}  •  Hesap dışı alana {3:F0}",result.infiltrated,result.retained,result.exported,result.unresolved);
            status.Text=!buildings.HasRecords?"Bina kaydı yok. Yalnızca eklediğiniz nesneler kullanıldı.":
                !scene.buildings?"Kayıtlı binalar devre dışı.":string.Format("Yakında {0} kayıtlı bina • {1} varsayılan yükseklik",result.localBuildings,result.assumed);
        }catch(OperationCanceledException){ }
        catch(Exception ex){if(!token.IsCancellationRequested&&!IsDisposed){result=null;view.Display(null);summary.Text=waterInfo.Text=cellInfo.Text="";status.Text=ex.Message;}}
        finally{if(running==request)running=null;request.Dispose();}
    }
    void SaveScene(){
        using(var d=new SaveFileDialog{Filter=Filter,DefaultExt="agroparsel",AddExtension=true,FileName="Parsel.agroparsel"}){
            if(d.ShowDialog(this)!=DialogResult.OK)return;
            string temp=d.FileName+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{scene.Validate(model);scene.synthetic=TerrainModel.IsDemo;File.WriteAllText(temp,Json().Serialize(scene));if(File.Exists(d.FileName))File.Replace(temp,d.FileName,null);else File.Move(temp,d.FileName);}
            catch(Exception ex){MessageBox.Show(this,ex.Message);}finally{if(File.Exists(temp))File.Delete(temp);}
        }
    }
    void LoadScene(){
        using(var d=new OpenFileDialog{Filter=Filter}){
            if(d.ShowDialog(this)!=DialogResult.OK)return;
            try{if(new FileInfo(d.FileName).Length>1000000)throw new InvalidDataException("Parsel dosyası 1 MB sınırını aşıyor.");var next=Json().Deserialize<ParcelScene>(File.ReadAllText(d.FileName));if(next==null)throw new InvalidDataException("Parsel kaydı boş.");next.Validate(model);scene=next;LoadControls();Calculate();}
            catch(Exception ex){MessageBox.Show(this,ex.Message);}
        }
    }
}
}
