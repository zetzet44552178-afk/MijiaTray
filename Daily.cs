using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Threading;

// One decision per tick. The saved baseline belongs to the manual session.
sealed class Daily {
 public Preset GameBase,IdleBase,Target;
 public string Suppressed="",Foreground="";
 public long Remaining=long.MaxValue;
 public int Cool;
 public DateTime SkipNight=DateTime.MinValue;
 public bool IgnoreGame,Slept;
 public long LastTouch=-1,LastActive=-1;
 public static DateTime Night(DateTime now){return now.AddHours(-7).Date;}
 public void Touch(DateTime now,long ms,bool playing){
   SkipNight=now.Hour>=7&&now.Hour<20?DateTime.MinValue:Night(now);IgnoreGame=playing;
   Suppressed=Foreground;Target=GameBase=IdleBase=null;Cool=0;Slept=false;LastTouch=ms;
 }
 public static bool Match(string list,string name){
   return !String.IsNullOrWhiteSpace(name)&&list.Split(',').Any(x=>
     String.Equals(x.Trim(),name,StringComparison.OrdinalIgnoreCase)||
     String.Equals(x.Trim(),name+".exe",StringComparison.OrdinalIgnoreCase));
 }
 // Null means keep the current state. Brightness zero means power off.
 public Preset Next(Config c,DateTime now,long ms,long idle,bool playing,bool full,bool on,int b,int t,string exe="",bool media=false,long bonus=0){
   if(!string.Equals(exe,Foreground,StringComparison.OrdinalIgnoreCase))IgnoreGame=false;
   Foreground=exe??"";
   if(!string.Equals(Suppressed,Foreground,StringComparison.OrdinalIgnoreCase))Suppressed="";
   var app=c.FollowApps&&Foreground!=""?c.Modes.LastOrDefault(m=>!string.IsNullOrWhiteSpace(m.App)&&Match(m.App,Foreground)):null;
   var saved=new Preset("",b,t);
   long inputIdle=idle;
   if(LastTouch>=0)idle=Math.Min(idle,Math.Max(0,ms-LastTouch));
   if(full||playing||media)LastActive=ms;
   if(LastActive>=0)idle=Math.Min(idle,Math.Max(0,ms-LastActive));
   if(!playing)IgnoreGame=false;
   Remaining=c.IdleOff&&on?c.IdleMinutes*60000L+bonus-idle:long.MaxValue;
   if(!on){
     if(!Slept){Target=IdleBase=GameBase=null;Cool=0;return null;}
     if(!c.IdleOff||!c.WakeIdle){Slept=false;IdleBase=null;return null;}
     if(inputIdle<10000){Slept=false;var wake=IdleBase;IdleBase=null;return wake;}
     return null;
   }
   if(Slept){Slept=false;IdleBase=null;}
   long limit=c.IdleMinutes*60000L+bonus;
   if(c.IdleOff&&!full&&!playing&&idle>=limit){
     IdleBase=IdleBase??saved;Slept=true;return new Preset("",0,t);
   }
   if(c.IdleOff&&c.DimIdle&&!full&&!playing&&idle>=limit-300000){
     if(IdleBase==null&&b>10){IdleBase=saved;return new Preset("",10,t);}
     return null;
   }
   if(IdleBase!=null){var prior=IdleBase;IdleBase=null;return prior;}
   if(app==null&&c.AutoGame&&playing&&c.Modes.Count>0)app=c.Modes[0];
   if(app!=null&&!IgnoreGame&&!(Suppressed!=""&&string.Equals(Suppressed,Foreground,StringComparison.OrdinalIgnoreCase))){
     if(Target==app)return null;
     GameBase=GameBase??saved;Target=app;
     return app;
   }
   Target=null;
   if(GameBase!=null){var prior=GameBase;GameBase=null;return prior;}
   var night=Night(now);var elapsed=(now-night.AddHours(20)).TotalMinutes;
   if(c.Evening&&elapsed>=0&&SkipNight!=night){
     if(Cool==0)Cool=t;
     int target=Math.Min(Cool,3000);
     int temp=Cool-(int)Math.Round((Cool-target)*Math.Min(1,elapsed/120)/50)*50;
     temp=Math.Max(target,temp);
     if(elapsed>=120)temp=target;
     if(temp!=t)return new Preset("",b,temp);
   }else if(Cool!=0){int old=Cool;Cool=0;if(old!=t)return new Preset("",b,old);}
   return null;
 }
}

partial class Tray {
 [StructLayout(LayoutKind.Sequential)]struct InputAge {public uint size,time;}
 [DllImport("user32.dll")]static extern bool GetLastInputInfo(ref InputAge input);
 readonly Daily day=new Daily();
 bool automatic,rememberPending;
 readonly DispatcherTimer saveManual=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};
 bool Playing(){return Daily.Match(cfg.Games,CurrentExe());}
 string CurrentExe(){
   if(test)return "";
   try{
     uint id;GetWindowThreadProcessId(GetForegroundWindow(),out id);
     using(var p=Process.GetProcessById((int)id))return p.ProcessName;
   }catch(ArgumentException){}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
   return "";
 }
 void Manual(){
   if(test||automatic)return;
   if((cfg.FollowApps||cfg.AutoGame)&&!IsVisible)day.Foreground=CurrentExe();
   skipAuto=ticks.ElapsedMilliseconds+3600000;beforeMovie=null;
   day.Touch(DateTime.Now,ticks.ElapsedMilliseconds,cfg.AutoGame&&Daily.Match(cfg.Games,day.Foreground));
 }
 void StoreManual(){
   saveManual.Stop();
   if(!test&&(cfg.Learn||cfg.Remember&&cfg.LastB>0))try{SaveConfig(cfg);}catch(System.IO.IOException){}catch(UnauthorizedAccessException){}
 }
 void ConfirmManual(){
   if(!rememberPending||pending.Count!=0)return;
   rememberPending=false;
   if(!(cfg.Remember||cfg.Learn)||!lit)return;
   cfg.Note(DateTime.Now,br,ct);
   if(cfg.Remember){cfg.LastB=br;cfg.LastT=ct;}saveManual.Stop();if(!test)saveManual.Start();
 }
 void Adjust(Preset p){
   if(lit&&p.B==br&&p.T==ct)return;
   automatic=true;
   try{
     if(p.Fade>0)fadeNext=p.Fade;
     if(p.B==0){Queue(1,false);return;}
     if(!lit||p.B!=br)Queue(2,p.B);
     if(p.T!=ct)Queue(3,p.T);
   }finally{automatic=false;}
 }
 readonly Activity activity=new Activity();
 bool warned;
 void DailyTick(){
   var info=new InputAge{size=8};
   if(cfg.IdleOff&&!GetLastInputInfo(ref info))return;
   long idle=unchecked((uint)Environment.TickCount-info.time);
   string exe=cfg.AutoGame||cfg.FollowApps||cfg.IdleOff?CurrentExe():"";
   bool full=(cfg.IdleOff||cfg.Cinema)&&FullGame();
   bool media=(cfg.SmartIdle&&cfg.IdleOff||cfg.Cinema)&&activity.Active();
   bool playing=Daily.Match(cfg.Games,exe)||cfg.AutoGames&&InGame();
   var p=day.Next(cfg,DateTime.Now,ticks.ElapsedMilliseconds,idle,playing,full,lit,br,ct,exe,cfg.SmartIdle&&media,extraIdle);
   if(!lit||!cfg.IdleOff)extraIdle=0;
   if(day.Remaining>60000)warned=false;
   if(cfg.IdleWarning&&day.Remaining>0&&day.Remaining<=60000&&(!warned||day.Remaining<=10000)){
     if(!warned)WarnIdle();
     NotifyLight(L("Свет погаснет через ")+((day.Remaining+999)/1000)+L(" с"),true);warned=true;
   }
   if(p!=null)Adjust(p);else MoreRules(full,activity.Video,playing);
 }
}
