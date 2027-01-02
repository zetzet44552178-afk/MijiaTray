using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
using System.Collections.Generic;

internal static class LanStore {
 internal static string Folder=AppDomain.CurrentDomain.BaseDirectory;
 static string Vault {get{return Path.Combine(Folder,"lamp.dpapi");}}
 internal static DateTime SavedAt {get{return File.GetLastWriteTimeUtc(Vault);}}
 internal static string Pin {get{return Path.Combine(Folder,"lamp.sha256");}}
 internal static string Hash(string mac){
    using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(System.Text.Encoding.ASCII.GetBytes(mac)));
 }
 internal static string Mac(Dictionary<string,object> d,bool firstUse=false){
    if((string)d["model"]!="yeelink.light.lamp22")throw new InvalidOperationException();
    var mac=d["mac"].ToString().Replace(":","").Replace("-","").ToUpperInvariant();
    if(mac.Length!=12||!mac.All(Uri.IsHexDigit))throw new InvalidOperationException();
    if(firstUse&&!File.Exists(Pin)&&!File.Exists(Vault)){
       using(var f=new StreamWriter(new FileStream(Pin,FileMode.CreateNew,FileAccess.Write)))f.Write(Hash(mac));
    }
    if(!File.Exists(Pin)||File.ReadAllText(Pin).Trim()!=Hash(mac))throw new InvalidOperationException();
    return mac;
 }
 internal static byte[] Read(){
    var data=ProtectedData.Unprotect(File.ReadAllBytes(Vault),null,DataProtectionScope.CurrentUser);
    if(data.Length!=26||Hash(BitConverter.ToString(data,20,6).Replace("-",""))!=File.ReadAllText(Pin).Trim())throw new InvalidOperationException();
    return data;
 }
 internal static void Save(string mac,byte[] session){
    if(session.Length!=20||Hash(mac)!=File.ReadAllText(Pin).Trim())throw new InvalidOperationException();
    var data=session.Concat(Enumerable.Range(0,6).Select(i=>Convert.ToByte(mac.Substring(i*2,2),16))).ToArray();
    var store=ProtectedData.Protect(data,null,DataProtectionScope.CurrentUser);
    File.WriteAllBytes(Vault+".new",store);
    if(File.Exists(Vault))File.Replace(Vault+".new",Vault,null);else File.Move(Vault+".new",Vault);
    if(!Read().SequenceEqual(data))throw new InvalidOperationException();
 }
 internal static void Configure(string host){
    Mi.UseAccessPointToken=host=="10.10.1.1";
    if(!Mi.UseAccessPointToken)Mi.LanToken=(h,id)=>{
        var data=Read();
        if(!id.SequenceEqual(data.Take(4)))throw new Exception("IP принадлежит другому устройству");
        return data.Skip(4).Take(16).ToArray();
    };
 }
 internal static bool Allowed(string host,string local){
    return HomeNetwork.Allowed(host,local)&&!host.EndsWith(".1");
 }
 internal static string Ethernet(){return HomeNetwork.Source();}
 [DllImport("iphlpapi.dll")] static extern int GetIpNetTable(IntPtr table,ref int length,bool sort);
 internal static string CachedAddress(string expected=null,string exclude=null){
    var mac=Read().Skip(20).ToArray();int len=0;
    GetIpNetTable(IntPtr.Zero,ref len,false);
    if(len<4||len>4000000)return "";
    IntPtr p=Marshal.AllocHGlobal(len);
    try{
       if(GetIpNetTable(p,ref len,false)!=0)return "";
       int count=Marshal.ReadInt32(p);
       for(int i=0;i<count && i<(len-4)/24;i++){
          IntPtr row=IntPtr.Add(p,4+i*24);
          if(Marshal.ReadInt32(row,4)!=6||Marshal.ReadInt32(row,20)<3)continue;
          var b=new byte[6];Marshal.Copy(IntPtr.Add(row,8),b,0,6);
          if(!mac.SequenceEqual(b))continue;
          byte[] a=new byte[4];Marshal.Copy(IntPtr.Add(row,16),a,0,4);
          string host=new IPAddress(a).ToString();
          if(host!=exclude&&(expected==null||expected==host)&&Allowed(host,Ethernet()))return host;
       }
       return "";
    }finally{Marshal.FreeHGlobal(p);}
 }
}
