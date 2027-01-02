using System;
using System.Runtime.InteropServices;
using System.Drawing;
using Point=System.Drawing.Point;
using System.Windows.Interop;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using F=System.Windows.Forms;
partial class Tray {
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct Notify {
 public int size;public IntPtr window; public int id,flags,message;public IntPtr icon;
 [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)]public string tip;
 public int state,mask;
 [MarshalAs(UnmanagedType.ByValTStr,SizeConst=256)]public string info;
 public int version;
 [MarshalAs(UnmanagedType.ByValTStr,SizeConst=64)]public string title;
 public int infoFlags;public Guid guid;public IntPtr balloon;
 }
 [StructLayout(LayoutKind.Sequential)]struct Ident{public int size;public IntPtr window;public int id;public Guid guid;}
 [StructLayout(LayoutKind.Sequential)]struct Box{public int l,t,r,b;}
 [StructLayout(LayoutKind.Sequential)]struct Device{public ushort page,usage;public int flags;public IntPtr hwnd;}
 [DllImport("shell32",CharSet=CharSet.Unicode)]static extern bool Shell_NotifyIcon(int op,ref Notify n);
 [DllImport("shell32")]static extern int Shell_NotifyIconGetRect(ref Ident id,out Box rect);
 [DllImport("user32")]static extern int RegisterWindowMessage(string s);
 [DllImport("user32")]static extern bool RegisterRawInputDevices(Device[] d,int count,int size);
 [DllImport("user32")]static extern uint GetRawInputData(IntPtr h,uint command,byte[] buf,ref uint size,int header);
 [DllImport("user32")]static extern bool RegisterHotKey(IntPtr h,int id,int mod,int key);
 [DllImport("user32")]static extern bool UnregisterHotKey(IntPtr h,int id);
 [DllImport("user32")]static extern short GetAsyncKeyState(int k);
 [DllImport("user32")]static extern bool DestroyIcon(IntPtr h);
 [DllImport("user32")]static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,int flags);

 [DllImport("dwmapi")]static extern int DwmSetWindowAttribute(IntPtr h,int attr,ref int val,int len);
 [DllImport("dwmapi")]static extern int DwmExtendFrameIntoClientArea(IntPtr h,ref Box margins);
 IntPtr hwnd;
 Notify note;
 int restart;
 readonly int[] wheelRemainder=new int[6];
 void Wheel(int amount,bool temperature,bool tray,bool caps=false){
 int i=(caps?4:tray?2:0)+(temperature?1:0);
 int sum=wheelRemainder[i]+amount;
 wheelRemainder[i]=sum%120;
 int steps=sum/120;
 if(steps==0)return;
 if(!online){Later(1);return;}
 if(temperature)Queue(3,Limit(ct+steps*cfg.Kelvin,2700,6500));
 else Queue(2,Limit(br+steps*cfg.Step,1,100));if(tray)NotifyLight(null,false);
 }
 void DecodeWheel(byte[] data,uint length,bool shift){
 if(length<32||length>data.Length||BitConverter.ToUInt32(data,0)!=0||(BitConverter.ToUInt16(data,28)&1024)==0)return;
 TraceTray(shift?"shift-wheel":"wheel");Wheel(BitConverter.ToInt16(data,30),shift,true);
 }
 bool added,watch;
 DispatcherTimer hover=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(350)};
 [DllImport("user32")]static extern IntPtr WindowFromPoint(Point pt);
 Point lastHover;
 IntPtr hoverWindow;
 static DateTime traceEnd;
 static void TraceTray(string text){
 if(DateTime.UtcNow>=traceEnd)return;
 try{System.IO.File.AppendAllText("TrayCheck.log",DateTime.Now.ToString("HH:mm:ss")+" "+text+Environment.NewLine);}catch{}
 }
 bool OverIcon(){
 var ident=new Ident{size=Marshal.SizeOf(typeof(Ident)),window=hwnd,id=1};
 Box r;var pt=F.Cursor.Position;
 if(Shell_NotifyIconGetRect(ref ident,out r)==0&&pt.X>=r.l&&pt.X<r.r&&pt.Y>=r.t&&pt.Y<r.b)return true;
 return hoverWindow!=IntPtr.Zero&&pt==lastHover&&WindowFromPoint(pt)==hoverWindow;
 }
 void Watch(bool start){
 if(start==watch)return;
 var d=new Device{page=1,usage=2,flags=start?256:1,hwnd=start?hwnd:IntPtr.Zero};

 bool ok=RegisterRawInputDevices(new[]{d},1,Marshal.SizeOf(d));
 watch=start&&ok;
 if(watch)hover.Start();else{hoverWindow=IntPtr.Zero;hover.Stop();wheelRemainder[2]=wheelRemainder[3]=0;}
 }
 void NativeStart(){
 hwnd=new WindowInteropHelper(this).EnsureHandle();
 HwndSource.FromHwnd(hwnd).AddHook(Proc);
 restart=RegisterWindowMessage("TaskbarCreated");
 note=new Notify{size=Marshal.SizeOf(typeof(Notify)),window=hwnd,id=1,flags=7,message=0x8002};
 hover.Tick+=delegate{if(!OverIcon())Watch(false);};
 InitCaps();KeysInstall();IconUpdate();
 }
 void IconUpdate(){
 if(hwnd==IntPtr.Zero||test)return;
 string tip="Mijia 1S · "+(!online?phase:lit?br+"% · "+ct+L(" К"):L("Выключена"));
 if(added&&note.tip==tip)return;note.tip=tip;
 using(var b=new Bitmap(64,64))
 using(var g=Graphics.FromImage(b))
 using(var pen=new Pen(!online?Color.Salmon:lit?(ct<3500?Color.Orange:ct>4800?Color.LightSkyBlue:Color.Wheat):Color.Silver,8)){
 g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
 pen.StartCap=pen.EndCap=System.Drawing.Drawing2D.LineCap.Round;
 g.FillEllipse(Brushes.MidnightBlue,0,0,64,64);
 if(online&&lit)g.DrawArc(pen,5,5,53,53,-90,3.6f*br);g.DrawLine(pen,11,20,53,20);pen.Width=5;
 if(online&&lit){g.DrawLine(pen,20,32,14,44);g.DrawLine(pen,32,32,32,49);g.DrawLine(pen,44,32,50,44);}
 else g.DrawLine(pen,22,39,42,39);
 note.icon=b.GetHicon();
 added=Shell_NotifyIcon(added?1:0,ref note)||Shell_NotifyIcon(0,ref note);
 DestroyIcon(note.icon);note.icon=IntPtr.Zero;
 }}
 string KeysInstall(){
 capsTimer.Stop();EndChord(false);
 for(int i=0;i<5;i++)UnregisterHotKey(hwnd,81+i);
 string err="";if(paused)return "";
 powerWasDown=EnabledSlot(0)&&Down(Letter(0));
 if(cfg.CapsWheel||cfg.DoubleCaps||cfg.Shortcuts||cfg.ProfileKeys||Array.Exists(cfg.Extra,x=>x!=0)||Array.Exists(cfg.Keys,x=>(x&CapsFlag)!=0))capsTimer.Start();
 for(int i=0;i<5;i++){
 int k=cfg.Keys[i];
 if(k!=0&&(k&CapsFlag)==0&&!RegisterHotKey(hwnd,81+i,0x4000|(k>>8),k&255))err+=" "+KeyName(k);
 }
 return err;
 }
 IntPtr Proc(IntPtr h,int msg,IntPtr w,IntPtr l,ref bool handled){
 if(msg==restart&&restart!=0){added=false;IconUpdate();if(!chord&&!quitting)KeysInstall();}
 if(msg==0x218&&(l==IntPtr.Zero)&&(w.ToInt64()==18||w.ToInt64()==7)){if(history!=null)ResumeLink();}
 if(msg==0x312)Hot(w.ToInt32());
 if(msg==0x8002){
 switch(l.ToInt32()){
 case 0x200:
 lastHover=F.Cursor.Position;hoverWindow=WindowFromPoint(lastHover);
 if(!watch){Watch(true);TraceTray("hover "+watch);}break;
 case 0x202:if(IsVisible)Dismiss();else OpenPanel();break;
 case 0x208:TraceTray("middle");ActionKey(0);NotifyLight(null,false);break;
 case 0x205:MenuShow();break;
 }}
 if(msg==255&&watch&&wheelHook==IntPtr.Zero){
 uint size=64;byte[] data=new byte[64];
 uint length=GetRawInputData(l,0x10000003,data,ref size,24);
 if(length>=32&&length<=64&&(BitConverter.ToUInt16(data,28)&1024)!=0&&OverIcon()){
 DecodeWheel(data,length,GetAsyncKeyState(16)<0);

 }}
 return IntPtr.Zero;
 }
 void Cleanup(){
 Wifi.Close();
 capsTimer.Stop();EndChord(false);hideOsd.Stop();Watch(false);for(int i=0;i<5;i++)UnregisterHotKey(hwnd,81+i);
 if(added)Shell_NotifyIcon(2,ref note);
 }
}
