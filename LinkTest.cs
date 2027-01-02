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
static class LanStore{public static string Ethernet(){return "";}public static string CachedAddress(string expected=null){return "";} public static void Configure(string h){}}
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
 public static bool track;public static int trackedB,trackedT;public static bool mockPower=true; public static int writes;
 public static Dictionary<int,object> sent=new Dictionary<int,object>();
 public static object[] State(int p=0,object v=null){
   if(Wifi.mode==4){Mi.Timeouts++;throw new SocketException(10060);}
   if(Wifi.mode==5)Thread.Sleep(140);
   if(p!=0){writes++;sent[p]=v;}
   if(track){
     if(p==1)mockPower=(bool)v;
     if(p==2)trackedB=(int)v;
     if(p==3)trackedT=(int)v;
     return new object[]{null,mockPower,trackedB,trackedT};
   }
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
 static void CheckDaily(){
   var d=new Daily();var c=new Config();var at=new DateTime(2027,1,1,21,0,0);
   var fixture=new Tray(true);fixture.online=fixture.lit=fixture.busy=true;
   fixture.Queue(2,77);fixture.Queue(3,4050);fixture.ConfirmManual();
   Require(fixture.cfg.LastB==0,"wait for manual confirmation");
   fixture.pending.Clear();fixture.ConfirmManual();fixture.PaintState();
   Require(fixture.cfg.LastB==77&&fixture.cfg.LastT==4050&&fixture.recall.IsEnabled,"manual memory");
   fixture.Adjust(c.Modes[0]);fixture.pending.Clear();fixture.ConfirmManual();
   Require(fixture.cfg.LastB==77&&fixture.cfg.LastT==4050,"automation preserves memory");
   fixture.timer.Stop();
   Require(c.Osd&&c.Position==3&&c.Remember,"primary OSD defaults");
   Require(Daily.Match(c.Games,"CS2")&&!Daily.Match(c.Games,"cs"),"exact game name");
   Require(d.Next(c,at,0,5400000,true,false,true,60,5000)==null,"opt in");
   c.AutoGame=true;c.IdleOff=true;c.Evening=true;c.DimIdle=c.WakeIdle=true;
   Require(d.Next(c,at,0,5400000,true,false,true,60,5000)==c.Modes[0],"game beats idle");
   Require(d.Next(c,at,0,500,true,false,true,65,4000)==null,"game once");
   Require(d.Next(c,at,0,500,false,false,true,65,4000).T==5000,"restore on game exit");
   Require(d.Next(c,at,0,500,false,false,true,60,5000).T==4000,"evening midpoint");
   Require(d.Next(c,at.AddHours(4),0,500,false,false,true,60,4000).T==3000,"midnight");
   Require(d.Next(c,at.AddHours(10),0,500,false,false,true,60,3000).T==5000,"morning");
   d.Touch(at,0,true);
   Require(d.Next(c,at,5,500,true,false,true,60,5000)==null,"manual in game");
   Require(d.Next(c,at,5,500,false,false,true,60,5000)==null,"manual evening");
   Require(d.Next(c,at,5400000,5400000,false,true,true,60,5000)==null,"fullscreen protection");
   Require(d.Next(c,at,5405000,5405000,false,false,true,60,5000)==null,"grace on fullscreen exit");
   d=new Daily();d.Touch(at,0,false);
   Require(d.Next(c,at,5100000,5100000,false,false,true,60,5000).B==10,"dim");
   Require(d.Next(c,at,5400000,5400000,false,false,true,10,5000).B==0,"90 min");
   Require(d.Next(c,at,5405000,5405000,false,false,false,10,5000)==null,"remain asleep");
   Require(d.Next(c,at,5410000,20,false,false,false,10,5000).B==60,"restore after idle");
   d.Touch(at,5500000,false);
   Require(d.Next(c,at,5510000,0,false,false,false,10,5000)==null,"manual off stays off");
   Require(d.Next(c,at,5510000,6000000,false,false,true,60,5000)==null,"manual restarts idle");
   c.WakeIdle=false;
   d.Next(c,at,12000000,6000000,false,false,true,60,5000);
   Require(d.Next(c,at,12005000,2,false,false,false,60,5000)==null,"wake disabled");
 }
 static void CheckSessions(){
   var quick=new Tray(true);quick.cfg.Osd=false;
   quick.online=quick.busy=quick.chord=true;
   quick.FirstPower(true,false);
   Require(!quick.lit&&!quick.used,"unregistered power key ignored");
   quick.reserved[0]=true;quick.powerWasDown=true;quick.FirstPower(true,false);
   Require(!quick.lit&&!quick.used,"movement held before Caps ignored");
   quick.powerWasDown=false;quick.FirstPower(true,true);
   Require(!quick.lit&&!quick.used,"modified movement ignored");
   quick.FirstPower(true,false);
   Require(quick.lit&&quick.used&&quick.fastPower,"simultaneous Caps and D");
   quick.Hot(First);
   Require(quick.lit&&quick.pending.Count==1,"fast press cannot fire twice");
   quick.fastPower=false;quick.Hot(First);
   Require(!quick.lit,"next distinct D still toggles");
   quick.timer.Stop();
   var t=new Tray(true);t.cfg.Osd=false;t.online=t.busy=t.lit=t.chord=true;
   t.br=42;t.ct=3900;t.PaintState();
   t.FireSlot(0,false);Require(!t.lit&&t.hold.Action<0,"held D is a single toggle");
   t.FireSlot(1,false);t.FireSlot(10,false);Require(t.lit&&t.br==47&&t.ct==4000,"multi-key session wakes");
   t.Hot(ShiftFirst+1);Require(t.br==47,"ignore unregistered Shift");
   t.shifted[1]=t.shifted[9]=true;t.Hot(ShiftFirst+1);t.Hot(ShiftFirst+9);
   Require(t.br==48&&t.ct==3950&&!t.precise,"precise steps via Shift");
   t.CapsScroll(60,false);t.CapsScroll(-120,true);Require(t.br==48&&t.ct==3850,"fractional wheel independent axes");
   t.CapsScroll(60,false);Require(t.br==53,"Caps wheel accumulated exactly once");
   t.FireSlot(11,false);Require(t.br==42&&t.ct==3900&&t.lit&&t.undo==null,"undo whole held session");
   t.FireSlot(12,false);Require(t.br==65&&t.ct==4000,"V favorite A");
   t.FireSlot(12,false);Require(t.br==100&&t.ct==5000,"V favorite B");
   t.FireSlot(11,false);Require(t.br==42&&t.ct==3900,"undo both favorites");
   t.cfg.Keys[0]=CapsFlag|'C';Require(!t.EnabledSlot(11),"custom key beats shortcut");t.cfg.Keys[0]=CapsFlag|'D';
   Require(!t.Tap(true,0,100)&&!t.Tap(true,200,260),"double tap opt-in");
   t.cfg.DoubleCaps=true;
   Require(!t.Tap(true,350,400)&&t.Tap(true,500,630),"two clean taps");
   Require(!t.Tap(false,700,780)&&!t.Tap(true,820,910)&&!t.Tap(true,930,2000),"chord or long hold cannot double tap");
   t.cfg.Bounded=true;t.cfg.Bottom=15;t.cfg.Top=70;
   t.CapsScroll(-1200,false);Require(t.br==15,"wheel floor");
   t.Apply(new Preset("High",90,4100));Require(t.br==70&&t.ct==4100,"profile ceiling");
   t.Queue(2,42);t.FireSlot(13,false);Require(t.br==70&&t.brief!=null,"temporary respects ceiling");
   t.Countdown(t.briefEnd-1);Require(t.br==70,"boost before deadline");
   t.Countdown(t.briefEnd);Require(t.br==42&&t.ct==4100&&t.brief==null,"boost restores both");
   t.Temporary();t.Queue(2,33);t.Countdown(t.briefEnd);Require(t.br==33&&t.brief==null,"manual beats boost");
   t.ShowDial(true);Require(t.dialMode&&t.sliders.Visibility==Visibility.Collapsed,"dial mode");
   t.pressDial=true;t.TurnDial(-120,false);t.EndDial(true);Require(t.ct==4000&&t.lit,"pressed turn avoids power");
   t.TurnDial(120,false);Require(t.br==38,"turn dial brightness");
   t.pressDial=true;t.EndDial(true);Require(!t.lit,"dial click");
   t.Temporary();Require(t.lit&&t.br==70,"temporary from off");
   t.Countdown(t.briefEnd);Require(t.afterOff&&t.br==38,"restore before off");
   t.Queue(2,39);Require(!t.afterOff,"new action cancels deferred off");
   t.cfg.WarmDim=true;t.Queue(2,25);Require(t.ct==3200,"warm dim");
   t.Apply(new Preset("fixed",50,6200));Require(t.ct==6200,"explicit temperature wins");
   Require(Tone(10)==2800&&Tone(75)==4500&&Tone(100)==5000,"warm curve");
   int count=t.cfg.Modes.Count;t.StoreFavorite();t.StoreFavorite();
   Require(t.cfg.Modes.Count==count+1&&t.cfg.Modes.Last().T==6200,"save new profile once");
   t.StartSleep(15);t.Countdown(t.sleepEnd);Require(!t.lit&&t.sleepEnd==0,"sleep timer");
   t.timer.Stop();

   var d=new Daily();var c=new Config{IdleOff=true,FollowApps=true,AutoGame=true};
   c.Modes[1].App="example.exe";c.Modes[2].App="other.exe";
   DateTime at=new DateTime(2027,1,1,18,0,0);
   Require(d.Next(c,at,0,0,true,false,true,54,3500,"EXAMPLE")==c.Modes[1],"foreground overrides generic game");
   Require(d.Next(c,at,1000,0,true,false,true,100,5000,"example")==null,"no repeated foreground writes");
   Require(d.Next(c,at,2000,0,false,false,true,100,5000,"other")==c.Modes[2],"switch active profiles");
   var back=d.Next(c,at,3000,0,false,false,true,35,3000,"desktop");
   Require(back!=null&&back.B==54&&back.T==3500,"exit returns original levels");
   d.Next(c,at,4000,0,false,false,true,54,3500,"other");d.Touch(at,4500,false);
   Require(d.Next(c,at,5000,0,false,false,true,53,3300,"other")==null,"manual app override");
   Require(d.Next(c,at,6000,0,false,false,false,53,3300,"example")==null,"app cannot turn on light");
   d=new Daily();
   Require(d.Next(c,at,5400000,5400000,false,false,true,55,3900,"player",true)==null&&d.Remaining==5400000,"playback postpones AFK");
   d.Next(c,at,10740000,10740000,false,false,true,55,3900);
   Require(d.Remaining==60000,"AFK warning window");
   d.Next(c,at,10745000,0,false,false,true,55,3900);Require(d.Remaining==5400000,"input cancels warning");
   t.cfg.Bounded=true;t.cfg.Top=10;bool bad=false;try{Validate(t.cfg);}catch{bad=true;}
   Require(bad,"reject inverted limits");
   var habits=new Config();
   habits.Note(at,50,3000);Require(habits.Hours==null,"no learning by default");
   habits.Learn=true;
   for(int i=0;i<6;i++)habits.Note(at.AddDays(i),50,3000);
   habits.Note(at.AddDays(5),85,3700);
   Require(habits.Suggestion(at.Hour)==null,"no extra weight for same-day interactions");
   habits.Note(at.AddDays(6),50,3000);
   var rec=habits.Suggestion(at.Hour);
   Require(rec.B==55&&rec.T==3100&&rec.At==""&&habits.Suggestion(9)==null,"weekly suggestion without automatic schedule");
   Require(!Portable(habits).Contains("Hours"),"hour statistics not exported");
 }
 static void CheckV2(){
   var t=new Tray(true);t.busy=t.online=t.lit=true;t.cfg.Osd=false;
   t.SelectField();t.plot.Measure(new Size(300,140));t.plot.Arrange(new Rect(0,0,300,140));
   t.FieldValue(new Point(300,0));Require(t.ct==6500&&t.br==100,"2D upper right");
   t.FieldValue(new Point(0,140));Require(t.ct==2700&&t.br==1,"2D lower left");
   t.FieldValue(new Point(150,70));Require(t.ct==4600&&t.br>=50&&t.br<=51,"2D center");
   t.cfg.Bounded=true;t.FieldValue(new Point(600,-22));Require(t.br==80,"2D respects limits");
   t.Pin();Require(t.pinned,"pin");
   Require(t.Command("status").Contains("online"),"pipe status");
   Require(t.Command("bright 148")=="invalid"&&t.Command("ct 500")=="invalid","reject invalid API");
   t.Command("bright 54");t.Command("ct 3800");Require(t.br==54&&t.ct==3800,"CLI levels");
   t.Command("off");t.Command("off");Require(!t.lit,"idempotent off");
   t.Command("profile 1");Require(t.br==65&&t.ct==4000,"CLI profile");
   var c=new Config();Require(LevelAt(c,0).B==18&&LevelAt(c,1410).B==19,"curve across midnight");
   int dawn=SolarMinute(new DateTime(2026,6,21),c,false),sunset=SolarMinute(new DateTime(2026,6,21),c,true);
   Require((sunset-dawn+1440)%1440>960,"summer daylight");
   Require(GamePath(@"D:\Steam\steamapps\common\foo\game.exe")&&!GamePath("editor.exe"),"game paths");
   t.cfg.English=true;t.Build();Require(L("Поле")=="Pad","English");
   t.cfg.English=false;t.Build();t.timer.Stop();
 }
 static void CheckPro(){
 CheckV2();
 CheckSessions();
 CheckDaily();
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
 t.powerOwner=null; // the preceding middle click has settled before the schedule test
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
     Require(t.PowerWindow()==45000,"logon waits for network");
     Require(t.EnabledSlot(9)&&t.EnabledSlot(10)&&t.Letter(9)==81&&t.Letter(10)==87,"Q W aliases");
     Require(t.Letter(4)==90&&t.Letter(3)==88,"Z X retained");
     t.online=true;t.ct=4000;t.chord=true;t.reserved[9]=t.reserved[10]=true;
     t.Hot(First+9);Require(t.ct==3900&&t.hold.Action==4&&t.repeatSlot==9,"Q warmer and hold");
     t.Hot(First+10);Require(t.ct==4000&&t.hold.Action==3&&t.repeatSlot==10,"W cooler and hold");
     t.timer.Stop();t.hold.Stop();t.online=t.chord=t.used=t.reserved[9]=t.reserved[10]=false;t.pending.Clear();
     Require(Enumerable.Range(1,8).Select(DelaySeconds).SequenceEqual(new[]{1,2,5,10,15,30,30,30}),"retry schedule");
     await t.Sample(0);Require(t.online&&t.br==64&&Lamp.writes==0,"read-only start");
     Require(t.PowerWindow()==15000,"normal timeout after first connection");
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
     int prior=Lamp.writes;
     t.online=false;t.fail=4;RouterStatus.result="192.168.1.82";
     Require(t.PowerWindow()==45000,"reboot wait after first successful connection");
     await t.Sample(4);
     Require(!t.online&&t.cfg.Host=="192.168.1.70"&&t.timer.Interval.TotalMilliseconds<=3000,"unverified DHCP address not persisted");
     await t.Sample(0);
     Require(t.online&&t.cfg.Host==RouterStatus.result&&Lamp.writes==prior,"reacquire changed IP without writing lamp");
     RouterStatus.result="";
     Require(LanPhase(true,true,false).Contains("LAN закрыт")&&LanPhase(true,false,false).Contains("нет ответа"),"distinguish refusal and timeout");
     Require(LanPhase(true,true,true).Contains("нет доступа")&&LanPhase(false,true,true)=="Лампа недоступна","distinguish missing access from missing lamp");
     t.online=false;t.fail=6;t.PaintState();
     Require(t.power.IsEnabled&&t.powerMark.Text=="\uE72C"&&!t.bs.IsEnabled&&!t.ts.IsEnabled,"offline retry button replaces power");
     t.power.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
     Require(t.manual&&t.fail==6&&!t.WaitingPower()&&t.pending.Count==0,"retry keeps recovery threshold and sends no toggle");
     await t.Sample(0);
     Require(t.online&&t.powerMark.Text=="\uE7E8"&&t.bs.IsEnabled,"power restored after confirmed read");
     Lamp.mockPower=false;Lamp.sent.Clear();
     var boot=new Tray(true);boot.cfg.Osd=false;boot.history=new Health(false,tmp);
     boot.chord=boot.reserved[0]=true;
     boot.FirstPower(true,false);boot.timer.Stop();boot.Hot(First);
     Require(boot.WaitingPower()&&boot.powerUntil>=45000,"fast offline press queued once at logon");
     int startWrites=Lamp.writes;
     await boot.Sample(2);await boot.Sample(4);
     Require(boot.WaitingPower()&&Lamp.writes==startWrites,"hold through DHCP and timeout");
     await boot.Sample(0);await boot.Sample(0);await boot.Sample(0);
     Require(Lamp.writes==startWrites+1&&Equals(Lamp.sent[1],true)&&!boot.WaitingPower(),"cold start sends exactly one absolute on");
     Lamp.sent.Clear();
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
     Lamp.track=true;Lamp.mockPower=false;Lamp.trackedB=43;Lamp.trackedT=3800;
     t.ResetSession();t.pending.Clear();t.timer.Stop();await t.Sample(0);
     t.Temporary();await t.Sample(0);
     Require(Lamp.mockPower&&Lamp.trackedB==100,"temporary power on at maximum");
     t.Countdown(t.briefEnd);await t.Sample(0);await t.Sample(0);
     Require(!Lamp.mockPower&&Lamp.trackedB==43&&Lamp.trackedT==3800,"temporary physical off and levels restored in mock");
     t.chord=true;t.recorded=false;t.FireSlot(1,false);t.FireSlot(10,false);await t.Sample(0);
     Require(Lamp.mockPower&&Lamp.trackedB==48&&Lamp.trackedT==3900,"session across network batch");
     t.chord=false;t.FireSlot(11,false);await t.Sample(0);await t.Sample(0);
     Require(!Lamp.mockPower&&Lamp.trackedB==43&&Lamp.trackedT==3800,"undo power and levels across batches");
     Lamp.track=false;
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




static class RouterStatus{public static void BackupDialog(bool en){}public static int CheckBackup(){return 2;}public static string result="";public static string Discover(string local,string known=null){if(blocked)throw new SocketException(10013);return result;}public static bool blocked;public static int Check(){return 2;}}
static class Yeelight{
 public static bool? PreviousPower(){throw new InvalidOperationException();}
 public static void RememberPower(bool on){throw new InvalidOperationException();}
 public static bool QuickProbe(int failures,bool refused,bool seen){return false;}
 public static object[] GuardedRead(bool off,Func<bool> valid){throw new InvalidOperationException();}public static object[] Peer(string ip,int p,object v){return Lamp.State(p,v);} public static bool called;public static object[] State(int p=0,object val=null,int fade=0){called=true;return Lamp.State(p,val);}}


internal class PortUnavailable:Exception{}
internal class LanRecovery{internal string Result="";internal bool Found,Refused,AuthUnavailable;
 internal bool Backup {get{return false;}}
 internal object[] BackupState(int p,object v){throw new InvalidOperationException();}
 internal void ResetStatus(){Found=Refused=AuthUnavailable=false;}
 internal object[] Read(bool e,int f,bool d,Func<bool> valid,Func<object[]> primary=null){return Yeelight.State();}}
