using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
static class Updater{
 internal static bool Swap(string file,string incoming,Func<bool> start,Action restore){
   var backup=file+"."+Guid.NewGuid().ToString("N")+".previous";
   File.Replace(incoming,file,backup);
   try{if(start())return true;}catch{}
   File.Replace(backup,file,incoming);
   restore();return false;
 }
 internal static async Task<int> Run(Func<string,Task<string>> send){
   string dir=Directory.GetParent(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory))!.FullName;
   var exe=Path.Combine(dir,"MijiaTray.exe");
   Version Read(string f)=>Version.Parse(FileVersionInfo.GetVersionInfo(f).FileVersion!);
   Process Launch()=>Process.Start(new ProcessStartInfo(exe){WorkingDirectory=dir,UseShellExecute=false})!;
   try{
     var current=Read(exe);
     using var http=new HttpClient{MaxResponseContentBufferSize=64000000};
     http.DefaultRequestHeaders.UserAgent.ParseAdd("MijiaTray/2");
     using var doc=JsonDocument.Parse(await http.GetStringAsync("https://api.github.com/repos/zetzet44552178-afk/MijiaTray/releases/latest"));
     var r=doc.RootElement;
     var latest=Version.Parse(r.GetProperty("tag_name").GetString()!.TrimStart('v'));
     var release=new Version(latest.Major,latest.Minor,Math.Max(0,latest.Build),Math.Max(0,latest.Revision));
     if(release<=current){Console.WriteLine("No newer release. Installed: "+current);return 0;}
     var asset=r.GetProperty("assets").EnumerateArray().Single(x=>x.GetProperty("name").GetString()=="MijiaTray-win-x64.zip");
     var uri=asset.GetProperty("browser_download_url").GetString()!;
     if(!uri.StartsWith("https://github.com/zetzet44552178-afk/MijiaTray/releases/download/",StringComparison.Ordinal))return 2;
     var bytes=await http.GetByteArrayAsync(uri);
     var sha=Convert.ToHexString(SHA256.HashData(bytes));
     if(!string.Equals("sha256:"+sha,asset.GetProperty("digest").GetString(),StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
     using var zip=new ZipArchive(new MemoryStream(bytes));
     var entry=zip.Entries.Single(x=>x.FullName=="MijiaTray.exe");
     if(entry.Length>32000000)return 2;
     Console.WriteLine($"Install MijiaTray.exe {release} from GitHub? SHA256 {sha} [y/N]");
     if(Console.ReadLine()?.ToLowerInvariant()!="y")return 1;
     string incoming=exe+"."+Guid.NewGuid().ToString("N")+".exe";
     entry.ExtractToFile(incoming);
     if(Read(incoming)!=release)throw new InvalidDataException();
     var old=Process.GetProcessesByName("MijiaTray").Single(p=>string.Equals(p.MainModule?.FileName,exe,StringComparison.OrdinalIgnoreCase));
     if(await send("prepare-update")!="ready"||!old.WaitForExit(15000))return 3;
     bool ok;
     try{
       ok=Swap(exe,incoming,()=>{
         var child=Launch();if(child.WaitForExit(7000))return false;
         try{if(send("status").GetAwaiter().GetResult().StartsWith('{'))return true;}catch{}
         if(!child.HasExited){child.Kill();child.WaitForExit();}
         return false;
       },()=>Launch());
     }catch{Launch();throw;}
     Console.WriteLine(ok?"Updated":"Restored previous application");return ok?0:4;
   }catch(Exception e){Console.WriteLine("Update unavailable: "+e.Message);return 1;}
 }
}
