using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

// No real network, device I/O, hotkey registration or visible windows.
static class Wifi{
 public static string Address="",LastAction="",Status="Поиск лампы";
 public static int Quality=-1,mode;
 public static bool Associated,NoWifi;
 public static string Prepare(bool r,string host,string local,bool manual){
   NoWifi=mode==1;Associated=!NoWifi;
   if(mode==1){Status="Поиск лампы";throw new Exception("Точка лампы не видна");}
   if(mode==2){Status="Получение IP-адреса";throw new Exception("Нет адреса DHCP для лампы");}
   Status="Восстановление miIO";Quality=78;return Address=mode==3?"10.10.1.3":local;
 }
 public static void Result(bool ok){}
 public static void Close(){}
 public static void Force(){}
 public static void Subscribe(Action<int> a){}
}
static class LanStore{public static string Ethernet(){return "";}public static string CachedAddress(){return "";} public static void Configure(string h){}}
static class Mi{
 public static int Timeouts,inspections;
 public static string Local="",Host="";
 public static void Reset(){}
 public static Dictionary<string,object> Call(string m,object[] a){
   inspections++;
   return new Dictionary<string,object>{{"result",new Dictionary<string,object>{{"fw_ver","test"},{"model",Wifi.mode==6?"different":"yeelink.light.lamp22"}}}};
 }
}
static class Lamp{
 public static bool mockPower=true; public static int writes;
 public static Dictionary<int,object> sent=new Dictionary<int,object>();
 public static object[] State(int p=0,object v=null){
   if(Wifi.mode==4){Mi.Timeouts++;throw new SocketException(10060);}
   if(Wifi.mode==5)Thread.Sleep(140);
   if(p!=0){writes++;sent[p]=v;}
   return new object[]{null,mockPower,64,4000};
 }
}
class LinkTest {
 [STAThread]static int Main(){
   var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
   app.Dispatcher.BeginInvoke(new Action(Tray.TestLink));
   return app.Run();
 }
}
partial class Tray{
 static void Require(bool ok,string name){if(!ok)throw new Exception(name);Console.WriteLine("OK "+name);}
 async Task Sample(int mode){
   Wifi.mode=mode;Sync();
   for(int i=0;i<200&&busy;i++)await Task.Delay(10);
   timer.Stop();Require(!busy,"sync completed "+mode);
 }
 static void CheckPro(){
 var wake=new Tray(true);wake.online=true;wake.busy=true;wake.br=64;wake.ct=4000;
 wake.PaintState();Require(!wake.lit&&wake.pending.Count==0,"paint stays off");
 wake.bs.Value=47;Require(wake.lit&&Equals(wake.pending[1],true)&&Equals(wake.pending[2],47),"brightness wakes");
 wake.ts.Value=4750;Require(wake.pending.Count==3,"combined writes");
 wake.ActionKey(0);Require(!wake.lit&&wake.pending.Count==1&&!((bool)wake.pending[1]),"off cancels adjustments");
 wake.ts.Value=3850;Require(wake.lit&&Equals(wake.pending[1],true)&&Equals(wake.pending[3],3850),"temperature wakes");
 wake.ActionKey(0);wake.Wheel(-120,false,true);Require(wake.lit,"wheel wakes");
 wake.ActionKey(0);wake.Wheel(120,true,true);Require(wake.lit,"shift wheel wakes");
 wake.ActionKey(0);wake.ActionKey(4);Require(wake.lit,"hotkey wakes");
 wake.timer.Stop();
 var t=new Tray(true);t.busy=t.online=t.lit=t.chord=true;
 t.ct=4000;t.br=50;t.PaintState();
 Require(t.cfg.Modes.Count==5&&t.cfg.Modes[4].Name=="Чтение","reading preset");
 foreach(int k in Enumerable.Range(0,11)){
 t.reserved[k]=true;t.Hot(First+k);
 if(k==0)Require(!t.lit,"toggle");if(k==1)Require(t.br==55,"S");if(k==2)Require(t.br==50,"A");
 if(k==3)Require(t.ct==4100,"X");if(k==4)Require(t.ct==4000,"Z");
 if(k>=5&&k<9)Require(t.ct==t.cfg.Modes[k-5].T&&t.br==t.cfg.Modes[k-5].B,"profile "+(k-4));
 }
 t.bs.Width=320;t.bs.Measure(new Size(320,32));t.bs.Arrange(new Rect(0,0,320,32));
 Require(DragValue(t.bs,-30)==1&&DragValue(t.bs,500)==100,"drag clamps");
 for(int x=10;x<=310;x++)t.bs.Value=DragValue(t.bs,x);
 Require(t.br==100&&(int)t.pending[2]==100,"drag forward");
 for(int x=310;x>=70;x--)t.bs.Value=DragValue(t.bs,x);
 Require(t.br==21&&(int)t.pending[2]==21,"drag back last value");
 t.ts.Width=320;t.ts.Measure(new Size(320,32));t.ts.Arrange(new Rect(0,0,320,32));
 Require(DragValue(t.ts,160)==4600,"temperature drag");
 t.bs.Value=42;t.ts.Value=3950;Require(t.br==42&&t.ct==3950,"slider write");
 byte[] data=new byte[48];data[29]=4;data[30]=120;
 t.DecodeWheel(data,48,false);t.DecodeWheel(data,48,true);Require(t.br==47&&t.ct==4050,"tray wheel and shift");
 t.Proc(IntPtr.Zero,0x8002,IntPtr.Zero,new IntPtr(0x208),ref t.used);Require(!t.lit,"middle click");
 t.cfg.Osd=true;t.cfg.HideGame=false;t.NotifyLight("Тест",false);Require(t.osd!=null&&!t.osd.IsVisible,"hidden OSD build");
 t.cfg.Osd=false;t.osd.Close();
 t.busy=false;t.lit=true;t.cfg.Automation=true;t.cfg.Modes[4].At=DateTime.Now.ToString("HH:mm");
 t.pending.Clear();t.RulesTick(null,EventArgs.Empty);Require(t.br==55&&t.ct==3500,"time event");t.pending.Clear();t.RulesTick(null,EventArgs.Empty);Require(t.pending.Count==0,"time once");
 t.cfg.Modes[1].App=System.Diagnostics.Process.GetCurrentProcess().ProcessName;t.RulesTick(null,EventArgs.Empty);Require(t.ct==5000,"app event");
 t.pending.Clear();t.RulesTick(null,EventArgs.Empty);Require(t.pending.Count==0,"app once");
 t.timer.Stop();t.cfg.Exclude="private.exe";var exp=Portable(t.cfg);var other=ImportConfig(exp,t.cfg);
 Require(!exp.Contains("10.10.")&&!exp.Contains("private.exe")&&!exp.Contains("LinkTest")&&!other.Automation&&other.Modes.Count==5,"portable export/import");
 string orig=file;file=Path.GetTempFileName();
 try{File.WriteAllText(file,json.Serialize(t.cfg));SaveConfig(t.cfg);File.WriteAllText(file,"{}");Require(LoadConfig().Modes.Count==5&&ReadConfig(file).Step==5,"corrupt file restore");}
 finally{File.Delete(file);File.Delete(file+".bak");file=orig;}
 t.busy=true;
 long[] samples=new long[3];
 for(int j=0;j<3;j++){for(int k=0;k<2000;k++){t.ActionKey(1+k%4);t.PaintState();}samples[j]=GC.GetTotalMemory(true);}
 t.timer.Stop();Console.WriteLine("Managed bytes after 2000,4000,6000 actions "+string.Join(",",samples));
 Require(samples[2]-samples[1]<2000000,"bounded managed allocation");
 }
 static void CheckFirstGen(){
    var rx=new FirstGen(0x123456);
    int[] expected={0,3,4,1,2,5};
    for(int i=0;i<6;i++){
        string frame="V1 123456 0"+i+" "+(i+1);
        Require(rx.Read(frame,0)==expected[i]&&rx.Read(frame,20)==-1,"RF control "+(i+1)+" and repeat");
        Require(rx.Read("[MQTT] Sending message (room/0x123456/state): "+FirstGen.Events[i],50)==i,"USB event "+i);
    }
    Require(rx.Read("V1 123456 00 1",1300)==0&&rx.Read("V1 654321 01 5",2000)<0&&rx.Read("junk",2000)<0,"sequence reuse, foreign and broken frames");
    var t=new Tray(true);
    t.FromFirstGen(0);Require(t.pending.Count==0,"ignore offline");
    t.online=true;t.lit=true;t.br=50;t.ct=4000;t.busy=true;
    t.FromFirstGen(1);Require(t.br==55,"brighten");t.FromFirstGen(2);Require(t.br==50,"dim");
    t.FromFirstGen(3);Require(t.ct==4100,"cooler");t.FromFirstGen(4);Require(t.ct==4000,"warmer");
    t.FromFirstGen(0);Require(!t.lit,"toggle");
    t.FromFirstGen(5);Require(t.lit&&t.br==65&&t.ct==4000,"first profile");
    t.FromFirstGen(5);Require(t.br==100&&t.ct==5000,"next profile");
    t.timer.Stop();
 }

 public static async void TestLink(){
   string tmp=Path.GetTempFileName();
   try{
     CheckPro();CheckFirstGen();var t=new Tray(true);t.history=new Health(false,tmp);
     Require(t.EnabledSlot(9)&&t.EnabledSlot(10)&&t.Letter(9)==81&&t.Letter(10)==87,"Q W aliases");
     Require(t.Letter(4)==90&&t.Letter(3)==88,"Z X retained");
     t.online=true;t.ct=4000;t.chord=true;t.reserved[9]=t.reserved[10]=true;
     t.Hot(First+9);Require(t.ct==3900&&t.hold.Action==4&&t.repeatSlot==9,"Q warmer and hold");
     t.Hot(First+10);Require(t.ct==4000&&t.hold.Action==3&&t.repeatSlot==10,"W cooler and hold");
     t.timer.Stop();t.hold.Stop();t.online=t.chord=t.used=t.reserved[9]=t.reserved[10]=false;t.pending.Clear();
     Require(Enumerable.Range(1,8).Select(DelaySeconds).SequenceEqual(new[]{1,2,5,10,15,30,30,30}),"retry schedule");
     await t.Sample(0);Require(t.online&&t.br==64&&Lamp.writes==0,"read-only start");
     t.pending[2]=30;t.Changed(true);await t.Sample(1);Require(!t.online&&t.pending.Count==0&&t.phase=="Поиск лампы","loss drops queued writes");
     await t.Sample(2);Require(!t.online&&t.phase=="Получение IP-адреса","missing DHCP");
     await t.Sample(3);Require(t.online&&Mi.Local=="10.10.1.3"&&Lamp.writes==0,"new local address");
     await t.Sample(4);Require(!t.online&&Mi.Timeouts==1,"miIO timeout");
     await t.Sample(6);Require(!t.online&&Lamp.writes==0,"reject wrong device");
     await t.Sample(0);Require(t.online&&Mi.inspections>=4,"model revalidation");
     Wifi.mode=5;t.Sync();t.Sync();t.pending[3]=3200;t.Changed(true);
     await Task.Delay(250);t.timer.Stop();Require(!t.online&&t.pending.Count==0,"discard late reply and edits");
     await t.Sample(0);t.pending[1]=false;t.ResumeLink();await t.Sample(0);
     Require(t.online&&Lamp.writes==0,"no stale commands on resume");
     File.AppendAllText(tmp,DateTime.UtcNow.AddDays(-2).ToString("o")+"\t0\t1\t-1\t6\t-1\told\n");
     var restored=new Health(true,tmp);Require(restored.Totals().Contains("Тайм-ауты UDP   1")&&restored.Totals().Contains("Обрывы Wi-Fi   2"),"24-hour stats, deduplication and expiry");
     Require(t.history.LastRecovery>=0,"recovery recorded");
     var reader=new FirstGen(0x456789);
     int[] property={1,3,3,2,2,2};
     object[] value={false,4100,3900,69,59,65};
     for(int i=0;i<6;i++){
       Lamp.sent.Clear();
       t.FromFirstGen(reader.Read("V1 456789 0"+i+" "+(i+1),100*i));
       if(!t.busy)t.Sync();
       for(int n=0;n<200&&t.busy;n++)await Task.Delay(10);
       t.timer.Stop();
       Require(!t.busy&&Lamp.sent.ContainsKey(property[i])&&object.Equals(Lamp.sent[property[i]],value[i]),"receiver to mock miIO "+i);
       if(i==5)Require(object.Equals(Lamp.sent[3],4000),"profile temperature");
     }
     t.cfg.YeelightLan=true;t.cfg.Host=Mi.Host="192.168.1.70";t.nextProfile=0;
     reader=new FirstGen(0x456789);


     for(int i=0;i<6;i++){
       Lamp.sent.Clear();Yeelight.called=false;
       t.FromFirstGen(reader.Read("V1 456789 0"+i+" "+(i+1),100*i));
       if(!t.busy)t.Sync();
       for(int n=0;n<200&&t.busy;n++)await Task.Delay(10);
       t.timer.Stop();
       Require(Yeelight.called&&!t.busy&&Lamp.sent.ContainsKey(property[i])&&object.Equals(Lamp.sent[property[i]],value[i]),"receiver to mock Yeelight LAN "+i);
       if(i==5)Require(object.Equals(Lamp.sent[3],4000),"profile temperature");
     }
     RouterStatus.blocked=true;t.online=false;t.fail=3;Yeelight.called=false;
     await t.Sample(0);
     Require(Yeelight.called&&t.online,"TCP retry even if UDP discovery is blocked");
     RouterStatus.blocked=false;
     Lamp.mockPower=false;Lamp.sent.Clear();
     t.online=false;t.Trigger(0);t.timer.Stop();
     Require(t.manual&&t.WaitingPower(),"Caps D requests reconnect");
     await t.Sample(4);Require(t.WaitingPower()&&Lamp.sent.Count==0,"retain only power through timeout");
     await t.Sample(0);Require(Equals(t.pending[1],true),"toggle from actual off");
     int before=Lamp.writes;
     await t.Sample(0);await t.Sample(0);
     Require(Lamp.writes==before+1&&Equals(Lamp.sent[1],true)&&!t.WaitingPower(),"one power command after reconnect");
     Lamp.mockPower=true;t.online=false;t.Trigger(0);t.timer.Stop();
     await t.Sample(0);Require(Equals(t.pending[1],false),"read actual on before toggling");
     await t.Sample(0);
     t.online=false;t.Trigger(0);t.powerUntil=0;await t.Sample(0);
     Require(t.pending.Count==0&&!t.WaitingPower(),"expired toggle discarded");
     t.online=false;t.Trigger(0);t.ResumeLink();await t.Sample(0);
     Require(t.pending.Count==0&&!t.WaitingPower(),"resume cancels delayed toggle");
     t.online=true;t.lit=false;Wifi.mode=4;t.Trigger(0);
     for(int k=0;k<200&&t.busy;k++)await Task.Delay(10);
     t.timer.Stop();Require(!t.online&&t.WaitingPower(),"unexpected disconnect during toggle");
     before=Lamp.writes;Lamp.mockPower=true;await t.Sample(0);
     Require(t.pending.Count==0&&before==Lamp.writes&&!t.WaitingPower(),"lost reply cannot double-toggle");
     if(Environment.GetEnvironmentVariable("TRAY_RENDER_TEST")=="1"){
       t.Settings();t.diagnosing=true;t.DisplayHealth();
       var parent=(StackPanel)t.details.Parent;var area=new StackPanel{Background=t.baseBg,Width=420};
       int ix=parent.Children.IndexOf(t.details);
       for(int i=0;i<2;i++){var e=parent.Children[ix];parent.Children.RemoveAt(ix);area.Children.Add(e);}
       area.Measure(new Size(420,1000));area.Arrange(new Rect(area.DesiredSize));area.UpdateLayout();
       var bmp=new RenderTargetBitmap(420,(int)Math.Ceiling(area.ActualHeight),96,96,System.Windows.Media.PixelFormats.Pbgra32);
       bmp.Render(area);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
       using(var f=File.Create("LinkPreview.png"))png.Save(f);
       t.options.Close();
     }
     Application.Current.Shutdown(0);
   }catch(Exception e){Console.WriteLine(e);Application.Current.Shutdown(1);}
   finally{File.Delete(tmp);}
 }
}




static class RouterStatus{public static string Discover(string local){if(blocked)throw new SocketException(10013);return "";}public static bool blocked;public static int Check(){return 2;}}
static class Yeelight{public static bool called;public static object[] State(int p=0,object val=null){called=true;return Lamp.State(p,val);}}


internal class LanRecovery{internal string Result="";internal object[] Read(bool e,int f,bool d,Func<bool> valid){return Yeelight.State();}}
