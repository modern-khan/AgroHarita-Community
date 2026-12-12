using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;

namespace AgroHarita {
public sealed class Satellite : IDisposable {
    readonly WeatherGrid geo,terrain;
    readonly Dictionary<string,Image> images=new Dictionary<string,Image>();
    readonly Queue<string> order=new Queue<string>();
    readonly GraphicsPath boundary;
    public static Bitmap ReadTile(string path){
        if(!File.Exists(path))return null;
        try{
            var image=new Bitmap(path);
            if(image.Width<=512&&image.Height<=512)return image;
            image.Dispose();
        }catch(ArgumentException){}
        catch(IOException){}
        catch(UnauthorizedAccessException){}
        catch(OutOfMemoryException){} // GDI+ also uses this for corrupt JPEG data.
        return null;
    }
    public Satellite(TerrainModel m){m.grids.TryGetValue("satellite",out geo);terrain=m.grids["terrain"];boundary=m.MapBoundary();}
    Image Fetch(string path){
        Image img;
        if(images.TryGetValue(path,out img))return img;
        img=ReadTile(path);
        images[path]=img;order.Enqueue(path);
        if(order.Count>36){var old=order.Dequeue();if(images[old]!=null)images[old].Dispose();images.Remove(old);}
        return img;
    }
    public void Draw(Graphics g,RectangleF frame,Viewport v){
        if(geo==null)return;
        var state=g.Save();
        try{
            float sx=(float)(frame.Width/v.width),sy=(float)(frame.Height/v.height);
            using(var outline=(GraphicsPath)boundary.Clone())
            using(var matrix=new Matrix(sx,0,0,sy,frame.Left-(float)v.x*sx,frame.Top-(float)v.y*sy)){
                outline.Transform(matrix);g.SetClip(outline,CombineMode.Intersect);
            }
            DrawTiles(g,frame,v);
        }finally{g.Restore(state);}
    }
    void DrawTiles(Graphics g,RectangleF frame,Viewport v){
        double x0=(terrain.west+v.x*terrain.cols*terrain.dx-geo.west)/geo.dx;
        double y0=(geo.north-terrain.north+v.y*terrain.rows*terrain.dy)/geo.dy;
        double width=v.width*terrain.cols*terrain.dx/geo.dx,height=v.height*terrain.rows*terrain.dy/geo.dy;
        int level=(int)TerrainModel.Clamp(Math.Floor(Math.Log(Math.Max(1,Math.Min(width/frame.Width,height/frame.Height)),2)),0,6);
        int step=1<<level,span=512*step;
        int endY=Math.Min((geo.rows-1)/span,(int)Math.Floor((y0+height)/span));
        int endX=Math.Min((geo.cols-1)/span,(int)Math.Floor((x0+width)/span));
        for(int y=Math.Max(0,(int)Math.Floor(y0/span));y<=endY;y++)
        for(int x=Math.Max(0,(int)Math.Floor(x0/span));x<=endX;x++){
            // Fall back to the matching part of a coarser tile, never a neighbouring area.
            Image img=null;int scale=1;
            for(int parent=level;parent<=6;parent++){
                scale=1<<(parent-level);
                img=Fetch(Path.Combine(TerrainModel.Data,"uydu",parent.ToString(),(x/scale)+"_"+(y/scale)+".jpg"));
                if(img!=null)break;
            }
            if(img==null)continue;
            int size=512/scale,srcX=(x%scale)*size,srcY=(y%scale)*size;
            int srcW=Math.Min(size,img.Width-srcX),srcH=Math.Min(size,img.Height-srcY);
            if(srcW<=0||srcH<=0)continue;
            float l=(float)(frame.X+(x*span-x0)*frame.Width/width),t=(float)(frame.Y+(y*span-y0)*frame.Height/height);
            var bounds=new RectangleF(l,t,(float)(srcW*scale*step*frame.Width/width),(float)(srcH*scale*step*frame.Height/height));
            g.DrawImage(img,bounds,new RectangleF(srcX,srcY,srcW,srcH),GraphicsUnit.Pixel);
        }
    }
    public void Dispose(){boundary.Dispose();foreach(var img in images.Values)if(img!=null)img.Dispose();images.Clear();order.Clear();}
}}
