using System.Collections.Generic;

public class Preset {
 public string At="",App="",Icon=""; public int Fade; public string Name; public int B,T;
 public Preset(){}
 public Preset(string n,int b,int t){Name=n;B=b;T=t;}
}
public class HourLevels {
 public int DateKey,Count,SumB,SumT,RecentB,RecentT;
}
public class Config {
 public bool English,LockOff,ExitOff,Cinema,Adapt,Sun,DayPlan,Dawn,Breaks,AutoGames,CheckUpdates;
 public int Rise=420,RiseLength=30,Rest=60,Fade=0,Watts=5;
 public double Latitude=55.75,Longitude=37.62;
 public string QuickKeys="CVTFE",Peers="";
 public int[] Levels={18,12,10,10,10,20,35,55,70,80,85,90,90,90,90,85,80,75,65,55,45,35,25,20};
 public int[] ColorsK={2800,2800,2700,2700,2700,3000,3500,4000,4500,4800,4900,5000,5000,4900,4800,4700,4500,4300,4000,3800,3500,3200,3000,2900};
 public bool Learn;
 public HourLevels[] Hours;
 public void Note(System.DateTime time,int b,int t){
   if(!Learn)return;
   if(Hours==null||Hours.Length!=24)Hours=new HourLevels[24];
   var h=Hours[time.Hour]??(Hours[time.Hour]=new HourLevels());
   int key=time.Year*10000+time.Month*100+time.Day;
   if(h.DateKey==key){h.SumB-=h.RecentB;h.SumT-=h.RecentT;}
   else{
     if(h.Count>=28){h.SumB-=h.SumB/h.Count;h.SumT-=h.SumT/h.Count;h.Count--;}
     h.Count++;h.DateKey=key;
   }
   h.SumB+=b;h.SumT+=t;h.RecentB=b;h.RecentT=t;
 }
 public Preset Suggestion(int hour){
   if(!Learn||Hours==null||Hours.Length!=24)return null;
   var h=Hours[hour];
   if(h==null||h.Count<7||h.Count>28)return null;
   int b=h.SumB/h.Count,t=(h.SumT/h.Count+25)/50*50;
   if(b<1||b>100||t<2700||t>6500)return null;
   return new Preset("Около "+hour.ToString("00")+":00",b,t);
 }
 public string Local="10.10.1.2",Host="10.10.1.1";
 public bool CapsWheel=true,DoubleCaps,Shortcuts=true,Precise=true,KeepOverlay=true,GameOverlay=true;
 public bool SmartIdle=true,IdleWarning=true,FollowApps,WarmDim,NightGuard,Bounded;
 public int Bottom=5,Top=80,LightSeconds=30,FavoriteA=0,FavoriteB=1;
 public bool AutoGame,Evening,IdleOff,WakeIdle,DimIdle,Remember=true;
 public string Games="cs2.exe, dota2.exe, valorant-win64-shipping.exe, r5apex.exe, tslgame.exe, fortniteclient-win64-shipping.exe";
 public int IdleMinutes=90,LastB,LastT;
 public int Theme=0,Step=5,Kelvin=100;
 public bool AutoRestoreLan=false; public bool YeelightLan=false; public bool Animate=true,Reconnect=false;
 public bool StopFlows=true;
 public int[] Keys={4164,4179,4161,4184,4186};
 public bool ProfileKeys=true,RestoreLock=true,Osd=true,KeepPower=false;
 public int Repeat=100,Boost=2,BoostAfter=1000,Position=3,Scale=100,Alpha=95;
 public bool HideGame=false,Automation=false,HasReading=false;
 public int[] Extra={4177,4183};
 public string Exclude="";
 public List<Preset> Modes=new List<Preset>{new Preset("Игры",65,4000),new Preset("Работа",100,5000),new Preset("Вечер",35,3000),new Preset("Ночь",5,2700)};
}
