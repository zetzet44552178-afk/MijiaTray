using System;
using System.IO;
using System.Linq;
class OfflineTests{
 static void Check(bool ok,string s){if(!ok)throw new Exception(s);Console.WriteLine("OK "+s);}
 static int Main(){
 try{
  string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"test-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(path); LanStore.Folder=path;
  string mac="0123456789AB";
  var info=new System.Collections.Generic.Dictionary<string,object>{{"mac",mac},{"model","other"}};
  bool wrong=false;
  try{LanStore.Mac(info,true);}catch(InvalidOperationException){wrong=true;}
  Check(wrong&&!File.Exists(LanStore.Pin),"unknown model cannot create pin");
  info["model"]="yeelink.light.lamp22";
  Check(LanStore.Mac(info,true)==mac&&File.ReadAllText(LanStore.Pin)==LanStore.Hash(mac),"fresh installation pin");
  info["mac"]="0123456789AC";wrong=false;
  try{LanStore.Mac(info,true);}catch(InvalidOperationException){wrong=true;}
  Check(wrong&&File.ReadAllText(LanStore.Pin)==LanStore.Hash(mac),"different lamp cannot replace pin");
  var js=new System.Web.Script.Serialization.JavaScriptSerializer();
  string initial=Wizard.ConfigureTray(null,"172.17.2.41","172.17.2.8");
  var cfg=js.Deserialize<Config>(initial);
  Check(initial.Contains("Modes")&&initial.Contains("Keys")&&cfg.YeelightLan&&!cfg.Reconnect&&cfg.Modes.Count==4&&cfg.Keys.Length==5,"first launch complete settings");
  cfg.Step=12;
  var changed=js.Deserialize<Config>(Wizard.ConfigureTray(js.Serialize(cfg),"10.1.0.52","10.1.0.12"));
  Check(changed.Step==12&&changed.Host=="10.1.0.52","retain user preferences");
  Check(HomeNetwork.Broadcast("10.2.3.4")=="10.2.3.255"&&!LanStore.Allowed("172.16.0.3","172.16.1.2")&&!LanStore.Allowed("10.10.1.4","10.10.1.2")&&!LanStore.Allowed("8.8.8.8","8.8.8.9"),"local discovery only");
  int writes=0,probes=0;
  Func<object[]> state=()=>new object[]{null,false,50,4000};
  Wizard.EnsureLan(state,()=>writes++);
  Check(writes==0,"skip enable if LAN already works");
  Wizard.EnsureLan(()=>{if(++probes==1)throw new PortUnavailable();return state();},()=>writes++);
  Check(probes==2&&writes==1,"verify LAN after single enable");
  bool refusedLan=false;
  try{Wizard.EnsureLan(()=>{throw new PortUnavailable();},()=>writes++);}catch(PortUnavailable){refusedLan=true;}
  Check(refusedLan&&writes==2,"no provisioning if TCP remains closed");
  var data=Enumerable.Range(1,20).Select(i=>(byte)i).ToArray();
  LanStore.Save(mac,data);var stored=LanStore.Read();
  Check(stored.Take(20).SequenceEqual(data),"DPAPI user roundtrip");
  Check(File.ReadAllBytes(Path.Combine(path,"lamp.dpapi")).Length>26,"protected storage");
  LanStore.Configure("192.168.1.60");
  Check(!Mi.UseAccessPointToken&&Mi.LanToken("192.168.1.60",data.Take(4).ToArray()).SequenceEqual(data.Skip(4)),"saved session with expected device");
  bool refused=false;try{Mi.LanToken("192.168.1.60",new byte[4]);}catch{refused=true;}
  Check(refused,"reject different device ID");
  LanStore.Configure("10.10.1.1");Check(Mi.UseAccessPointToken,"original AP mode");
  Check(!LanStore.Allowed("192.168.1.1","192.168.1.50")&&!LanStore.Allowed("1.2.3.4","192.168.1.50")&&!LanStore.Allowed("192.168.1.50","192.168.1.50")&&LanStore.Allowed("192.168.1.66","192.168.1.50"),"router subnet restrictions");
  Check(Wizard.Valid("Мой дом","abcdefgh")&&!Wizard.Valid("  ","abcdefgh")&&!Wizard.Valid("test","short")&&!Wizard.Valid(new string('Я',17),"validpass"),"credential input validation");
  File.Delete(LanStore.Pin);File.Delete(Path.Combine(path,"lamp.dpapi"));Directory.Delete(path);
  return 0;
 }catch(Exception e){Console.WriteLine(e.GetType().Name);return 1;}
 }
}
