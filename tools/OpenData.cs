// Restore the province from the reviewed archives. No network, Python or API keys.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

static class OpenData {
    const int Width=11124, Rows=1284, Parts=6;
    const double North=40.78;
    const string ManifestHash="f9be7398554dd3671d5e66f016e153374d34f6f4375729b76f625ab02f627eae";
    static string Digest(Stream stream){
        using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
    }
    static void Require(bool ok,string detail){
        if(!ok)throw new InvalidDataException("Invalid Ankara data: "+detail);
    }
    static byte[] Read(ZipArchive z,string name,int length){
        var part=z.GetEntry(name);
        Require(part!=null&&part.Length==length,name);
        using(var r=new BinaryReader(part.Open())){
            var bytes=r.ReadBytes(length);
            Require(bytes.Length==length,name);
            return bytes;
        }
    }
    [StructLayout(LayoutKind.Sequential,Pack=1)]
    struct Sample { public float height; public short slope,aspect,ph,soc; }

    static float[] Heights(ZipArchive z){
        int stride=Width+2,n=stride*(Rows+2);
        byte[] raw=Read(z,"height.delta",4*n);
        int[] bits=new int[n];
        for(int row=0;row<Rows+2;row++){
            int v=0;
            for(int i=row*stride,end=i+stride;i<end;i++){
                int d=raw[i]|raw[n+i]<<8|raw[n*2+i]<<16|raw[n*3+i]<<24;
                bits[i]=v=unchecked(v+d);
            }
        }
        float[] heights=new float[n];
        Buffer.BlockCopy(bits,0,heights,0,4*n);
        return heights;
    }
    static short[] Soil(ZipArchive z,string field){
        short[] values=new short[Width*Rows];
        Buffer.BlockCopy(Read(z,field+".i16",2*values.Length),0,values,0,2*values.Length);
        return values;
    }
    // Each stripe carries a one-cell halo, so derivatives span the stripe seams.
    static unsafe void Terrain(ZipArchive archive,int stripe,Stream output){
        Require(archive.Entries.Count==4&&archive.GetEntry("CREDITS.md")!=null,"stripe entries");
        float[] z=Heights(archive);
        short[] ph=Soil(archive,"ph"),soc=Soil(archive,"soc");
        byte[] block=new byte[Width*Rows*sizeof(Sample)];
        const int stride=Width+2;
        const double e=0.0066943799901413165, rad=Math.PI/180, metres=6378137*rad/3600;
        Parallel.For(0,Rows,y=>{
            double lat=(North-(stripe*Rows+y)/3600.0)*rad;
            double f=1-e*Math.Sin(lat)*Math.Sin(lat);
            double sx=2*metres*Math.Cos(lat)/Math.Sqrt(f),sy=2*metres*(1-e)/Math.Pow(f,1.5);
            fixed(byte* ptr=block){
                Sample* cells=(Sample*)ptr;
                int i=y*Width,j=(y+1)*stride+1;
                for(int x=0;x<Width;x++,i++,j++){
                    double east=(z[j+1]-z[j-1])/sx, north=(z[j-stride]-z[j+stride])/sy;
                    double grad=Math.Sqrt(east*east+north*north);
                    cells[i].height=z[j];
                    cells[i].slope=(short)Math.Round(Math.Atan(grad)*10/rad);
                    cells[i].aspect=grad==0?(short)-32768:(short)((int)Math.Round((Math.Atan2(-east,-north)/rad+360)*10)%3600);
                    cells[i].ph=ph[i];cells[i].soc=soc[i];
                }
            }
        });
        output.Write(block,0,block.Length);
    }
    static void Extract(ZipArchive archive,string folder,bool buildings){
        Directory.CreateDirectory(folder);
        string pattern=buildings?@"\A(CREDITS\.md|CDLA-Permissive-2\.0\.txt|index\.json|[0-3]{9}_[0-9]{3}_[0-9]{3}\.bin)\z":
            @"\A(CREDITS\.md|(region|boundary|grids)\.json|worldcover2021\.bin\.gz|(acc|dir|incoming|winter|moisture|climate|chemistry|runoff|frost)\.bin)\z";
        foreach(var entry in archive.Entries){
            Require(Regex.IsMatch(entry.FullName,pattern)&&entry.Length>0&&entry.Length<64000000,entry.FullName);
            string path=Path.Combine(folder,entry.FullName);
            if(entry.FullName=="CREDITS.md"&&File.Exists(path)){
                using(var old=File.OpenRead(path))
                using(var current=entry.Open())Require(Digest(old)==Digest(current),"attribution");
                continue;
            }
            using(var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write))
            using(var input=entry.Open())input.CopyTo(file);
        }
    }
    static void Install(string source,string dest,bool cache){
        string manifest=Path.Combine(source,"SHA256SUMS.txt");
        using(var s=File.OpenRead(manifest))Require(Digest(s)==ManifestHash,"SHA256SUMS.txt");
        var files=new Dictionary<string,string>();
        foreach(var line in File.ReadAllLines(manifest)){
            Require(Regex.IsMatch(line,@"\A[0-9a-f]{64}  (ankara|footprints|terrain-[0-5]|water|weather)\.zip\z"),"archive name");
            files.Add(line.Substring(66),line.Substring(0,64));
        }
        Require(files.Count==10,"archive count");
        string receipt=dest+"-verified.txt";
        if(cache&&Directory.Exists(dest)&&File.Exists(receipt)&&File.ReadAllText(receipt)==ManifestHash&&
           new FileInfo(Path.Combine(dest,"terrain.bin")).Length==12L*Width*Rows*Parts){
            Console.WriteLine("OK - cached Ankara data");
            return;
        }
        if(Directory.Exists(dest))throw new IOException("Choose an empty destination. Existing data preserved: "+dest);
        string stage=dest+".stage-"+Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(stage);
        try{
            using(var terrain=new FileStream(Path.Combine(stage,"terrain.bin"),FileMode.CreateNew,FileAccess.Write)){
                string[] order={"ankara.zip","footprints.zip","water.zip","weather.zip",
                    "terrain-0.zip","terrain-1.zip","terrain-2.zip","terrain-3.zip","terrain-4.zip","terrain-5.zip"};
                foreach(var name in order){
                    using(var stream=File.OpenRead(Path.Combine(source,name))){
                        Require(Digest(stream)==files[name],"SHA-256 "+name);
                        stream.Position=0;
                        using(var z=new ZipArchive(stream,ZipArchiveMode.Read)){
                            if(name.StartsWith("terrain-"))Terrain(z,name[8]-'0',terrain);
                            else if(name=="footprints.zip")Extract(z,Path.Combine(stage,"buildings"),true);
                            else Extract(z,stage,false);
                        }
                    }
                    Console.WriteLine("OK - "+name);
                }
            }
            Directory.Move(stage,dest);
            if(cache)File.WriteAllText(receipt,ManifestHash);
        }finally{if(Directory.Exists(stage))Directory.Delete(stage,true);}
    }
    static int Main(string[] args){
        try{
            Install(Path.GetFullPath(args[0]),Path.GetFullPath(args[1]),args.Length==3&&args[2]=="--cache");
            return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex.Message);return 1;}
    }
}
