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
 readonly bool[] reserved=new bool[11+Commands.Length];
 bool chord,used,paused,oldLock,except;
 bool powerWasDown,fastPower;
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
 int Letter(int i){return i>=11?cfg.QuickKeys[i-11]:i>=9?cfg.Extra[i-9]&255:i<5?cfg.Keys[i]&255:49+i-5;}
 bool EnabledSlot(int i){
   if(i>=11){
     int binding=CapsFlag|cfg.QuickKeys[i-11];
     return cfg.Shortcuts&&!cfg.Keys.Contains(binding)&&!cfg.Extra.Contains(binding);
   }
   if(i<5)return (cfg.Keys[i]&CapsFlag)!=0;
   if(i<9)return cfg.ProfileKeys&&i-5<cfg.Modes.Count;
   return cfg.Extra[i-9]!=0&&!cfg.Keys.Contains(cfg.Extra[i-9]);
 }
 void InitCaps(){
 oldLock=Locked();
 capsTimer.Tick+=delegate{PollCaps();};
 }
 // Registration can miss D when both keys land in the same polling interval.
 // Never take a movement key already held before Caps, or a modified shortcut.
 void FirstPower(bool down,bool modified){
   if(!down||powerWasDown||modified||!chord||!reserved[0]||paused||quitting)return;
   fastPower=true;
   FireSlot(0,false);
 }
 void StartChord(){
 chord=true;used=false;except=Excluded();recorded=false;downAt=ticks.ElapsedMilliseconds;WatchCaps(true);
 string conflict="";
 bool early=false;
 for(int i=0;i<reserved.Length;i++){
 if(except&&(!cfg.KeepPower||i!=0))continue;
 if(!EnabledSlot(i))continue;
 int key=Letter(i);
 if(Down(key)){
   if(i!=0||powerWasDown)continue;
   early=true;
 }
 reserved[i]=RegisterHotKey(hwnd,First+i,0x4000,key);
 if(cfg.Precise&&(i==1||i==2||i==3||i==4||i==9||i==10))
   shifted[i]=RegisterHotKey(hwnd,ShiftFirst+i,0x4004,key);
 if(!reserved[i])conflict+=" "+(char)key;
 }
 if(early)FirstPower(true,Down(16)||Down(17)||Down(18)||Down(91)||Down(92));
 if(conflict!="")NotifyLight(L("Заняты клавиши")+conflict,true);
 }
 void EndChord(bool restore){
 WatchCaps(false);
 bool swap=Tap(restore&&chord&&!used&&!except&&!paused,downAt,ticks.ElapsedMilliseconds);
 for(int i=0;i<shifted.Length;i++)if(shifted[i]){UnregisterHotKey(hwnd,ShiftFirst+i);shifted[i]=false;}
 for(int i=0;i<reserved.Length;i++)if(reserved[i]){UnregisterHotKey(hwnd,First+i);reserved[i]=false;}
 chord=false;fastPower=false;hold.Stop();groupEnd=0;
 if(osd!=null&&osd.IsVisible){hideOsd.Stop();hideOsd.Start();}
 if(swap)Alternate();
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
 powerWasDown=EnabledSlot(0)&&Down(Letter(0));
 oldLock=Locked();return;
 }
 if(options!=null&&options.IsActive||paused||quitting)return;
 if(!chord)StartChord();
 if(fastPower&&!Down(Letter(0)))fastPower=false;
 int repeating=hold.Action;
 if(repeating<1)return;
 if(!Down(Letter(repeatSlot))){hold.Stop();return;}
 if(!online || (repeating==1 && br>=High) || (repeating==2 && br<=Low)
    || (repeating==3 && ct>=6500) || (repeating==4 && ct<=2700)){
   hold.Stop();return;
 }
 if(hold.Take(ticks.ElapsedMilliseconds,cfg.Repeat,cfg.Boost,cfg.BoostAfter)){
   precise=cfg.Precise&&Down(16);
   try{Trigger(repeating);}finally{precise=false;}
 }
 }
 void Trigger(int i){
 if(!online){if(i==0){ActionKey(0);NotifyLight(L("Подключение…"),true);}else{Later(1);NotifyLight(L("Нет связи"),true);}return;}
 string title=null;
 if(i<5)ActionKey(i);
 else if(i-5<cfg.Modes.Count){var p=cfg.Modes[i-5];title=p.Name;Apply(p);}
 NotifyLight(title,false);
 }
 void Hot(int id){
 if(paused||quitting)return;
 int shiftedIndex=id-ShiftFirst;
 if(shiftedIndex>=0&&shiftedIndex<shifted.Length&&chord&&shifted[shiftedIndex]){
   FireSlot(shiftedIndex,true);return;
 }
 int i=id-First;
 if(i>=0&&i<reserved.Length&&chord&&reserved[i]){
 if(i==0&&fastPower)return;
 FireSlot(i,false);return;
 }
 i=id-81;
 if(i>=0&&i<5&&(cfg.Keys[i]&CapsFlag)==0&&(!Excluded()||i==0&&cfg.KeepPower))Trigger(i);
 }
 void PauseKeys(){paused=!paused;KeysInstall();}
 Window osd;
 readonly DispatcherTimer hideOsd=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(1200)};
 [DllImport("user32")]static extern bool GetWindowRect(IntPtr h,out Box r);
 [DllImport("user32")]static extern IntPtr GetShellWindow();
 bool FullGame(){
   IntPtr h=GetForegroundWindow();Box r;
   if(h==IntPtr.Zero||h==hwnd||h==GetShellWindow()||!GetWindowRect(h,out r))return false;
   var b=System.Windows.Forms.Screen.PrimaryScreen.Bounds;
   return r.l<=b.Left&&r.t<=b.Top&&r.r>=b.Right&&r.b>=b.Bottom;
 }
 void NotifyLight(string title,bool error){
 if(!cfg.Osd||!test&&cfg.HideGame&&(FullGame()||Excluded()||Playing()))return;
 bool compact=!test&&cfg.GameOverlay&&(FullGame()||Playing());

 if(osd==null){
 osd=new Window{WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.Transparent,ShowActivated=false,ShowInTaskbar=false,Topmost=true,ResizeMode=ResizeMode.NoResize,Left=0,Top=0,Width=254,Height=78,Focusable=false,IsHitTestVisible=false};
 osd.SourceInitialized+=delegate{
 var h=new WindowInteropHelper(osd).Handle;
 SetWindowLong(h,-20,GetWindowLong(h,-20)|0x080000a0);
 };
 hideOsd.Tick+=delegate{if(chord&&used&&cfg.KeepOverlay)return;hideOsd.Stop();if(!cfg.Animate){osd.Hide();return;}
 var fade=new System.Windows.Media.Animation.DoubleAnimation(osd.Opacity,0,TimeSpan.FromMilliseconds(140));
 fade.Completed+=delegate{if(!hideOsd.IsEnabled)osd.Hide();};osd.BeginAnimation(OpacityProperty,fade);};
 }

 double factor=cfg.Scale/100.0*(compact?.87:1);
 var box=new StackPanel{Margin=new Thickness(16*factor,12*factor,16*factor,7*factor)};
 box.LayoutTransform=new ScaleTransform(factor,factor);
 osd.Width=254*factor;osd.Height=78*factor;
 var row=new DockPanel();
 var icon=Glyph("\uE706",17,C("#FFCA78"));icon.Margin=new Thickness(0,0,10,0);row.Children.Add(icon);
 if(!error&&title!=null&&title.Length>8)title=title.Substring(0,7)+"…";
 row.Children.Add(Text(error?title:(title==null?"":title+"  ·  ")+(lit?br+" %    "+ct+L(" К"):L("Выключена")),15,Brushes.White,true));
 box.Children.Add(row);
 var bar=new Grid{Margin=new Thickness(0,11,0,0)};
 bar.Children.Add(new Border{Background=C("#555963"),Height=5,CornerRadius=new CornerRadius(3)});
 bar.Children.Add(new Border{Background=C("#FFCA78"),Width=lit?br*2.22:0,Height=5,HorizontalAlignment=HorizontalAlignment.Left,CornerRadius=new CornerRadius(3)});
 box.Children.Add(bar);
 if(lit&&!error){
   var heat=new Grid{Margin=new Thickness(0,7,0,0),Height=8};
   var ramp=new LinearGradientBrush(Color.FromRgb(255,168,75),Color.FromRgb(141,199,255),0);
   ramp.GradientStops.Add(new GradientStop(Colors.FloralWhite,.5));
   heat.Children.Add(new Border{Background=ramp,Height=3,CornerRadius=new CornerRadius(2)});
   heat.Children.Add(new Border{HorizontalAlignment=HorizontalAlignment.Left,Width=8,Height=8,
     Background=Brushes.White,BorderBrush=C("#40444B"),BorderThickness=new Thickness(1),
     CornerRadius=new CornerRadius(4),Margin=new Thickness(214.0*Limit(ct-2700,0,3800)/3800,0,0,0)});
   box.Children.Add(heat);
 }
 osd.Content=new Border{Child=box,CornerRadius=new CornerRadius(14),Background=C("#F022252C")};
 if(test)return;
 bool fresh=!osd.IsVisible;
 osd.BeginAnimation(OpacityProperty,null);osd.Opacity=cfg.Alpha/100.0*(compact?.83:1);
 if(fresh){osd.Opacity=0;osd.Show();}
 var area=System.Windows.Forms.Screen.PrimaryScreen.WorkingArea;
 for(int k=0;k<2;k++){
 var tr=PresentationSource.FromVisual(osd).CompositionTarget.TransformToDevice;
 int w=(int)(osd.Width*tr.M11),h=(int)(osd.Height*tr.M22);
 int x=cfg.Position>=2?area.Right-w-(int)(20*tr.M11):area.Left+(area.Width-w)/2;
 int y=cfg.Position%2==0?area.Top+32:area.Bottom-h-(int)(18*tr.M22);
 SetWindowPos(new WindowInteropHelper(osd).Handle,new IntPtr(-1),x,y,w,h,16);
 }
 osd.Opacity=cfg.Alpha/100.0*(compact?.83:1);
 if(fresh&&cfg.Animate)osd.BeginAnimation(OpacityProperty,new System.Windows.Media.Animation.DoubleAnimation(0,osd.Opacity,TimeSpan.FromMilliseconds(110)));
 hideOsd.Stop();hideOsd.Start();
 }
 [DllImport("user32")]static extern int GetWindowLong(IntPtr h,int index);
 [DllImport("user32")]static extern int SetWindowLong(IntPtr h,int index,int value);
}
