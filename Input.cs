using System;
using System.Runtime.InteropServices;
using System.Windows.Threading;
partial class Tray {
 const int ShiftFirst=200;
 readonly bool[] shifted=new bool[11];
 IntPtr wheelHook;
 delegate IntPtr MouseHandler(int code,IntPtr msg,IntPtr data);
 MouseHandler wheelHandler;
 [DllImport("user32.dll",SetLastError=true)]static extern IntPtr SetWindowsHookExW(int id,MouseHandler callback,IntPtr module,uint thread);
 [DllImport("user32.dll")]static extern bool UnhookWindowsHookEx(IntPtr handle);
 [DllImport("user32.dll")]static extern IntPtr CallNextHookEx(IntPtr handle,int code,IntPtr msg,IntPtr data);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern IntPtr GetModuleHandle(string module);
 // Only during Caps. A raw-input game can independently receive hardware events.
 void WatchCaps(bool on){
   if(test)return;
   if(on&&cfg.CapsWheel&&!except&&wheelHook==IntPtr.Zero){
     if(wheelHandler==null)wheelHandler=WheelEvent;
     wheelHook=SetWindowsHookExW(14,wheelHandler,GetModuleHandle(null),0);
     if(wheelHook==IntPtr.Zero)NotifyLight("Колесо недоступно",true);
   }else if(!on&&wheelHook!=IntPtr.Zero){
     UnhookWindowsHookEx(wheelHook);wheelHook=IntPtr.Zero;
     wheelRemainder[4]=wheelRemainder[5]=0;
   }
 }
 IntPtr WheelEvent(int code,IntPtr msg,IntPtr data){
   if(code>=0&&msg.ToInt64()==0x20a&&chord&&!except&&!paused&&!quitting&&Down(CapsVK)){
     int amount=Marshal.ReadInt16(data,10);
     bool shift=Down(16);
     used=true;
     Dispatcher.BeginInvoke(DispatcherPriority.Send,new Action(()=>CapsScroll(amount,shift)));
     return new IntPtr(1);
   }
   return CallNextHookEx(wheelHook,code,msg,data);
 }
 void CapsScroll(int amount,bool temperature){
   if(paused||quitting)return;
   if(!online){Later(1);NotifyLight("Нет связи",true);return;}
   Wheel(amount,temperature,false,true);NotifyLight(null,false);
 }
 long downAt,tapped=-1000;
 bool Tap(bool clean,long start,long end){
   bool shortTap=clean&&end-start<=240&&cfg.DoubleCaps;
   bool pair=shortTap&&start-tapped>=0&&start-tapped<=330;
   tapped=shortTap&&!pair?end:-1000;
   return pair;
 }
 void FireSlot(int slot,bool fine){
   used=true;repeatSlot=slot;
   if(slot>=11){Quick(slot-11);return;}
   int i=SlotAction(slot);
   hold.Start(i,ticks.ElapsedMilliseconds);
   precise=fine;
   try{Trigger(i);}finally{precise=false;}
 }
}
