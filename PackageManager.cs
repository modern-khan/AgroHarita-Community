using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace AgroHarita {
public static class PackageManager {
    static readonly string[] Required={"grids.json","boundary.json","terrain.bin","worldcover2021.bin.gz","climate.bin","chemistry.bin","runoff.bin","moisture.bin","winter.bin","frost.bin","incoming.bin","acc.bin","dir.bin","DATA_SOURCES.md","NOTICE.md"};
    static readonly HashSet<string> Allowed=new HashSet<string>(Required.Concat(new[]{"region.json","MANIFEST.json"}),StringComparer.Ordinal);
    const long MaxBytes=16L*1024*1024*1024;
    public sealed class FileRecord { public long bytes;public string sha256; }
    public sealed class Manifest { public int format;public Dictionary<string,FileRecord> files; }
    static string Root{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AgroHarita","packages");}}
    static bool IsHash(string s){return s!=null&&Regex.IsMatch(s,@"\A[0-9a-fA-F]{64}\z");}
    static string Hex(byte[] b){return BitConverter.ToString(b).Replace("-","").ToLowerInvariant();}
    static string HashCopy(Stream input,Stream output,long limit,CancellationToken token){
        using(var sha=SHA256.Create()){
            var buffer=new byte[1024*1024];long total=0;int n;
            while((n=input.Read(buffer,0,buffer.Length))>0){
                token.ThrowIfCancellationRequested();total+=n;
                if(total>limit)throw new InvalidDataException("Arşiv açılmış boyut sınırını aşıyor.");
                sha.TransformBlock(buffer,0,n,buffer,0);
                if(output!=null)output.Write(buffer,0,n);
            }
            sha.TransformFinalBlock(new byte[0],0,0);return Hex(sha.Hash);
        }
    }
    public static void ExtractVerified(string zip,string target,string expected,CancellationToken token){
        if(!IsHash(expected))throw new ArgumentException("Güvenilir kaynaktan alınmış 64 karakter SHA-256 gerekli.");
        if(!Directory.Exists(target)||Directory.EnumerateFileSystemEntries(target).Any())throw new IOException("Boş geçici klasör gerekli.");
        using(var input=new FileStream(zip,FileMode.Open,FileAccess.Read,FileShare.Read)){
            if(input.Length<=0||input.Length>MaxBytes)throw new InvalidDataException("Arşiv boyutu geçersiz.");
            if(!string.Equals(HashCopy(input,null,MaxBytes,token),expected,StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Arşiv SHA-256 uyuşmuyor.");
            input.Position=0;
            using(var z=new ZipArchive(input,ZipArchiveMode.Read,true)){
                var entries=new Dictionary<string,ZipArchiveEntry>(StringComparer.Ordinal);
                long total=0;
                foreach(var e in z.Entries){
                    token.ThrowIfCancellationRequested();
                    if(!Allowed.Contains(e.FullName)||entries.ContainsKey(e.FullName)||e.Length<0||e.Length>MaxBytes-total)
                        throw new InvalidDataException("Beklenmeyen, yinelenen veya çok büyük arşiv girdisi.");
                    entries.Add(e.FullName,e);total+=e.Length;
                }
                if(Required.Any(n=>!entries.ContainsKey(n))||!entries.ContainsKey("MANIFEST.json"))
                    throw new InvalidDataException("Arşivde zorunlu dosya eksik.");
                var me=entries["MANIFEST.json"];
                if(me.Length<=0||me.Length>65536)throw new InvalidDataException("Manifest boyutu geçersiz.");
                Manifest manifest;string json;
                using(var stream=me.Open())using(var reader=new StreamReader(stream,Encoding.UTF8,true)){
                    var chars=new char[65537];int n=reader.ReadBlock(chars,0,chars.Length);
                    if(n>65536||reader.Peek()!=-1)throw new InvalidDataException("Manifest çok büyük.");
                    json=new string(chars,0,n);manifest=new JavaScriptSerializer{MaxJsonLength=65536}.Deserialize<Manifest>(json);
                }
                if(manifest==null||manifest.format!=1||manifest.files==null||manifest.files.Count!=entries.Count-1||
                    manifest.files.Keys.Any(n=>n=="MANIFEST.json"||!entries.ContainsKey(n)))
                    throw new InvalidDataException("Manifest dosya listesi uyuşmuyor.");
                foreach(var pair in manifest.files){
                    token.ThrowIfCancellationRequested();
                    var e=entries[pair.Key];var m=pair.Value;
                    if(m==null||!IsHash(m.sha256)||m.bytes<=0||m.bytes!=e.Length)
                        throw new InvalidDataException("Manifest boyut veya özet bilgisi geçersiz: "+pair.Key);
                    var path=Path.Combine(target,pair.Key);
                    using(var src=e.Open())using(var dst=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                        string actual=HashCopy(src,dst,m.bytes,token);
                        if(dst.Length!=m.bytes||!string.Equals(actual,m.sha256,StringComparison.OrdinalIgnoreCase))
                            throw new InvalidDataException("Dosya SHA-256 uyuşmuyor: "+pair.Key);
                    }
                }
                File.WriteAllText(Path.Combine(target,"MANIFEST.json"),json,Encoding.UTF8);
            }
        }
    }
    public static string Import(string zip,string expected,string root,CancellationToken token){
        Directory.CreateDirectory(root);
        string temp=Path.Combine(root,".import-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(temp);
        try{
            ExtractVerified(zip,temp,expected,token);
            var grids=DataPackage.Validate(temp,false);DataPackage.Boundary(temp);
            var g=grids["terrain"];long count=((long)g.cols+3)/4*g.rows;
            using(var input=File.OpenRead(Path.Combine(temp,"worldcover2021.bin.gz")))
            using(var gz=new GZipStream(input,CompressionMode.Decompress)){
                var buffer=new byte[1024*1024];long read=0;int n;
                while((n=gz.Read(buffer,0,buffer.Length))>0){token.ThrowIfCancellationRequested();read+=n;if(read>count)throw new InvalidDataException("Arazi örtüsü boyutu yanlış.");}
                if(read!=count)throw new InvalidDataException("Arazi örtüsü eksik.");
            }
            var region=RegionPackages.Load(temp,false);token.ThrowIfCancellationRequested();
            string dest=Path.Combine(root,region.id+"-"+Guid.NewGuid().ToString("N"));
            Directory.Move(temp,dest);return dest;
        }finally{if(Directory.Exists(temp))Directory.Delete(temp,true);}
    }
    public static string Select(IWin32Window owner){
        Directory.CreateDirectory(Root);string selected=null;
        using(var dialog=new Form{Text="AgroHarita | Veri paketi yöneticisi",Size=new Size(680,435),StartPosition=FormStartPosition.CenterScreen,MinimumSize=new Size(560,390)}){
            var list=new ListBox{Dock=DockStyle.Fill,HorizontalScrollbar=true};
            var locations=new List<string>();
            Action refresh=()=>{
                list.Items.Clear();locations.Clear();
                foreach(var dir in Directory.GetDirectories(Root).Where(d=>!Path.GetFileName(d).StartsWith(".")).OrderBy(d=>d,StringComparer.Ordinal)){
                    try{var region=RegionPackages.Load(dir,false);DataPackage.Validate(dir,false);
                        locations.Add(dir);list.Items.Add(region.name+" ("+region.id+") | "+Path.GetFileName(dir));
                    }catch(InvalidDataException){}catch(IOException){}catch(ArgumentException){}catch(InvalidOperationException){}catch(UnauthorizedAccessException){}
                }
            };
            var label=new Label{Dock=DockStyle.Top,Height=42,Text="Kurulu veri paketleri. Yeni ZIP için yayıncıdan güvenilir SHA-256 alın; yerel klasör de açılabilir. Demo verileri buraya eklenmez."};
            var footer=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=140,WrapContents=true,Padding=new Padding(5)};
            var hash=new TextBox{Width=410,MaxLength=64,AccessibleName="Güvenilir ZIP SHA256"};
            var open=new Button{Text="Seçili paketi aç",AutoSize=true};var folder=new Button{Text="Yerel klasör aç",AutoSize=true};
            var import=new Button{Text="ZIP içe aktar",AutoSize=true};var cancel=new Button{Text="Kapat / iptal",AutoSize=true};
            var status=new Label{AutoSize=true,MaximumSize=new Size(610,0)};CancellationTokenSource running=null;
            Action<string> choose=path=>{try{DataPackage.Validate(path,false);DataPackage.Boundary(path);selected=path;dialog.DialogResult=DialogResult.OK;dialog.Close();}catch(Exception ex){status.Text=ex.Message;}};
            open.Click+=(o,e)=>{if(list.SelectedIndex>=0)choose(locations[list.SelectedIndex]);};
            folder.Click+=(o,e)=>{using(var d=new FolderBrowserDialog{Description="İl paketindeki grids.json klasörünü seçin.",ShowNewFolderButton=false})if(d.ShowDialog(dialog)==DialogResult.OK)choose(d.SelectedPath);};
            import.Click+=async (o,e)=>{
                string expected=hash.Text.Trim();
                if(!IsHash(expected)){status.Text="Önce güvenilir 64 karakter SHA-256 değerini girin.";return;}
                using(var d=new OpenFileDialog{Filter="ZIP (*.zip)|*.zip"}){
                    if(d.ShowDialog(dialog)!=DialogResult.OK)return;
                    string file=d.FileName;
                    running=new CancellationTokenSource();open.Enabled=folder.Enabled=import.Enabled=false;status.Text="Bütünlük denetleniyor ve paket kuruluyor…";
                    try{string path=await Task.Run(()=>Import(file,expected,Root,running.Token));
                        refresh();status.Text="Paket kuruldu. Listeden seçin.";list.SelectedIndex=locations.IndexOf(path);
                    }catch(OperationCanceledException){status.Text="İçe aktarma iptal edildi.";}catch(Exception ex){status.Text=ex.Message;}
                    finally{running.Dispose();running=null;open.Enabled=folder.Enabled=import.Enabled=true;}
                }
            };
            cancel.Click+=(o,e)=>{if(running!=null)running.Cancel();else dialog.Close();};
            dialog.FormClosing+=(o,e)=>{if(running!=null){running.Cancel();e.Cancel=true;}};
            footer.Controls.AddRange(new Control[]{new Label{Text="ZIP SHA-256",AutoSize=true},hash,import,open,folder,cancel,status});
            dialog.Controls.Add(list);dialog.Controls.Add(footer);dialog.Controls.Add(label);refresh();
            if(owner==null)dialog.ShowDialog();else dialog.ShowDialog(owner);
        }
        return selected;
    }
    public static void SelfTest(){
        string dir=Path.Combine(Path.GetTempPath(),"agro-manager-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
        try{
            string zip=Path.Combine(dir,"fixture.zip");string target=Path.Combine(dir,"out");Directory.CreateDirectory(target);
            var bytes=Encoding.UTF8.GetBytes("fixture");
            string h;using(var sha=SHA256.Create())h=Hex(sha.ComputeHash(bytes));
            using(var file=File.Create(zip))using(var z=new ZipArchive(file,ZipArchiveMode.Create)){
                var m=new Manifest{format=1,files=new Dictionary<string,FileRecord>()};
                foreach(string name in Required){using(var s=z.CreateEntry(name).Open())s.Write(bytes,0,bytes.Length);m.files.Add(name,new FileRecord{bytes=bytes.Length,sha256=h});}
                using(var w=new StreamWriter(z.CreateEntry("MANIFEST.json").Open()))w.Write(new JavaScriptSerializer().Serialize(m));
            }
            string hash;using(var file=File.OpenRead(zip))hash=HashCopy(file,null,MaxBytes,CancellationToken.None);
            bool rejected=false;try{ExtractVerified(zip,target,new string('0',64),CancellationToken.None);}catch(InvalidDataException){rejected=true;}
            if(!rejected||Directory.GetFiles(target).Length!=0)throw new Exception("Package outer checksum");
            ExtractVerified(zip,target,hash,CancellationToken.None);
            if(File.ReadAllText(Path.Combine(target,"terrain.bin"))!="fixture")throw new Exception("Package extraction");
            Directory.Delete(target,true);Directory.CreateDirectory(target);
            // A trusted outer hash is not sufficient if the manifest and entry disagree.
            using(var file=new FileStream(zip,FileMode.Open))using(var z=new ZipArchive(file,ZipArchiveMode.Update)){
                z.GetEntry("terrain.bin").Delete();
                using(var w=z.CreateEntry("terrain.bin").Open()){var altered=Encoding.UTF8.GetBytes("altered");w.Write(altered,0,altered.Length);}
            }
            using(var file=File.OpenRead(zip))hash=HashCopy(file,null,MaxBytes,CancellationToken.None);
            rejected=false;try{ExtractVerified(zip,target,hash,CancellationToken.None);}catch(InvalidDataException){rejected=true;}
            if(!rejected)throw new Exception("Package inner checksum");
            Directory.Delete(target,true);Directory.CreateDirectory(target);
            using(var file=new FileStream(zip,FileMode.Open))using(var z=new ZipArchive(file,ZipArchiveMode.Update)){using(var w=new StreamWriter(z.CreateEntry("../outside").Open()))w.Write("bad");}
            using(var file=File.OpenRead(zip))hash=HashCopy(file,null,MaxBytes,CancellationToken.None);
            rejected=false;try{ExtractVerified(zip,target,hash,CancellationToken.None);}catch(InvalidDataException){rejected=true;}
            if(!rejected||File.Exists(Path.Combine(dir,"outside")))throw new Exception("Package traversal");
        }finally{Directory.Delete(dir,true);}
    }
}
}
