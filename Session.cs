using System;
using System.Linq;
using System.Windows.Threading;
partial class Tray{
 sealed class Light {
   public bool On;
   public int B,T;
 }
 Light undo,brief;
 long briefEnd,groupEnd,sleepEnd;
 bool recorded,precise,exact,afterOff;
 int Low {get{return cfg.Bounded?cfg.Bottom:1;}}
 int High {get{return cfg.Bounded?cfg.Top:100;}}
 int BStep {get{return precise?1:cfg.Step;}}
 int KStep {get{return precise?50:cfg.Kelvin;}}
 Light Current(){return new Light{On=lit,B=br,T=ct};}
 static int Tone(int b){
   return b<=10?2700+10*b:b<=25?2800+(b-10)*400/15:b<=50?3200+(b-25)*32:3000+b*20;
 }
 static bool NightHour(int h){return h<7;}
 void Record(){
   long now=ticks.ElapsedMilliseconds;
   if((chord?!recorded:now>=groupEnd)||brief!=null)undo=brief??Current();
   if(chord)recorded=true;
   groupEnd=now+800;
   afterOff=false;
   brief=null;
 }
 void ResetSession(){
   undo=null;recorded=false;groupEnd=0;brief=null;afterOff=false;
   sleepEnd=0;powerOwner=null;
 }
 void RestoreLight(Light p){
   if(p==null||!online)return;
   powerOwner=null;brief=null;rememberPending=false;afterOff=false;
   automatic=true;
   try{
     if(lit||p.On){
       if(!lit||br!=p.B)Queue(2,p.B);
       if(ct!=p.T)Queue(3,p.T);
       if(!p.On){
         if(pending.Count==0&&!busy)Queue(1,false);
         else afterOff=true;
       }
     }
   }finally{automatic=false;}
   PaintState();
 }
 void UndoSession(){
   if(!online||undo==null){NotifyLight(online?L("Нет изменений"):L("Нет связи"),true);return;}
   var p=undo;undo=null;groupEnd=0;recorded=false;
   Manual();RestoreLight(p);
   if(p.On){rememberPending=true;ConfirmManual();}
   NotifyLight(L("Отмена"),false);
 }
 void Temporary(){
   if(!online){NotifyLight(L("Нет связи"),true);return;}
   if(brief!=null){RestoreLight(brief);NotifyLight(null,false);return;}
   Manual();brief=Current();undo=brief;briefEnd=ticks.ElapsedMilliseconds+cfg.LightSeconds*1000L;
   rememberPending=false;powerOwner=null;afterOff=false;
   Adjust(new Preset("",High,ct));
   NotifyLight(cfg.LightSeconds+L(" с"),false);
   PaintState();
 }
 readonly DispatcherTimer countdown=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
 void Countdown(long now){
   if(sleepEnd>0&&now>=sleepEnd){
     sleepEnd=0;brief=null;
     if(online&&lit){powerOwner=null;afterOff=false;Manual();Adjust(new Preset("",0,ct));}
   }
   if(brief!=null&&now>=briefEnd){
     if(online)RestoreLight(brief);
     else if(now>briefEnd+15000)brief=null;
   }
   if(IsVisible&&brief!=null)PaintTools();
 }
 void Alternate(){
   if(!online||cfg.Modes.Count<2){NotifyLight(online?L("Нужно два профиля"):L("Нет связи"),true);return;}
   var a=cfg.Modes.ElementAtOrDefault(cfg.FavoriteA)??cfg.Modes[0];
   var b=cfg.Modes.ElementAtOrDefault(cfg.FavoriteB)??cfg.Modes[1];
   if(a==b)b=cfg.Modes.First(m=>m!=a);
   var p=lit&&br==Limit(a.B,Low,High)&&ct==a.T?b:a;
   Apply(p);NotifyLight(p.Name,false);
 }
 void StoreFavorite(){
   if(!online||!lit||options!=null){NotifyLight(L("Сначала включите свет"),true);return;}
   var found=cfg.Modes.FirstOrDefault(m=>m.B==br&&m.T==ct);
   if(found!=null){NotifyLight(L("Уже есть · ")+found.Name,true);return;}
   if(cfg.Modes.Count>=100){NotifyLight(L("Лимит профилей"),true);return;}
   var p=new Preset(L("Свет ")+(cfg.Modes.Count+1),br,ct);
   cfg.Modes.Add(p);
   try{if(!test)SaveConfig(cfg);}
   catch{cfg.Modes.Remove(p);NotifyLight(L("Ошибка сохранения"),true);return;}
   Build();if(!test)Backdrop();NotifyLight(L("Сохранён · ")+p.Name,true);
 }
 const string Commands="CVTFE";
 void Quick(int slot){
   hold.Stop();
   switch(Commands[slot]){
     case 'C':UndoSession();break;
     case 'V':Alternate();break;
     case 'T':Temporary();break;
     case 'F':StoreFavorite();break;
     case 'E':ToggleDial();break;
   }
 }
}
