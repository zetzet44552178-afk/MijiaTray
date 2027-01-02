using System;
using System.IO;
using System.Linq;
using System.Collections;
class OfflineTests{
 static void TestGuard(){
  bool on=true,flow=false,vanish=false,refuse=false,missing=false,deny=false;
  int stops=0,offs=0,reads=0;
  Func<string,object[],ArrayList> request=(method,args)=>{
    if(method=="get_prop"&&args.Length==4&&Equals(args[3],"flowing")){
      reads++;
      if(vanish&&reads==2)flow=false;
      return new ArrayList{on?"on":"off","100","2700",missing?"":flow?"1":"0"};
    }
    if(method=="stop_cf"&&args.Length==0){stops++;if(deny)throw new InvalidDataException();if(!refuse)flow=false;}
    else if(method=="set_power"&&args.Length==3&&Equals(args[0],"off")&&Equals(args[1],"sudden")&&Equals(args[2],0)){
      offs++;on=false;flow=false;
    }else throw new Exception("unexpected write");
    return new ArrayList{"ok"};
  };
  var a=Yeelight.Guard(request,true,()=>true);
  Check((bool)a[1]&&a[0]==null&&stops+offs==0,"steady manual on preserved");
  flow=true;missing=true;Yeelight.Guard(request,true,()=>true);
  Check(stops+offs==0,"unknown flow flag never writes");missing=false;
  vanish=true;reads=0;Yeelight.Guard(request,true,()=>true);
  Check(stops+offs==0&&reads==2,"finished effect left alone");vanish=false;
  flow=true;bool blocked=false;
  try{Yeelight.Guard(request,true,()=>false);}catch(OperationCanceledException){blocked=true;}
  Check(blocked&&stops+offs==0,"stale lamp cannot trigger writes");
  a=Yeelight.Guard(request,true,()=>true);
  Check(Equals(a[0],true)&&!(bool)a[1]&&!flow&&stops==1&&offs==1,"unexpected flow stopped and previous off restored");
  Yeelight.Guard(request,true,()=>true);
  Check(stops==1&&offs==1,"no repeated writes");
  flow=on=true;a=Yeelight.Guard(request,false,()=>true);
  Check(Equals(a[0],true)&&(bool)a[1]&&!flow&&stops==2&&offs==1,"previously on remains steady");
  flow=refuse=true;bool rejected=false;
  try{Yeelight.Guard(request,false,()=>true);}catch(Exception){rejected=true;}
  Check(rejected&&stops==3&&offs==1,"never trust an unconfirmed stop");
  deny=true;int checks=0;blocked=false;
  try{Yeelight.Guard(request,true,()=>++checks==1);}catch(OperationCanceledException){blocked=true;}
  Check(blocked&&offs==1&&flow,"cancel before fallback if device changed");
  a=Yeelight.Guard(request,true,()=>true);
  Check(offs==2&&!flow&&!(bool)a[1],"rejected stop falls back to confirmed off for previously dark lamp");
  Check(Yeelight.QuickProbe(1,false,true)&&Yeelight.QuickProbe(2,false,true),"fast first two timeout retries");
  Check(!Yeelight.QuickProbe(3,false,true)&&!Yeelight.QuickProbe(1,true,true)&&!Yeelight.QuickProbe(1,false,false),"resume discovery after bounded retries, port refusal or cold start");
 }
 static void Check(bool ok,string s){if(!ok)throw new Exception(s);Console.WriteLine("OK "+s);}
 static int Main(){
 try{
  TestGuard();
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
  Check(js.Deserialize<Config>("{\"YeelightLan\":true}").StopFlows,"existing settings enable guard");
  Check(!js.Deserialize<Config>("{\"StopFlows\":false}").StopFlows,"guard can be disabled");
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
  Check(Yeelight.PreviousPower()==null,"no startup assumption");
  Yeelight.RememberPower(false);
  Check(Yeelight.PreviousPower()==false,"prior off survives restart");
  Yeelight.RememberPower(true);
  Check(Yeelight.PreviousPower()==true,"prior steady on survives restart");
  File.SetLastWriteTimeUtc(Path.Combine(path,"lamp.dpapi"),DateTime.UtcNow.AddMinutes(-5));
  Check(Yeelight.PreviousPower()==null,"re-pair invalidates old guard state");
  File.Delete(Path.Combine(path,"flow-state.txt"));
  Check(stored.Take(20).SequenceEqual(data),"DPAPI user roundtrip");
  byte[] hello=new byte[32];hello[0]=33;hello[1]=49;hello[3]=32;
  Array.Copy(data,0,hello,8,4);
  Check(RouterStatus.Matches(hello,data.Take(4).ToArray()),"match paired discovery reply");
  int queries=0;
  Func<string,string> probe=ip=>{queries++;return ip=="192.168.1.25"?ip:"";};
  Check(RouterStatus.FindPairedAddress("192.168.1.5","192.168.1.10",()=>"192.168.1.25",probe)=="192.168.1.25"&&queries==2,"stale DHCP address falls back to confirmed second matching address");
  Check(RouterStatus.FindPairedAddress("192.168.1.5","192.168.1.25",()=>{throw new Exception();},probe)=="192.168.1.25"&&queries==3,"no second lookup on first success");
  Check(RouterStatus.FindPairedAddress("192.168.1.5","192.168.1.10",()=>"10.0.0.2",probe)==""&&queries==4,"no probe outside local subnet");
  Check(RouterStatus.FindPairedAddress("192.168.1.5","192.168.1.10",()=>"192.168.1.10",probe)==""&&queries==5,"never query the stale address twice");
  Check(RouterStatus.FindPairedAddress("192.168.1.5","192.168.1.10",()=>"192.168.1.25",ip=>"192.168.1.50")=="","reject unsolicited address");
  hello[8]^=1;
  Check(!RouterStatus.Matches(hello,data.Take(4).ToArray()),"discard foreign discovery");
  hello[8]^=1;hello[2]=1;
  Check(!RouterStatus.Matches(hello,data.Take(4).ToArray()),"ignore malformed discovery length");
  Check(RouterStatus.ParseLocalToken(BitConverter.ToString(data,4,16).Replace("-","")).SequenceEqual(data.Skip(4)),"manual token parsed");
  Check(RouterStatus.CheckBackup("invalid")==1&&LanStore.Read().SequenceEqual(stored),"reject invalid input without changing pairing");
  Check(File.ReadAllBytes(Path.Combine(path,"lamp.dpapi")).Length>26,"protected storage");
  LanStore.Configure("192.168.1.60");
  Check(!Mi.UseAccessPointToken&&Mi.LanToken("192.168.1.60",data.Take(4).ToArray()).SequenceEqual(data.Skip(4)),"saved session with expected device");
  Check(Wizard.MatchesPair(LanStore.Read(),data),"repair matching lamp");
  var other=(byte[])data.Clone();other[1]^=1;
  Check(!Wizard.MatchesPair(LanStore.Read(),other)&&!Wizard.MatchesPair(null,data)&&!Wizard.MatchesPair(LanStore.Read(),new byte[4]),"reject unrelated or incomplete repair pair");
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
