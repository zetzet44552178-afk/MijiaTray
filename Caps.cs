using System;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Linq;
partial class Tray{
 const int CapsFlag=4096, CapsVK=20, First=150;
 readonly DispatcherTimer capsTimer=new DispatcherTimer(DispatcherPriority.Input){Interval=TimeSpan.FromMilliseconds(15)};
 readonly Stopwatch ticks=Stopwatch.StartNew();
 readonly bool[] reserved=new bool[11];
 bool chord,used,paused,oldLock,except;
 readonly HoldRepeat hold=new HoldRepeat();

 [DllImport("user32")]static extern short GetKeyState(int key);
 [DllImport("user32")]static extern void keybd_event(byte key,byte scan,uint flag,UIntPtr extra);
 [DllImport("user32")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint id);
 static bool Down(int key){return GetAsyncKeyState(key)<0;}
 static bool Locked(){return (GetKeyState(CapsVK)&1)!=0;}
 bool Excluded(){
 if(string.IsNullOrWhiteSpace(cfg.Exclude))return false;
 try{
 uint pid;GetWindowThreadProcessId(GetForegroundWindow(),out pid);
 using(var p=Process.GetProcessById((int)pid)){
 string name=p.ProcessName;
 return cfg.Exclude.Split(',').Any(x=>string.Equals(x.Trim(),name,StringComparison.OrdinalIgnoreCase)||string.Equals(x.Trim(),name+".exe",StringComparison.OrdinalIgnoreCase));
 }}catch{return true;}
 }
 int repeatSlot;
 static int SlotAction(int i){return i==9?4:i==10?3:i;}
 int Letter(int i){return i>=9?cfg.Extra[i-9]&255:i<5?cfg.Keys[i]&255:49+i-5;}
 bool EnabledSlot(int i){
   if(i<5)return (cfg.Keys[i]&CapsFlag)!=0;
   if(i<9)return cfg.ProfileKeys&&i-5<cfg.Modes.Count;
   return cfg.Extra[i-9]!=0&&!cfg.Keys.Contains(cfg.Extra[i-9]);
 }
 void InitCaps(){
 oldLock=Locked();
 capsTimer.Tick+=delegate{PollCaps();};
 }
 void StartChord(){
 chord=true;used=false;except=Excluded();
 string conflict="";
 for(int i=0;i<reserved.Length;i++){
 if(except&&(!cfg.KeepPower||i!=0))continue;
 if(!EnabledSlot(i))continue;
 int key=Letter(i);
 if(Down(key))continue;
 reserved[i]=RegisterHotKey(hwnd,First+i,0x4000,key);
 if(!reserved[i])conflict+=" "+(char)key;
 }
 if(conflict!="")NotifyLight("Заняты клавиши"+conflict,true);
 }
 void EndChord(bool restore){
 for(int i=0;i<reserved.Length;i++)if(reserved[i]){UnregisterHotKey(hwnd,First+i);reserved[i]=false;}
 chord=false;hold.Stop();
 if(restore&&used&&cfg.RestoreLock&&!Down(CapsVK)&&Locked()!=oldLock){
 // Restore only the Caps Lock switch after a completed lamp chord.
 keybd_event(CapsVK,0x3a,0,UIntPtr.Zero);
 keybd_event(CapsVK,0x3a,2,UIntPtr.Zero);
 }
 used=false;
 }
 void PollCaps(){
 if(!Down(CapsVK)){
 if(chord)EndChord(true);
 oldLock=Locked();return;
 }
 if(options!=null&&options.IsActive||paused||quitting)return;
 if(!chord)StartChord();
 int repeating=hold.Action;
 if(repeating<1)return;
 if(!Down(Letter(repeatSlot))){hold.Stop();return;}
 if(!online || (repeating==1 && br>=100) || (repeating==2 && br<=1)
    || (repeating==3 && ct>=6500) || (repeating==4 && ct<=2700)){
   hold.Stop();return;
 }
 if(hold.Take(ticks.ElapsedMilliseconds,cfg.Repeat,cfg.Boost,cfg.BoostAfter))Trigger(repeating);
 }
 void Trigger(int i){
 if(!online){if(i==0){ActionKey(0);NotifyLight("Подключение…",true);}else{Later(1);NotifyLight("Нет связи",true);}return;}
 string title=null;
 if(i<5)ActionKey(i);
 else if(i-5<cfg.Modes.Count){var p=cfg.Modes[i-5];title=p.Name;Apply(p);}
 NotifyLight(title,false);
 }
 void Hot(int id){
 if(paused||quitting)return;
 int i=id-First;
 if(i>=0&&i<reserved.Length&&chord&&reserved[i]){
 used=true;repeatSlot=i;i=SlotAction(i);hold.Start(i,ticks.ElapsedMilliseconds);
 Trigger(i);return;
 }
 i=id-81;
 if(i>=0&&i<5&&(cfg.Keys[i]&CapsFlag)==0&&(!Excluded()||i==0&&cfg.KeepPower))Trigger(i);
 }
 void PauseKeys(){paused=!paused;KeysInstall();}
 Window osd;
 readonly DispatcherTimer hideOsd=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(1200)};
 [DllImport("user32")]static extern bool GetWindowRect(IntPtr h,out Box r);
 bool FullGame(){
   IntPtr h=GetForegroundWindow();Box r;
   if(h==IntPtr.Zero||h==hwnd||!GetWindowRect(h,out r))return false;
   var b=System.Windows.Forms.Screen.FromHandle(h).Bounds;
   return r.l<=b.Left&&r.t<=b.Top&&r.r>=b.Right&&r.b>=b.Bottom;
 }
 void NotifyLight(string title,bool error){
 if(!cfg.Osd||cfg.HideGame&&(FullGame()||Excluded()))return;

 if(osd==null){
 osd=new Window{WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.Transparent,ShowActivated=false,ShowInTaskbar=false,Topmost=true,ResizeMode=ResizeMode.NoResize,Width=254,Height=78,Focusable=false,IsHitTestVisible=false};
 osd.SourceInitialized+=delegate{
 var h=new WindowInteropHelper(osd).Handle;
 SetWindowLong(h,-20,GetWindowLong(h,-20)|0x080000a0);
 };
 hideOsd.Tick+=delegate{hideOsd.Stop();if(!cfg.Animate){osd.Hide();return;}
 var fade=new System.Windows.Media.Animation.DoubleAnimation(osd.Opacity,0,TimeSpan.FromMilliseconds(140));
 fade.Completed+=delegate{if(!hideOsd.IsEnabled)osd.Hide();};osd.BeginAnimation(OpacityProperty,fade);};
 }

 var box=new StackPanel{Margin=new Thickness(16,12,16,10)};
 box.LayoutTransform=new ScaleTransform(cfg.Scale/100.0,cfg.Scale/100.0);
 osd.Width=254*cfg.Scale/100.0;osd.Height=78*cfg.Scale/100.0;
 var row=new DockPanel();
 var icon=Glyph("\uE706",17,C("#FFCA78"));icon.Margin=new Thickness(0,0,10,0);row.Children.Add(icon);
 row.Children.Add(Text(error?title:(title==null?"":title+"  ·  ")+(lit?br+" %    "+ct+" К":"Выключена"),15,Brushes.White,true));
 box.Children.Add(row);
 var bar=new Grid{Margin=new Thickness(0,11,0,0)};
 bar.Children.Add(new Border{Background=C("#555963"),Height=5,CornerRadius=new CornerRadius(3)});
 bar.Children.Add(new Border{Background=C("#FFCA78"),Width=lit?br*2.22:0,Height=5,HorizontalAlignment=HorizontalAlignment.Left,CornerRadius=new CornerRadius(3)});
 box.Children.Add(bar);
 osd.Content=new Border{Child=box,CornerRadius=new CornerRadius(14),Background=C("#F022252C")};
 if(test)return;
 bool fresh=!osd.IsVisible;
 osd.BeginAnimation(OpacityProperty,null);osd.Opacity=cfg.Alpha/100.0;
 if(fresh){osd.Opacity=0;osd.Show();}
 var area=System.Windows.Forms.Screen.FromHandle(GetForegroundWindow()).WorkingArea;
 for(int k=0;k<2;k++){
 var tr=PresentationSource.FromVisual(osd).CompositionTarget.TransformToDevice;
 int w=(int)(osd.Width*tr.M11),h=(int)(osd.Height*tr.M22);
 int x=cfg.Position>=2?area.Right-w-24:area.Left+(area.Width-w)/2;
 int y=cfg.Position%2==0?area.Top+32:area.Bottom-h-38;
 SetWindowPos(new WindowInteropHelper(osd).Handle,new IntPtr(-1),x,y,w,h,16);
 }
 osd.Opacity=cfg.Alpha/100.0;
 if(fresh&&cfg.Animate)osd.BeginAnimation(OpacityProperty,new System.Windows.Media.Animation.DoubleAnimation(0,osd.Opacity,TimeSpan.FromMilliseconds(110)));
 hideOsd.Stop();hideOsd.Start();
 }
 [DllImport("user32")]static extern int GetWindowLong(IntPtr h,int index);
 [DllImport("user32")]static extern int SetWindowLong(IntPtr h,int index,int value);
}
