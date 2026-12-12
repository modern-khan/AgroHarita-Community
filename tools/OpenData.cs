// Extract the reviewed cutout from a source checkout. Never copy a local data directory.
using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

static class OpenData {
    static string Digest(Stream stream){
        using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
    }
    static void Install(string source,string dest,string name,string expected,bool buildings){
        if(!Regex.IsMatch(expected,@"\A[a-f0-9]{64}  "+Regex.Escape(name)+@"\z"))
            throw new InvalidDataException("Invalid open data manifest.");
        using(var stream=File.OpenRead(Path.Combine(source,name))){
            if(Digest(stream)!=expected.Substring(0,64))throw new InvalidDataException("SHA-256 mismatch for "+name);
            stream.Position=0;
            using(var archive=new ZipArchive(stream,ZipArchiveMode.Read)){
                Directory.CreateDirectory(dest);
                if(archive.Entries.Count!=(buildings?77:15))throw new InvalidDataException("Unexpected file count.");
                foreach(var entry in archive.Entries){
                    string pattern=buildings?@"\A(CREDITS\.md|CDLA-Permissive-2\.0\.txt|index\.json|[0-3]{9}_[0-9]{3}_[0-9]{3}\.bin)\z":
                        @"\A(CREDITS\.md|(region|boundary|grids)\.json|worldcover2021\.bin\.gz|(acc|dir|incoming|winter|moisture|climate|terrain|chemistry|runoff|frost)\.bin)\z";
                    if(!Regex.IsMatch(entry.FullName,pattern)||entry.Length<1||entry.Length>64000000)
                        throw new InvalidDataException("Invalid open data entry.");
                    string file=Path.Combine(dest,entry.FullName);
                    if(File.Exists(file)){
                        using(var local=File.OpenRead(file))
                        using(var original=entry.Open()){
                            if(local.Length!=entry.Length||Digest(local)!=Digest(original))
                                throw new IOException("Existing data differs. Choose an empty directory: "+dest);
                        }
                    }else using(var output=new FileStream(file,FileMode.CreateNew,FileAccess.Write))
                        using(var original=entry.Open())original.CopyTo(output);
                }
            }
        }
    }
    static int Main(string[] args){
        try{
            string source=Path.GetFullPath(args[0]),dest=Path.GetFullPath(args[1]);
            string[] lines=File.ReadAllLines(Path.Combine(source,"SHA256SUMS.txt"));
            if(lines.Length!=2)throw new InvalidDataException("Expected two open data archives.");
            Install(source,dest,"dagyaka.zip",lines[0],false);
            Install(source,Path.Combine(dest,"buildings"),"buildings.zip",lines[1],true);
            Console.WriteLine("OK - Dagyaka (SHA-256 verified)");
            return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex.Message);return 1;}
    }
}
