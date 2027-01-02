using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using System.Threading.Tasks;
partial class Tray{
 [DllImport("user32.dll")]static extern IntPtr GetDC(IntPtr w);
 [DllImport("user32.dll")]static extern int ReleaseDC(IntPtr w,IntPtr dc);
 [DllImport("gdi32.dll")]static extern uint GetPixel(IntPtr dc,int x,int y);
 static int SamplePrimary(){
   var r=System.Windows.Forms.Screen.PrimaryScreen.Bounds;
   IntPtr dc=GetDC(IntPtr.Zero);if(dc==IntPtr.Zero)return -1;
   int sum=0,count=0;
   try{for(int j=1;j<=4;j++)for(int i=1;i<=6;i++){
     uint v=GetPixel(dc,r.Left+i*r.Width/7,r.Top+j*r.Height/5);
     if(v==uint.MaxValue)continue;
     sum+=(int)((v&255)*30+((v>>8)&255)*59+((v>>16)&255)*11);count++;
   }}finally{ReleaseDC(IntPtr.Zero,dc);}
   return count==0?-1:sum/count/255;
 }
 static int SolarMinute(DateTime d,Config c,bool sunset){
   double rad=Math.PI/180,n=2*Math.PI*(d.DayOfYear-1)/365;
   double decl=.006918-.399912*Math.Cos(n)+.070257*Math.Sin(n)-.006758*Math.Cos(2*n)+.000907*Math.Sin(2*n)-.002697*Math.Cos(3*n)+.00148*Math.Sin(3*n);
   double eq=229.18*(.000075+.001868*Math.Cos(n)-.032077*Math.Sin(n)-.014615*Math.Cos(2*n)-.040849*Math.Sin(2*n));
   double lat=c.Latitude*rad,cos=Math.Cos(90.833*rad)/(Math.Cos(lat)*Math.Cos(decl))-Math.Tan(lat)*Math.Tan(decl);
   if(Math.Abs(cos)>1)return -1;
   return ((int)Math.Round(720-4*c.Longitude-eq+TimeZoneInfo.Local.GetUtcOffset(d).TotalMinutes+(sunset?4:-4)*Math.Acos(cos)/rad)+2880)%1440;
 }
 static Preset LevelAt(Config c,int minute){
   int a=minute/60,b=(a+1)%24,f=minute%60;
   return new Preset("",(c.Levels[a]*(60-f)+c.Levels[b]*f+30)/60,((c.ColorsK[a]*(60-f)+c.ColorsK[b]*f+1500)/3000)*50);
 }
 bool locked,unlockLight;
 int fadeNext;
 Preset beforeMovie;
 long lastRest,skipAuto,adaptAt;
 DateTime dawnDate;
 Window idleBox;
 long extraIdle;
 void WarnIdle(){
   if(idleBox!=null||test||!cfg.Osd)return;
   var area=SystemParameters.WorkArea;
   var w=idleBox=new Window{Topmost=true,ShowActivated=false,ShowInTaskbar=false,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,
     Left=area.Right-324,Top=area.Bottom-86,Width=308,Height=62,Background=baseBg};
   var row=new DockPanel{Margin=new Thickness(10)};
   Action close=()=>{if(idleBox==w){idleBox=null;w.Close();}};
   Right(row,Btn("+30 min",()=>{extraIdle=1800000;close();}));
   row.Children.Add(Text(englishUI?"Still here?   ·   AFK":"Я здесь   ·   ещё 30 мин",14,ink,true));
   w.Content=row;w.Closed+=delegate{idleBox=null;};w.Show();
   var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(15)};
   timer.Tick+=delegate{timer.Stop();close();};timer.Start();
 }
 void StartPlus(){
   SystemEvents.SessionSwitch+=(s,e)=>Dispatcher.BeginInvoke(new Action(()=>{
     if(e.Reason==SessionSwitchReason.SessionLock){
       if(idleBox!=null)idleBox.Close();locked=true;unlockLight=online&&lit&&cfg.LockOff;
       if(unlockLight){ResetSession();Adjust(new Preset("",0,ct));}
     }else if(e.Reason==SessionSwitchReason.SessionUnlock){
       if(!test&&!quitting)KeysInstall();
       locked=false;day.LastActive=ticks.ElapsedMilliseconds;
       if(cfg.LockOff&&unlockLight&&online&&!lit)Adjust(new Preset("",br,ct));
       unlockLight=false;
     }
   }));
   Application.Current.SessionEnding+=(s,e)=>{
     if(!cfg.ExitOff||!online||!lit||busy)return;
     try{Task.Run(()=>{if(cfg.YeelightLan)Yeelight.State(1,false);else Lamp.State(1,false);}).Wait(1200);}catch{}
   };
   if(cfg.CheckUpdates)Task.Run(async delegate{
     string version=await Latest();if(version!=null)await Dispatcher.InvokeAsync(new Action(()=>NotifyLight("Mijia Tray "+version,true)));
   });
 }
 async Task<string> Latest(){
   try{
     using(var wc=new System.Net.WebClient()){
       wc.Headers["User-Agent"]="MijiaTray";
       string raw=await wc.DownloadStringTaskAsync("https://api.github.com/repos/zetzet44552178-afk/MijiaTray/releases/latest");
       var v=Convert.ToString(new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Dictionary<string,object>>(raw)["tag_name"]).TrimStart('v');
       return new Version(v)>typeof(Tray).Assembly.GetName().Version?v:null;
     }
   }catch{return null;}
 }
 void MoreRules(bool full,bool media,bool playing){
   var now=DateTime.Now;long ms=ticks.ElapsedMilliseconds;int minute=now.Hour*60+now.Minute;
   if(cfg.Breaks&&ms-lastRest>=cfg.Rest*60000L&&!full){NotifyLight(L("Время для перерыва"),true);lastRest=ms;}
   if(locked||day.Target!=null||day.IdleBase!=null||day.Slept||ms<skipAuto)return;
   int rise=cfg.Sun?SolarMinute(now,cfg,false):cfg.Rise;
   int elapsed=minute-rise;
   if(cfg.Dawn&&rise>=0&&elapsed>=0&&elapsed<cfg.RiseLength){
     if(elapsed==0&&dawnDate!=now.Date)dawnDate=now.Date;
     if(dawnDate==now.Date){Adjust(new Preset("",1+elapsed*79/cfg.RiseLength,2700+elapsed*1800/cfg.RiseLength));return;}
   }
   if(!lit){beforeMovie=null;return;}
   if(full&&media&&!playing&&cfg.Cinema){
     if(beforeMovie==null){beforeMovie=new Preset("",br,ct);Adjust(new Preset("",Math.Min(br,10),Math.Min(ct,3000)));}
     return;
   }
   if(beforeMovie!=null){var prior=beforeMovie;beforeMovie=null;Adjust(prior);return;}
   var p=cfg.DayPlan?LevelAt(cfg,minute):new Preset("",br,ct);
   if(cfg.Sun&&!cfg.DayPlan){
     int set=SolarMinute(now,cfg,true);
     if(rise>=0&&set>=0)p.T=minute>=rise&&minute<set?4700:3000;
   }
   if(cfg.Adapt&&ms>=adaptAt){
     adaptAt=ms+15000;int sample=SamplePrimary();
     if(sample>=0){int goal=Limit(15+sample*3/4,Low,High);if(Math.Abs(goal-br)>5)p.B=br+Limit(goal-br,-5,5);else p.B=br;}
   }else if(cfg.Adapt)p.B=br;
   p.B=Limit(p.B,Low,High);
   if(cfg.DayPlan||cfg.Sun||cfg.Adapt)Adjust(p);
 }
 static bool GamePath(string file){
   return file!=null&&new[]{"\\steamapps\\common\\","\\Epic Games\\","\\XboxGames\\","\\Riot Games\\","\\GOG Galaxy\\Games\\"}.Any(s=>file.IndexOf(s,StringComparison.OrdinalIgnoreCase)>=0);
 }
 static bool InGame(){
   try{uint id;GetWindowThreadProcessId(GetForegroundWindow(),out id);using(var p=System.Diagnostics.Process.GetProcessById((int)id))return GamePath(p.MainModule.FileName);}
   catch{return false;}
 }
 static string LogFile(){return System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"usage.tsv");}
 DateTime sampled;
 void Stat(bool ok){
   if(test)return;var utc=DateTime.UtcNow;
   if((utc-sampled).TotalSeconds<10&&ok)return;sampled=utc;
   try{
     string path=LogFile();
     if(File.Exists(path)&&new FileInfo(path).Length>2000000)File.WriteAllLines(path,File.ReadAllLines(path).Reverse().Take(12000).Reverse());
     File.AppendAllText(path,utc.Ticks+"\t"+(ok?(lit?br:0):-1)+"\n");
   }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 void Report(StackPanel page){
   int[] brightness=new int[24],count=new int[24],errors=new int[24];
   double duration=0,energy=0;long prev=0;int last=0;
   try{foreach(var line in File.ReadLines(LogFile())){
     var a=line.Split('\t');long stamp;int value;
     if(a.Length!=2||!long.TryParse(a[0],out stamp)||!int.TryParse(a[1],out value))continue;
     int k=(int)((DateTime.UtcNow.Ticks-stamp)/TimeSpan.TicksPerHour);if(k<0||k>23)continue;
     double dt=(stamp-prev)/(double)TimeSpan.TicksPerHour;
     if(last>0&&dt>0&&dt<.025){duration+=dt;energy+=dt*last/100*cfg.Watts;}
     if(value<0)errors[23-k]++;else{brightness[23-k]+=value;count[23-k]++;}
     prev=stamp;last=value;
   }}catch(IOException){}catch(UnauthorizedAccessException){}
   page.Children.Add(Text(duration.ToString("0.00")+" h     ·     ≈ "+energy.ToString("0.0")+" Wh",19,accent,true));
   var bars=new System.Windows.Controls.Primitives.UniformGrid{Columns=24,Rows=1,Height=118,Margin=new Thickness(0,8,0,8)};
   for(int i=0;i<24;i++){
     int b=brightness[i]/Math.Max(1,count[i]);
     bars.Children.Add(new Border{VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(1),CornerRadius=new CornerRadius(3),Height=b+4,Background=errors[i]>0?Brushes.Salmon:count[i]>0?accent:card,ToolTip=(23-i)+" h · "+b+" % · "+errors[i]+" ×"});
   }
   page.Children.Add(bars);
 }
}
