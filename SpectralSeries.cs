using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace AgroHarita {
public sealed class SpectralObservation {
    public DateTime date;public double ndvi,ndmi,savi;public int scl;public bool valid;
}
public static class SpectralSeries {
    public static bool Clear(int scl){return scl==4||scl==5||scl==6;}
    public static double Index(double a,double b){
        return a>=0&&a<=1&&b>=0&&b<=1&&a+b>1e-9?(a-b)/(a+b):double.NaN;
    }
    public static SpectralObservation Calculate(DateTime date,double red,double nir,double swir,int scl){
        var o=new SpectralObservation{date=date,scl=scl,ndvi=double.NaN,ndmi=double.NaN,savi=double.NaN};
        if(!Clear(scl))return o;
        o.ndvi=Index(nir,red);o.ndmi=Index(nir,swir);
        if(!double.IsNaN(o.ndvi))o.savi=1.5*(nir-red)/(nir+red+.5);
        o.valid=!double.IsNaN(o.ndvi)&&!double.IsNaN(o.ndmi);return o;
    }
    public static SpectralObservation[] Load(string path,double lat,double lon){
        var rows=new List<SpectralObservation>();var dates=new HashSet<DateTime>();
        using(var reader=new StreamReader(path)){
            if(reader.ReadLine()!="date,lat,lon,b04,b08,b11,scl")throw new InvalidDataException("Sentinel CSV başlığı geçersiz.");
            string line;int n=0;
            while((line=reader.ReadLine())!=null){
                if(string.IsNullOrWhiteSpace(line))continue;
                if(++n>10000)throw new InvalidDataException("Sentinel zaman serisi çok uzun.");
                var a=line.Split(',');DateTime date;int scl;
                if(a.Length!=7||!DateTime.TryParseExact(a[0],"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out date)||
                    !int.TryParse(a[6],NumberStyles.Integer,CultureInfo.InvariantCulture,out scl)||scl<0||scl>11||!dates.Add(date))
                    throw new InvalidDataException("Sentinel tarih / SCL veya tekrarlanan tarih: "+n);
                double y=ScientificScenarios.Number(a[1]),x=ScientificScenarios.Number(a[2]);
                if(!(Math.Abs(y)<=90&&Math.Abs(x)<=180))throw new InvalidDataException("Sentinel koordinatı geçersiz.");
                double dx=(x-lon)*111320*Math.Cos(lat*Math.PI/180),dy=(y-lat)*111100;
                if(Math.Sqrt(dx*dx+dy*dy)>35)throw new InvalidDataException("Sentinel örneği seçili hücrenin merkezinden 35 m uzakta.");
                // Blank values represent nodata, not zero reflectance.
                Func<string,double> read=v=>string.IsNullOrWhiteSpace(v)?double.NaN:ScientificScenarios.Number(v);
                rows.Add(Calculate(date,read(a[3]),read(a[4]),read(a[5]),scl));
            }
        }
        if(rows.Count==0)throw new InvalidDataException("Sentinel serisi boş.");
        return rows.OrderBy(x=>x.date).ToArray();
    }
    public static void SelfTest(){
        var r=Calculate(new DateTime(2025,6,1),.2,.6,.3,4);
        if(!r.valid||Math.Abs(r.ndvi-.5)>1e-9||Math.Abs(r.ndmi-1.0/3)>1e-9||Math.Abs(r.savi-6.0/13)>1e-9)
            throw new Exception("Sentinel index formula");
        if(Calculate(r.date,.2,.6,.3,9).valid||!double.IsNaN(Index(0,0)))throw new Exception("Sentinel mask");
        string path=Path.GetTempFileName();
        try{
            File.WriteAllText(path,"date,lat,lon,b04,b08,b11,scl\n2025-06-01,40,32,0.2,0.6,0.3,4\n2025-06-02,40,32,,,,9\n");
            var list=Load(path,40,32);if(list.Length!=2||!list[0].valid||list[1].valid)throw new Exception("Sentinel CSV");
            bool rejected=false;try{Load(path,41,32);}catch(InvalidDataException){rejected=true;}
            if(!rejected)throw new Exception("Sentinel coordinate guard");
        }finally{File.Delete(path);}
    }
}
public sealed partial class DesktopWindow {
    void AddSpectralTab(TabControl pages,int i){
        var page=new TabPage("Sentinel-2 indeksleri");pages.TabPages.Add(page);
        var panel=ScrollPage(page);
        panel.Controls.Add(Caption(string.Format(CultureInfo.InvariantCulture,
            "Hücre merkezi: {0:F7}, {1:F7}. Sentinel-2 L2A yüzey yansıtımı CSV. B04/B08/B11, SCL 4/5/6 dışı maskelenir.",model.Lat(i),model.Lon(i))));
        panel.Controls.Add(Caption("NDVI: yeşillik; NDMI: su içeriği göstergesi; SAVI: toprak etkisi azaltılmış indeks. Hastalık, hasat veya doğrudan toprak nemi ölçümü değildir."));
        var status=Caption("");panel.Controls.Add(status);
        var grid=ResultGrid("Spektral zaman serisi");
        Column(grid,"Tarih",95,null);Column(grid,"SCL",45,"0");Column(grid,"NDVI",70,"F3");Column(grid,"NDMI",70,"F3");Column(grid,"SAVI",70,"F3");
        grid.Width=600;grid.Height=300;panel.Controls.Add(grid);
        var load=ButtonFor("Sentinel CSV aç",()=>{
            using(var d=new OpenFileDialog{Filter="CSV (*.csv)|*.csv"}){
                if(d.ShowDialog(this)!=DialogResult.OK)return;
                grid.Rows.Clear();
                try{
                    var rows=SpectralSeries.Load(d.FileName,model.Lat(i),model.Lon(i));
                    foreach(var r in rows)grid.Rows.Add(r.date.ToString("yyyy-MM-dd"),r.scl,r.valid?(object)r.ndvi:null,r.valid?(object)r.ndmi:null,r.valid?(object)r.savi:null);
                    status.Text=string.Format("{0}/{1} geçerli sahne. Bulut, gölge, kar ve eksik bantlar boş gösterilir.",rows.Count(r=>r.valid),rows.Length);
                }catch(Exception ex){status.Text=ex.Message;}
            }
        });panel.Controls.Add(load);
        panel.Controls.Add(Caption("Hazırlama aracı: tools/sentinel_indices.py. Tek nokta zaman serisi ve isteğe bağlı coğrafi NDVI/NDMI/SAVI rasterları üretir. Harita puanı değişmez."));
    }
}
}
