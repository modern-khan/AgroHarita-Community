using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace AgroHarita {
public static class CropPalette {
    // Colours follow the crop ID, even when the catalogue, the month or the visible winners change.
    public const int Shared=0x205266,Unsuitable=0x342334;
    static readonly Dictionary<string,int> Colours=new Dictionary<string,int>(StringComparer.Ordinal){
        {"wheat_winter",0xf2b63e},{"spinach",0x167454},{"lavender",0x9971de},{"barley",0xdc5339},
        {"triticale_winter",0x2567ba},{"table_grape",0xb63079},{"lettuce_iceberg",0x87cc44},
        {"oat_spring",0x39cfbf},{"sour_cherry",0x830f35},{"olive",0x868329},{"chickpea",0xf997ab},
        {"blackberry",0x402989},{"mulberry",0x005065},{"plum",0x701f68},{"carrot",0xf58313},
        {"maize",0xf6df29},{"sunflower",0xac6004},{"sugar_beet",0xce70b6},{"aronia",0x435395},
        {"jujube",0x9e432b},{"tomato",0xcd1821},{"pepper",0x37aa4d},{"eggplant",0x6637b4},
        {"cucumber",0x91dfad},{"fig",0xbb449d},{"apricot",0xffb079},{"apple",0xd3de6f},
        {"almond",0x875339},{"pear",0x439022},{"lentil_green",0x004e29},{"safflower",0xdc772e},
        {"onion_dry",0x778fe6},{"melon",0xf8cf8a},{"watermelon",0x079aab},{"bean_green",0x4db38b},
        {"sweet_cherry",0xf13c78},{"quince",0xc39415}
    };
    public static Color Opaque(int rgb){return Color.FromArgb(rgb|unchecked((int)0xff000000));}
    // Tinted diagonal stripe on cells with more than one leader.
    public static int Stripe(int rgb){return ((rgb&0xfcfcfc)>>2)+0xbfbfbf;}
    public static int[] Create(Crop[] crops){
        var result=new int[crops.Length];
        var used=new HashSet<int>(Colours.Values){Shared,Unsuitable,TerrainModel.WaterColour,TerrainModel.BuiltColour,
            TerrainModel.InactiveColour,TerrainModel.ExteriorColour};
        var assigned=new HashSet<int>();
        foreach(int k in Enumerable.Range(0,crops.Length).OrderBy(j=>crops[j].id,StringComparer.Ordinal)){
            string key=crops[k].id??crops[k].name_tr??"";
            int rgb;
            if(!Colours.TryGetValue(key,out rgb)||!assigned.Add(rgb)){
                // Stable colours for user-added plants, avoiding reserved and existing colours.
                uint hash=2166136261u;
                foreach(char ch in key)hash=unchecked((hash^ch)*16777619u);
                do{
                    hash=unchecked(hash*1664525u+1013904223u);
                    rgb=(int)(hash&0xffffff);
                }while(!used.Add(rgb));
            }
            result[k]=rgb;
        }
        return result;
    }
}

public sealed partial class DesktopWindow {
    readonly CheckBox cropMap=Check("Ürün renkleri",false);
    readonly TabPage colourPage=new TabPage("Renkler");
    readonly ComboBox priority=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=305,
        AccessibleName="Eşit puan durumunda rengi gösterilecek ürün"};
    readonly Panel colourBar=new Panel{Dock=DockStyle.Bottom,BackColor=Color.White,Visible=false};
    readonly Label colourReadout=new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true};
    readonly DataGridView colourGrid=ResultGrid("Görünen haritadaki renkler ve payları");
    readonly Label colourTitle=Caption("");
    int PreferredCrop{get{return priority.SelectedIndex-1;}}
    bool switchingMode;
    void AddColourControls(Panel mapPanel){
        cropMap.Name="cropMap";
        hints.SetToolTip(cropMap,"Her hücreyi en yüksek uygunluk puanına sahip bitkinin rengiyle gösterir.");
        var panel=new Panel{Dock=DockStyle.Fill,BackColor=Color.White,Padding=new Padding(10)};
        colourPage.Controls.Add(panel);
        Column(colourGrid,"Renk",57,null);Column(colourGrid,"Ürün veya alan",200,null);Column(colourGrid,"Pay %",68,"F1");
        colourGrid.Columns[2].ToolTipText="Bu rengin görünen il içi örneklerdeki yüzdesi";
        colourGrid.CellPainting+=(o,e)=>{
            if(e.RowIndex<0||e.ColumnIndex!=0)return;
            object tag=colourGrid.Rows[e.RowIndex].Cells[0].Tag;if(!(tag is int))return;
            int pair=(int)tag;
            using(var tile=new Bitmap(12,12)){
                for(int y=0;y<12;y++)for(int x=0;x<12;x++)tile.SetPixel(x,y,model.CropColour((x+y)%12<6?pair>>8:pair&255));
                using(var brush=new TextureBrush(tile))e.Graphics.FillRectangle(brush,e.CellBounds);
            }
            e.Handled=true;
        };
        colourGrid.Dock=DockStyle.Fill;panel.Controls.Add(colourGrid);
        var header=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,FlowDirection=FlowDirection.TopDown,WrapContents=false};
        colourTitle.Font=new Font(Font,FontStyle.Bold);colourTitle.ForeColor=Teal;
        header.Controls.Add(colourTitle);
        var caption=Caption("Çizgili alanlarda birden fazla bitki birinci.\nNoktalı alanlarda sıralama hassas.");
        caption.Margin=new Padding(5,1,0,3);header.Controls.Add(caption);
        priority.Items.Add("Eşit bitkileri birlikte göster");
        foreach(var c in model.crops)priority.Items.Add(c.name_tr);
        priority.SelectedIndex=0;header.Controls.Add(priority);
        priority.SelectedIndexChanged+=(o,e)=>{if(cropMap.Checked)RefreshLayer();};
        hints.SetToolTip(priority,"Eşitlikte yalnızca seçtiğiniz bitki birinciyse onun rengi gösterilir.");
        var explanation=Caption("Nokta işareti, fark 1 puandan azsa veya pH ±0,1 ve ±0,3 testlerinde üstünlük korunmazsa görünür. Pay, görünen renklerin yüzdesidir.");
        explanation.MaximumSize=new Size(360,0);header.Controls.Add(explanation);
        panel.Controls.Add(header);
        colourBar.Padding=new Padding(5,3,4,3);colourBar.Height=Font.Height*2+11;
        var button=ButtonFor("Renkler",()=>tabs.SelectedTab=colourPage);
        button.Dock=DockStyle.Left;button.AutoSize=false;button.Width=Font.Height*5;
        colourReadout.Padding=new Padding(9,0,0,0);
        colourBar.Controls.Add(colourReadout);colourBar.Controls.Add(button);
        mapPanel.Controls.Add(colourBar);
        map.MouseMove+=(o,e)=>{if(cropMap.Checked)ReadColour(e.Location);};
        map.MouseLeave+=(o,e)=>ResetColourReadout();
        // The fourth tab is attached only while this layer is selected.
        Disposed+=(o,e)=>{if(!colourPage.IsDisposed)colourPage.Dispose();};
    }
    void ChangeMode(CheckBox changed){
        if(switchingMode)return;
        switchingMode=true;
        try{
            if(changed.Checked){
                foreach(var option in new[]{imagery,frostMap,cropMap})if(option!=changed)option.Checked=false;
                if(changed==cropMap)crop.SelectedIndex=model.crops.Length;
            }
            map.showSatellite=imagery.Checked;
            if(cropMap.Checked&&!tabs.TabPages.Contains(colourPage)){
                tabs.TabPages.Add(colourPage);tabs.SelectedTab=colourPage;
            }
            if(!cropMap.Checked&&tabs.TabPages.Contains(colourPage)){
                if(tabs.SelectedTab==colourPage)tabs.SelectedIndex=0;
                tabs.TabPages.Remove(colourPage);
            }
            UpdateMapMode();
        }finally{switchingMode=false;}
        RefreshLayer();
    }
    void ResetColourReadout(){
        colourReadout.Text="Bitki adını görmek için rengin üzerine gelin.";
    }
    void ReadColour(Point p){
        var a=map.layer;
        if(renderRequest!=null||a==null||a.displayedCrop==null)return;
        int pixel=map.SampleAt(p);
        if(pixel<0){ResetColourReadout();return;}
        int k=a.displayedCrop[pixel]-1;
        if(k<0&&a.pairs[pixel]!=0){colourReadout.Text=PairName(a.pairs[pixel])+"  ·  Ortak birinci";return;}
        if(k<0&&a.winnerCounts[pixel]>1){colourReadout.Text=a.winnerCounts[pixel]+" ortak birinci · Liste için tıklayın.";return;}
        if(k>=0){
            int n=a.winnerCounts[pixel];
            colourReadout.Text=model.crops[k].name_tr+"  ·  "+TerrainModel.ClassName(a.scoreClasses[pixel])+
                (n>1?"  ·  "+n+" ortak birinci":a.fragile[pixel]!=0?"  ·  Hassas":"");return;
        }
        var c=a.image.GetPixel((pixel%a.view.cols)*(a.image.Width/a.view.cols),
            (pixel/a.view.cols)*(a.image.Height/a.view.rows));
        int rgb=c.ToArgb()&0xffffff;
        colourReadout.Text=c.A==0?"Veri eksik · altlık":
            rgb==CropPalette.Unsuitable?"Uygunsuz · tüm puanlar 35’in altında":
            rgb==TerrainModel.InactiveColour?"Bu dönemde aktif ürün yok":
            rgb==TerrainModel.WaterColour?"Kalıcı su":
            rgb==TerrainModel.BuiltColour?"Yapılaşmış alan · puanlanmaz":"Ankara il sınırı dışında";
    }
    string PairName(int pair){return model.crops[pair>>8].name_tr+" / "+model.crops[pair&255].name_tr;}
    void AddColourRow(Color colour,string name,int count,int domain){
        if(count==0)return;
        int i=colourGrid.Rows.Add(colour.IsEmpty?"Altlık":"",name,Share(100.0*count/domain));
        var cell=colourGrid.Rows[i].Cells[0];
        cell.ToolTipText=name;
        if(!colour.IsEmpty)cell.Style.SelectionBackColor=cell.Style.BackColor=colour;
    }
    void ShowColours(Layer a){
        var products=Enumerable.Range(0,model.crops.Length).Where(k=>a.byCrop[k].painted>0)
            .OrderByDescending(k=>a.byCrop[k].painted).ToArray();
        colourTitle.Text=a.domain==0?"Ankara il sınırı dışında":"İl içi örnekler   ·   Ortak %"+(100.0*a.tiedCells/a.domain).ToString("F1")+"   ·   Hassas %"+(100.0*a.fragileCells/a.domain).ToString("F1");
        colourGrid.Rows.Clear();
        AddColourRow(CropPalette.Opaque(CropPalette.Shared),"3+ ortak birinci",a.groupCells-a.pairCounts.Values.Sum(),a.domain);
        foreach(var pair in a.pairCounts.OrderByDescending(item=>item.Value)){
            AddColourRow(model.CropColour(pair.Key>>8),PairName(pair.Key),pair.Value,a.domain);
            colourGrid.Rows[colourGrid.Rows.Count-1].Cells[0].Tag=(int)pair.Key;
        }
        foreach(int k in products)AddColourRow(model.CropColour(k),model.crops[k].name_tr,a.byCrop[k].painted,a.domain);
        AddColourRow(CropPalette.Opaque(CropPalette.Unsuitable),"Uygunsuz · tümü < 35",a.classes[3],a.domain);
        AddColourRow(CropPalette.Opaque(TerrainModel.InactiveColour),"Dönem dışı",a.inactive,a.domain);
        AddColourRow(CropPalette.Opaque(TerrainModel.WaterColour),"Kalıcı su",a.lakes,a.domain);
        AddColourRow(CropPalette.Opaque(TerrainModel.BuiltColour),"Yapılaşmış alan",a.built,a.domain);
        AddColourRow(Color.Empty,"Veri eksik",a.missing,a.domain);
        colourGrid.ClearSelection();colourGrid.Visible=true;
        ResetColourReadout();
        if(map.ClientRectangle.Contains(map.PointToClient(Cursor.Position)))ReadColour(map.PointToClient(Cursor.Position));
    }
}}
