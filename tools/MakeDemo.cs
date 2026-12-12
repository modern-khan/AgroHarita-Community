// Deterministic format fixture. No network access or source rasters are needed.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Web.Script.Serialization;

class MakeDemo {
    const int Width=216, Height=162;
    const double West=32.655701-Width/7200.0, North=40.0776+Height/7200.0;
    static readonly string Folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"demo-data");
    static string FileName(string name){return Path.Combine(Folder,name);}
    static object Grid(int step){
        return new {synthetic=true,cols=Width/step,rows=Height/step,west=West,north=North,dx=step/3600.0,dy=step/3600.0};
    }
    static void Json(string file,object value){
        File.WriteAllText(FileName(file),new JavaScriptSerializer().Serialize(value));
    }
    static BinaryWriter Create(string name){return new BinaryWriter(File.Create(FileName(name+".bin")));}
    static void Floats(string file,int step,int bands,Func<int,int,int,double> value){
        using(var w=Create(file))
            for(int b=0;b<bands;b++)for(int y=0;y<Height/step;y++)for(int x=0;x<Width/step;x++)
                w.Write((float)value(b,x,y));
    }
    static int Cover(int x,int y){
        if(Math.Abs(x-173-9*Math.Sin(y*.06))<3)return 3;
        if(x>=130&&x<147&&y>=55&&y<66)return 2;
        return 1;
    }
    static void Landscape(){
        using(var dem=Create("terrain"))
        using(var mask=new GZipStream(File.Create(FileName("worldcover2021.bin.gz")),CompressionMode.Compress))
        using(var image=new Bitmap(Width,Height)){
            for(int y=0;y<Height;y++){
                int packed=0;
                for(int x=0;x<Width;x++){
                    double hill=Math.Sin(y*.065)+.6*Math.Cos(x*.04);
                    dem.Write((float)(1150-x*1.3+hill*27));
                    dem.Write((short)(35+Math.Abs(hill)*65));
                    dem.Write((short)(900+hill*360));
                    dem.Write((short)(54+x/10+Math.Round(5*hill)));
                    dem.Write((short)(110+y/3));
                    int land=Cover(x,y);
                    packed|=land<<((x%4)*2);
                    if(x%4==3){mask.WriteByte((byte)packed);packed=0;}
                    int shade=(int)(13*hill)+((x/18+y/15)%3)*10;
                    image.SetPixel(x,y,land==3?Color.SteelBlue:land==2?Color.Sienna:
                        Color.FromArgb(124+shade,148+shade,86+shade));
                }
            }
            for(int level=0;level<=6;level++){
                int step=1<<level;
                var dir=Directory.CreateDirectory(Path.Combine(Folder,"uydu",level.ToString()));
                using(var tile=new Bitmap(image,(Width+step-1)/step,(Height+step-1)/step))
                    tile.Save(Path.Combine(dir.FullName,"0_0.jpg"),ImageFormat.Jpeg);
            }
        }
        using(var acc=Create("acc"))
        using(var dir=Create("dir")){
            for(int y=0;y<Height/3;y++)for(int x=0;x<Width/3;x++){
                acc.Write((uint)x);
                dir.Write((byte)(x+1==Width/3?0:1));
            }
        }
        Floats("incoming",3,1,(b,x,y)=>x*8.0);
        Floats("runoff",9,1,(b,x,y)=>40+y);
        Floats("chemistry",9,3,(b,x,y)=>b==0?1.4:b==1?24:69+y);
        Directory.CreateDirectory(FileName("buildings"));
        Json("buildings/index.json",new Dictionary<string,double[]>());
    }
    static void Weather(){
        Floats("climate",18,72,(band,x,y)=>{
            double summer=-Math.Cos(band%12*Math.PI/6);
            switch(band/12){
                case 0:return 11+13*summer+.6*(x-5);
                case 1:return 45-22*summer+4*y;
                case 2:return 78+58*summer;
                case 3:return 165+95*summer;
                case 4:return 2.5;
                default:return 60-15*summer;
            }
        });
        Floats("moisture",54,36,(b,x,y)=>.24+.06*Math.Cos(b%12*Math.PI/6));
        Floats("winter",54,1,(b,x,y)=>-15+x);
        using(var frost=Create("frost")){
            for(int cell=0;cell<(Width/54)*(Height/54);cell++)
                for(var d=new DateTime(1990,1,1);d.Year<=2020;d=d.AddDays(1)){
                    double min=5-14*Math.Cos((d.DayOfYear-15)*2*Math.PI/365.25)
                        +4*Math.Sin(d.DayOfYear*.19+d.Year)+cell%4;
                    frost.Write((short)Math.Round(100*min));
                }
        }
    }
    public static int Main(){
        try{
            string marker=FileName("SYNTHETIC");
            if(Directory.Exists(Folder)&&!File.Exists(marker))
                throw new IOException("Demo klasörü başka veri içeriyor. Hedef korunuyor.");
            Directory.CreateDirectory(Folder);
            File.WriteAllText(marker,"Synthetic test data. Do not use for agricultural decisions.");
            Json("grids.json",new {terrain=Grid(1),chemistry=Grid(9),climate=Grid(18),
                runoff=Grid(9),hydro=Grid(3),frost=Grid(54),satellite=Grid(1)});
            double east=West+Width/3600.0,south=North-Height/3600.0;
            Json("boundary.json",new[]{new[]{new[]{West,North},new[]{east,North},
                new[]{east,south},new[]{West,south},new[]{West,North}}});
            Landscape();
            Weather();
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}
    }
}
