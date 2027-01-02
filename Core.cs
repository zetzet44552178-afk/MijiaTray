using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Threading;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Microsoft.Win32;
using System.Net.NetworkInformation;
partial class Tray:Window {
 readonly LanRecovery recovery=new LanRecovery(); Config cfg=new Config();
 static string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"MijiaTray.json");
 static JavaScriptSerializer json=new JavaScriptSerializer();
 bool online,lit,busy,test,closing,loading,refresh,quitting;
 int br=50,ct=4000,fail;
 string reason="Подключение…";
 Dictionary<int,object> pending=new Dictionary<int,object>();
 DispatcherTimer timer=new DispatcherTimer(),outside=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(32)};
 static int Limit(int x,int a,int b){return Math.Max(a,Math.Min(x,b));}
 void Later(int ms){
 timer.Stop();timer.Interval=TimeSpan.FromMilliseconds(ms);timer.Start();
 }
 // Keep only a short-lived power request, never queue offline slider changes.
 Config powerOwner;
 long powerUntil;
 bool? powerGoal;
 bool connectedOnce;
 bool? lastSteadyPower;
 bool fastProbe;
 int PowerWindow(){
   // Allow time for a lamp to rejoin Wi-Fi and renew its DHCP lease.
   return !online&&(cfg.YeelightLan||!connectedOnce&&ticks.ElapsedMilliseconds<60000)?45000:15000;
 }
 bool WaitingPower(){
   if(quitting||powerOwner!=cfg||ticks.ElapsedMilliseconds>=powerUntil)powerOwner=null;
   return powerOwner!=null;
 }
 void ActionKey(int i){
 if(i==0&&!quitting){
   if(!online&&WaitingPower())return;
   if(!online)Manual();
   powerOwner=cfg;powerUntil=ticks.ElapsedMilliseconds+PowerWindow();
   powerGoal=online?(bool?)!lit:null;
   if(!online){Recheck(true);return;}
 }
 if(!online){Later(1);return;}
 if(i==0)Queue(1,!lit);
 else if(i<3)Queue(2,Limit(br+(i==1?1:-1)*BStep,1,100));
 else Queue(3,Limit(ct+(i==3?1:-1)*KStep,2700,6500));
 }
 void Queue(int p,object v){
 if(!online||loading||quitting)return;
 if(!automatic){
   Record();Manual();
   if(p==2||p==3)rememberPending=true;
   if(p==1&&!(bool)v)sleepEnd=0;
 }
 if(p==2)v=Limit((int)v,Low,High);
 if(p==2&&!automatic&&!exact&&cfg.WarmDim){
   ct=Tone((int)v);pending[3]=ct;
 }
 if(p==1&&(bool)v&&!lit&&!automatic){
   int level=Limit(cfg.NightGuard&&NightHour(DateTime.Now.Hour)?Math.Min(15,br):br,Low,High);
   if(level!=br){br=level;pending[2]=br;}
 }
 // Queue power and the latest adjustment together, in that order.
 if((p==2||p==3)&&!lit){
   pending[1]=true;lit=true;powerOwner=null;
   if(p==3&&br!=Limit(br,Low,High)){br=Limit(br,Low,High);pending[2]=br;}
 }
 if(p==1&&!(bool)v){pending.Remove(2);pending.Remove(3);hold.Stop();}
 pending[p]=v;
 if(p==1)lit=(bool)v;if(p==2)br=(int)v;if(p==3)ct=(int)v;
 PaintState();if(p==1&&!busy)Sync();else if(!timer.IsEnabled||timer.Interval.TotalMilliseconds>90)Later(p==1?1:80);
 }
 void Apply(Preset m){fadeNext=m.Fade;exact=true;try{Queue(2,m.B);Queue(3,m.T);}finally{exact=false;}}
 async void Sync(){
   timer.Stop();
   if(busy){refresh=true;return;}
   busy=true;refresh=false;
   bool reconnectPower=!online&&WaitingPower();
   int transition=fadeNext>0?fadeNext:pending.ContainsKey(1)?cfg.Fade:0;fadeNext=0;
   var batch=pending;pending=new Dictionary<int,object>();
   var current=cfg;
   bool quick=fastProbe&&current.YeelightLan&&current.StopFlows&&!manual;
   fastProbe=false;
   bool wasOff=lastSteadyPower==false;
   string target=current.Host;bool discovered=false;recovery.Result="";
   int generation=epoch;
   bool requested=manual, verify=!online||refreshModel||manual;
   manual=refreshModel=false;
   int ms=-1;
   Mi.Timeouts=0;
   string previous=Mi.Local;
   if(!online&&(!current.YeelightLan||fail==0)){
     phase=L(current.YeelightLan?"Поиск в локальной сети":"Поиск лампы");PaintState();
   }
   recovery.ResetStatus();
   try{
     var s=await Task.Run(()=>{
       if(requested)Wifi.Force();
       if(target!="10.10.1.1"&&verify&&batch.Count==0&&(fail>=1||requested)&&
          !(quick&&LanStore.CachedAddress(target)==target)){
         string address="";
         try{address=current.YeelightLan?RouterStatus.Discover(LanStore.Ethernet(),target):LanStore.CachedAddress();}
         catch(System.Net.Sockets.SocketException){if(!current.YeelightLan)throw;} // TCP can still work without UDP discovery.
         discovered=current.YeelightLan&&address!="";if(address!=""&&address!=target)target=address;
       }
       string source=Wifi.Prepare(current.Reconnect||requested,target,current.Local,requested);
       if(source!=previous||Mi.Host!=target){
         verify=true;
         if(batch.Count!=0)throw new Exception("IP изменился · команда отменена");
       }
       Mi.Host=target;Mi.Local=source;
       LanStore.Configure(target);
       var watch=System.Diagnostics.Stopwatch.StartNew();
       if(current.YeelightLan && target!="10.10.1.1"){firmware="Yeelight LAN";}else if(verify){
         Mi.Reset();
         Dispatcher.BeginInvoke(new Action(()=>{if(!online){phase="Восстановление miIO";PaintState();}}));
         var d=(Dictionary<string,object>)Mi.Call("miIO.info",new object[0])["result"];
         if(Convert.ToString(d["model"])!="yeelink.light.lamp22")throw new Exception("Другая модель лампы");
         if(d.ContainsKey("fw_ver"))firmware=Convert.ToString(d["fw_ver"]);
       }
       object[] state=null;
       foreach(int p in new[]{1,2,3}){
         if(!batch.ContainsKey(p))continue;
         if(System.Threading.Volatile.Read(ref epoch)!=generation)throw new Exception("Сеть изменилась");
         if(current.YeelightLan&&target!="10.10.1.1"){
           state=current.AutoRestoreLan&&recovery.Backup?recovery.BackupState(p,batch[p]):Yeelight.State(p,batch[p],transition);
         }else state=Lamp.State(p,batch[p]);
       }
       if(state==null){
         if(current.YeelightLan&&target!="10.10.1.1"){
           Func<bool> valid=()=>!quitting&&generation==System.Threading.Volatile.Read(ref epoch)&&current==cfg;
           Func<object[]> primary=null;
           if(!test&&current.StopFlows)primary=()=>Yeelight.GuardedRead(wasOff,valid);
           state=recovery.Read(current.AutoRestoreLan,fail,discovered,valid,primary);
         }else state=Lamp.State();
       }
       ms=(int)watch.ElapsedMilliseconds;
       return state;
     });
     if(generation!=epoch||current!=cfg){refresh=true;return;}
     if(target!=current.Host||current.Local!=Mi.Local){current.Host=target;current.Local=Mi.Local;
       if(!test)try{SaveConfig(current);}catch(IOException){}catch(UnauthorizedAccessException){}
     }
     Wifi.Result(true);connectedOnce=online=true;fail=0;reason="";phase="Подключено";
     if(!test&&current.YeelightLan&&target!="10.10.1.1"&&lastSteadyPower!=(bool)s[1])
       Yeelight.RememberPower((bool)s[1]);
     lastSteadyPower=(bool)s[1];
     string operation=object.Equals(s[0],true)?"Защита · эффект остановлен":batch.Count==0?"Проверка":"Команда";
     history.Mark(true,Wifi.Associated,false,ms,Mi.Timeouts,operation+(current.YeelightLan?(recovery.Backup?" · резерв miIO":" · Yeelight LAN"+recovery.Result):""));
     TraceTray("lamp "+s[1]+" "+s[2]+" "+s[3]);
     if(!pending.ContainsKey(1))lit=(bool)s[1];
     if(!pending.ContainsKey(2))br=(int)s[2];
     if(!pending.ContainsKey(3))ct=(int)s[3];
     if(afterOff&&pending.Count==0){afterOff=false;pending[1]=false;lit=false;}
     Stat(true);ConfirmManual();
     if(WaitingPower()&&!pending.ContainsKey(1)){
       if(batch.ContainsKey(1))powerOwner=null;
       else if(batch.Count==0){
         // Read actual power first. Retry an absolute target if an earlier reply was lost.
         bool goal=powerGoal??!lit;
         powerGoal=goal;
         if(lit==goal)powerOwner=null;
         else{
           if(goal){
             int level=Limit(cfg.NightGuard&&NightHour(DateTime.Now.Hour)?Math.Min(15,br):br,Low,High);
             if(level!=br){pending[2]=level;br=level;}
           }
           pending[1]=goal;lit=goal;
         }
       }
     }
   }catch(Exception e){
     if(generation!=epoch){refresh=true;return;}
     afterOff=false;rememberPending=false;Wifi.Result(false);Mi.Reset();online=false;fail++;pending.Clear();hold.Stop();Array.Clear(wheelRemainder,0,wheelRemainder.Length);
     if(WaitingPower()&&!reconnectPower){manual=true;refresh=true;}
     Stat(false);reason=Fault(e);
     fastProbe=current.YeelightLan&&current.StopFlows&&e is PortUnavailable&&
       Yeelight.QuickProbe(fail,recovery.Refused,connectedOnce);
     phase=current.YeelightLan?LanPhase(recovery.Found,recovery.Refused,recovery.AuthUnavailable):Wifi.Status=="Восстановление miIO"?"Лампа недоступна":Wifi.Status;
     if(reason=="Wi-Fi занят другой сетью")phase="Wi-Fi занят";
     history.Mark(false,Wifi.Associated,Wifi.NoWifi,-1,Mi.Timeouts,reason);
   }finally{
     busy=false;
     if(quitting&&pending.Count==0)Finish();
     else{
       PaintState();IconUpdate();
       int delay=refresh||pending.Count>0||current!=cfg?1:!online?(WaitingPower()?1000:DelaySeconds(fail)*1000):
         (IsVisible||options!=null||Wifi.Quality>=0&&Wifi.Quality<55?15000:20000);
       if(online&&current.YeelightLan&&current.StopFlows&&!recovery.Backup)delay=Math.Min(delay,4000);
       if(!online&&current.YeelightLan){
         if(fastProbe)delay=Math.Min(delay,450);
         if(fail<=10)delay=Math.Min(delay,3000);
         else if(recovery.Found)delay=Math.Min(delay,IsVisible?5000:15000);
       }
       retryAt=DateTime.UtcNow.AddMilliseconds(delay);
       Later(delay);DisplayHealth();
     }
   }
 }
 void Quit(){quitting=true;if(!busy&&pending.Count==0)Finish();else if(!busy)Sync();}
 void Finish(){countdown.Stop();if(saveManual.IsEnabled)StoreManual();stopReceiver=true;ruleTimer.Stop();timer.Stop();Cleanup();Application.Current.Shutdown();}
 Tray(bool testing){
 test=testing;
 if(!test)cfg=LoadConfig();
 if(!test&&cfg.YeelightLan)lastSteadyPower=Yeelight.PreviousPower();
 bool migrate=!cfg.HasReading;Upgrade(cfg);
 if(!test&&migrate&&File.Exists(file))try{ReadConfig(file);SaveConfig(cfg);}catch{}
 WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;ShowInTaskbar=false;
 ShowActivated=false;Topmost=true;Width=368;SizeToContent=SizeToContent.Height;
 FontFamily=new System.Windows.Media.FontFamily("Segoe UI Variable Text, Segoe UI");FontSize=14;
 Build();
 if(test)return;
 countdown.Tick+=delegate{Countdown(ticks.ElapsedMilliseconds);};countdown.Start();
 saveManual.Tick+=delegate{StoreManual();};history=new Health(true);NativeStart();Listen();StartPlus();Backdrop();day.LastActive=ticks.ElapsedMilliseconds;SetupRules();
 timer.Tick+=delegate{Sync();};
 outside.Tick+=delegate{
 if(!IsVisible||pinned||System.Windows.Input.Mouse.Captured!=null)return;
 var pt=System.Windows.Forms.Cursor.Position;
 var q=PointFromScreen(new Point(pt.X,pt.Y));
 if((q.X<0||q.Y<0||q.X>ActualWidth||q.Y>ActualHeight)&&
 (GetAsyncKeyState(1)<0||GetAsyncKeyState(2)<0)&&!OverIcon())Dismiss();
 };
 SizeChanged+=delegate{
   if(!IsVisible||hwnd==IntPtr.Zero)return;
   Box pos;if(!GetWindowRect(hwnd,out pos))return;
   var area=System.Windows.Forms.Screen.FromHandle(hwnd).WorkingArea;
   if(pos.b>area.Bottom-10)SetWindowPos(hwnd,IntPtr.Zero,pos.l,Math.Max(area.Top+10,area.Bottom-10-(pos.b-pos.t)),0,0,0x15);
 };
 Deactivated+=delegate{if(IsVisible&&!pinned)Dismiss();};
 Closing+=(o,e)=>{if(!quitting){e.Cancel=true;Dismiss();}};
 Wifi.Subscribe(code=>Dispatcher.BeginInvoke(new Action(()=>{
   if(cfg.Host!="10.10.1.1")return;
   if(code==7||code==19){if(!online&&Wifi.NoWifi&&cfg.Reconnect){if(busy)refresh=true;else Later(400);}return;}
   if(code==21&&(!Wifi.Associated&&!online))return;
   Changed(code==21);
 })));
 NetworkChange.NetworkAddressChanged+=delegate{Dispatcher.BeginInvoke(new Action(()=>Changed(false)));};
 SystemEvents.UserPreferenceChanged+=delegate{Dispatcher.BeginInvoke(new Action(()=>{if(!quitting&&cfg.Theme==0&&Dark()!=dark){Build();Backdrop();}}));};
 Later(5);
 }
 [STAThread]static void Main(string[] args){
 if(args.Length==1&&args[0]=="--check-backup"){Environment.ExitCode=RouterStatus.CheckBackup();return;}
 if(args.Length==1&&(args[0]=="--backup"||args[0]=="--backup-en")){RouterStatus.BackupDialog(args[0]=="--backup-en");return;}
 if(args.Length==1&&args[0]=="--check-startup"){Environment.ExitCode=EarlyEnabled()?0:RunMatches()?1:2;return;}
 if(args.Length==1 && args[0]=="--validate-config"){try{var check=ReadConfig(file);Upgrade(check);Validate(check);Environment.ExitCode=check.YeelightLan?0:2;}catch{Environment.ExitCode=3;}return;}
 if(args.Length==1 && args[0]=="--check-lan"){Environment.ExitCode=RouterStatus.Check();return;}
 var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
 if(args.Length==1&&args[0]=="--preview"){try{new Tray(true).Preview();}catch(Exception e){File.WriteAllText("error.txt",e.ToString());}return;}
 bool first;
 using(var mutex=new Mutex(true,@"Local\MijiaTray_1S_22",out first)){
 if(!first)return;
 if(args.Length==1&&args[0]=="--check-tray")traceEnd=DateTime.UtcNow.AddMinutes(2);
 var panel=new Tray(false);panel.StartFirstGen();app.Run();GC.KeepAlive(panel);
 }
 }
}
