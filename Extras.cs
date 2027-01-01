using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Windows.Threading;
using System.Globalization;
using System.Collections.Generic;
partial class Tray {
 static void Upgrade(Config c){
   if(!c.HasReading&&!c.Modes.Any(x=>x.Name=="Чтение"))c.Modes.Add(new Preset("Чтение",55,3500));
   c.HasReading=true;
 }
 static bool KeyValid(int k){
   int v=k&255;
   return k==0||((k>>8)==16&&(v>=65&&v<=90||v>=112&&v<=122))||
    ((k>>8)>0&&(k>>8)<=7&&(k&768)!=0&&(v>=48&&v<=90||v>=96&&v<=135));
 }
 static void Validate(Config c){
   if(c==null||c.QuickKeys==null||c.QuickKeys.Length!=5||c.QuickKeys.Any(k=>k<'A'||k>'Z')||c.QuickKeys.Distinct().Count()!=5||
    c.Levels==null||c.Levels.Length!=24||c.Levels.Any(x=>x<1||x>100)||c.ColorsK==null||c.ColorsK.Length!=24||c.ColorsK.Any(x=>x<2700||x>6500)||
    c.Rise<0||c.Rise>=1440||c.RiseLength<1||c.RiseLength>180||c.Rest<1||c.Rest>360||c.Watts<1||c.Watts>200||c.Fade<0||c.Fade>3000||
    c.Latitude>89||c.Latitude< -89||c.Longitude>180||c.Longitude< -180||c.Peers==null||c.Peers.Length>300||
    c.Bottom<1||c.Top>100||c.Bottom>=c.Top||c.LightSeconds<5||c.LightSeconds>600||
    c.FavoriteA<0||c.FavoriteB<0||c.FavoriteA>99||c.FavoriteB>99||c.Games==null||c.Games.Length>2048||c.IdleMinutes<10||c.IdleMinutes>720||
    (c.LastB!=0&&(c.LastB<1||c.LastB>100||c.LastT<2700||c.LastT>6500))||c.Keys==null||c.Keys.Length!=5||c.Extra==null||c.Extra.Length!=2||c.Extra.Any(k=>k!=0&&(k>>8)!=16)
    ||c.Keys.Concat(c.Extra).Any(k=>!KeyValid(k))||c.Keys.Concat(c.Extra).Where(k=>k!=0).GroupBy(k=>k).Any(g=>g.Count()>1)
    ||c.Modes==null||c.Modes.Count>100||c.Modes.Any(m=>m==null||string.IsNullOrWhiteSpace(m.Name)||m.Name.Length>64||m.Fade<0||m.Fade>3000||m.B<1||m.B>100||m.T<2700||m.T>6500||!ValidRule(m))
    ||c.Theme<0||c.Theme>2||c.Step<1||c.Step>100||c.Kelvin<1||c.Kelvin>3800||c.Repeat<60||c.Repeat>1000
    ||c.Scale<70||c.Scale>160||c.Alpha<30||c.Alpha>100||c.Position<0||c.Position>3||c.Boost<1||c.Boost>4||c.BoostAfter<300||c.BoostAfter>5000
    ||!LocalIP(c.Host)||!LocalIP(c.Local)||c.Host==c.Local||c.YeelightLan&&!HomeNetwork.Allowed(c.Host,c.Local))
     throw new Exception("Проверьте сочетания, профили, правила и диапазоны значений.");
 }
 static bool ValidRule(Preset p){
   DateTime time;
   return (string.IsNullOrEmpty(p.At)||DateTime.TryParseExact(p.At,"HH:mm",CultureInfo.InvariantCulture,DateTimeStyles.None,out time))
      && (string.IsNullOrEmpty(p.App)||p.App.Length<=100&&p.App.IndexOfAny(Path.GetInvalidFileNameChars())<0);
 }
 static Config ReadConfig(string path){
   if(new FileInfo(path).Length>524288)throw new InvalidDataException();
   string raw=File.ReadAllText(path);
   var keys=json.Deserialize<Dictionary<string,object>>(raw);
   if(keys==null||!keys.ContainsKey("Modes")||!keys.ContainsKey("Keys")||!keys.ContainsKey("Host")||!keys.ContainsKey("Local"))throw new InvalidDataException();
   var c=json.Deserialize<Config>(raw);Validate(c);return c;
 }
 static Config LoadConfig(){
   foreach(var path in new[]{file,file+".bak"})try{
     var c=ReadConfig(path);
     if(path!=file)try{File.Copy(path,file,true);}catch{}
     return c;
   }catch{}
   return new Config();
 }
 static void SaveConfig(Config c){
   Validate(c);
   File.WriteAllText(file+".tmp",json.Serialize(c));
   ReadConfig(file+".tmp");
   if(File.Exists(file))File.Replace(file+".tmp",file,file+".bak");else File.Move(file+".tmp",file);
 }
 static string Portable(Config c){
   return json.Serialize(new {c.Theme,c.Step,c.Kelvin,c.Animate,c.Keys,c.Extra,c.ProfileKeys,c.RestoreLock,c.Osd,c.Repeat,c.Boost,c.BoostAfter,c.Position,c.Scale,c.Alpha,c.HideGame,c.CapsWheel,c.DoubleCaps,c.Shortcuts,c.Precise,c.KeepOverlay,c.GameOverlay,c.Bounded,c.Bottom,c.Top,c.LightSeconds,c.FavoriteA,c.FavoriteB,
    Modes=c.Modes.Select(m=>new {m.Name,m.B,m.T,m.Icon,m.Fade}).ToArray()});
 }
 static Config ImportConfig(string raw,Config current){
   if(raw.Length>524288)throw new InvalidDataException();
   var obj=json.Deserialize<Dictionary<string,object>>(raw);
   if(!obj.ContainsKey("Keys")||!obj.ContainsKey("Modes"))throw new InvalidDataException();
   var c=json.Deserialize<Config>(Portable(json.Deserialize<Config>(raw)));
   c.Host=current.Host;c.Local=current.Local;c.YeelightLan=current.YeelightLan;c.AutoRestoreLan=current.AutoRestoreLan;
   c.Reconnect=current.Reconnect;c.HasReading=true;c.Exclude=current.Exclude;c.KeepPower=current.KeepPower;
   Validate(c);return c;
 }
 readonly DispatcherTimer ruleTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(5)};
 HashSet<string> activeApps=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 string lastMinute="";
 static string ProcessKey(string v){return v.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)?v.Substring(0,v.Length-4):v;}
 void SetupRules(){
   ruleTimer.Stop();ruleTimer.Tick-=RulesTick;activeApps.Clear();lastMinute="";
   if(test||!(cfg.Breaks||cfg.Cinema||cfg.Adapt||cfg.Dawn||cfg.Sun||cfg.DayPlan||cfg.Automation||cfg.FollowApps||cfg.IdleOff||cfg.AutoGame||cfg.Evening||day.GameBase!=null||day.IdleBase!=null||day.Cool!=0))return;
   ruleTimer.Tick+=RulesTick;ruleTimer.Start();
 }
 void RulesTick(object sender,EventArgs e){
   try{
    var now=DateTime.Now;string minute=now.ToString("yyyyMMddHHmm",CultureInfo.InvariantCulture);
    var live=new HashSet<string>(StringComparer.OrdinalIgnoreCase);Preset choice=null;
    if(cfg.Automation)foreach(var m in cfg.Modes){
      if(lastMinute!=minute&&m.At==now.ToString("HH:mm",CultureInfo.InvariantCulture))choice=m;
      if(cfg.FollowApps||string.IsNullOrWhiteSpace(m.App))continue;
      var name=ProcessKey(m.App);var list=Process.GetProcessesByName(name);
      foreach(var p in list)p.Dispose();
      if(list.Length>0){live.Add(name);if(!activeApps.Contains(name))choice=m;}
    }
    activeApps=live;lastMinute=minute;
    if(locked||!online||busy||paused||quitting||pending.Count!=0||options!=null||IsVisible||brief!=null||afterOff||chord&&!test||WaitingPower())return;
    if(choice!=null&&lit&&(day.LastTouch<0||ticks.ElapsedMilliseconds-day.LastTouch>=3600000)){
      Adjust(choice);return;
    }
    if(!test)DailyTick();
   }catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}catch(ArgumentException){}
 }
}
