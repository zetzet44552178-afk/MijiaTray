using System;
using System.Runtime.InteropServices;
using System.Net.NetworkInformation;
static class Wifi {
 const string Prefix="yeelink-light-lamp22_";
 [DllImport("wlanapi")]static extern uint WlanGetProfileList(IntPtr h,ref Guid g,IntPtr r,out IntPtr list);

 // Only reconnect when a single matching saved WLAN profile exists.
 static bool FindProfile(IntPtr h,out Guid adapter,out string profile){
 adapter=Guid.Empty;profile=null;
 foreach(var card in NetworkInterface.GetAllNetworkInterfaces()){
 Guid id;IntPtr list;
 if(card.NetworkInterfaceType!=NetworkInterfaceType.Wireless80211||!Guid.TryParse(card.Id,out id))continue;
 if(WlanGetProfileList(h,ref id,IntPtr.Zero,out list)!=0)continue;
 try{
 int count=Marshal.ReadInt32(list);
 for(int i=0;i<count;i++){
 // WLAN_PROFILE_INFO contains WCHAR name[256], DWORD flags.
 string name=Marshal.PtrToStringUni(IntPtr.Add(list,8+516*i),256).TrimEnd('\0');
 if(!name.StartsWith(Prefix,StringComparison.OrdinalIgnoreCase))continue;
 if(profile!=null)return false;
 profile=name;adapter=id;
 }
 }finally{WlanFreeMemory(list);}
 }
 return profile!=null;
 }
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct Connection {
 public int mode;
 [MarshalAs(UnmanagedType.LPWStr)]public string profile;
 public IntPtr ssid,bssids;
 public int type,flags;
 }
 [DllImport("wlanapi")]static extern uint WlanOpenHandle(uint v,IntPtr r,out uint n,out IntPtr h);
 [DllImport("wlanapi")]static extern uint WlanQueryInterface(IntPtr h,ref Guid g,int opcode,IntPtr r,out int size,out IntPtr data,IntPtr op);
 [DllImport("wlanapi")]static extern uint WlanConnect(IntPtr h,ref Guid g,ref Connection c,IntPtr r);
 [DllImport("wlanapi")]static extern void WlanFreeMemory(IntPtr p);
 [DllImport("wlanapi")]static extern uint WlanCloseHandle(IntPtr h,IntPtr r);
 static DateTime nextScan, nextJoin, missing;
 static int strikes;
 public static Guid Target;
 public static int Quality=-1;
 public static string Status="Поиск лампы", Address="";
 public static bool Associated;
 public static bool NoWifi;
 public static string LastAction="";
 public static DateTime Joined;
 public static void Force(){nextJoin=nextScan=DateTime.MinValue;}
 [DllImport("wlanapi")]static extern uint WlanScan(IntPtr h,ref Guid g,IntPtr s,IntPtr d,IntPtr r);
 [DllImport("wlanapi")]static extern uint WlanGetAvailableNetworkList(IntPtr h,ref Guid g,uint flags,IntPtr r,out IntPtr list);
 static bool? Visible(IntPtr h,Guid g,string profile){
   IntPtr list;
   if(WlanGetAvailableNetworkList(h,ref g,0,IntPtr.Zero,out list)!=0)return null;
   try{
     var count=Marshal.ReadInt32(list);
     for(int i=0;i<count;i++){
       var item=IntPtr.Add(list,8+i*628); // WLAN_AVAILABLE_NETWORK
       int len=Marshal.ReadInt32(item,512);
       if(len>0&&len<=32&&Marshal.PtrToStringAnsi(IntPtr.Add(item,516),len)==profile)return true;
     }
     return false;
   }finally{WlanFreeMemory(list);}
 }
 static int Current(IntPtr h,Guid g,out string name){
   IntPtr data;int size;name="";
   if(WlanQueryInterface(h,ref g,6,IntPtr.Zero,out size,out data,IntPtr.Zero)!=0)return -1;
   int state;
   try{state=Marshal.ReadInt32(data);}finally{WlanFreeMemory(data);}
   if(state!=1)return state;
   if(WlanQueryInterface(h,ref g,7,IntPtr.Zero,out size,out data,IntPtr.Zero)!=0)return -1;
   try{
     if(size<580)return -1;
     name=Marshal.PtrToStringUni(IntPtr.Add(data,8),256).TrimEnd('\0');
     Quality=Marshal.ReadInt32(data,576);
     return state;
   }finally{WlanFreeMemory(data);}
 }
 static string FindIP(Guid g){
   foreach(var nic in NetworkInterface.GetAllNetworkInterfaces()){
     Guid id;if(!Guid.TryParse(nic.Id,out id)||id!=g)continue;
     foreach(var u in nic.GetIPProperties().UnicastAddresses){
       var a=u.Address.GetAddressBytes();
       if(a.Length==4&&a[0]==10&&a[1]==10&&a[2]==1&&a[3]>1&&a[3]<255&&u.DuplicateAddressDetectionState==DuplicateAddressDetectionState.Preferred)
         return u.Address.ToString();
     }
   }
   return "";
 }
 static void Join(IntPtr h,Guid g,string profile,bool same){
   if(DateTime.UtcNow<nextJoin)return;
   string actual;int state=Current(h,g,out actual);
   if(same?(state!=1||actual!=profile):state!=4)return;
   var c=new Connection{profile=profile,type=1};
   uint result=WlanConnect(h,ref g,ref c,IntPtr.Zero);
   nextJoin=DateTime.UtcNow.AddSeconds(same?75:8);
   LastAction=result==0?(same?"Повтор Wi-Fi лампы":"Запрос подключения"):"Ошибка WLAN "+result;
   if(result==0)Status="Подключение к Wi-Fi";
 }
 static void Scan(IntPtr h,Guid g){
   if(DateTime.UtcNow<nextScan)return;
   WlanScan(h,ref g,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero);
   nextScan=DateTime.UtcNow.AddSeconds(15);
 }
 public static string Prepare(bool reconnect,string host,string local,bool manual){
   LastAction="";Quality=-1;Address="";NoWifi=false;Associated=false;
   if(host!="10.10.1.1"){
     Status="Проверка Ethernet";
     string source=HomeNetwork.Source(host);
     if(!LanStore.Allowed(host,source))throw new Exception("Проверьте адрес лампы на роутере");
     Status="Восстановление miIO";return Address=source;
   }
   IntPtr h;uint n;Guid g;string profile;
   Status="Поиск лампы";
   if(WlanOpenHandle(2,IntPtr.Zero,out n,out h)!=0)throw new Exception("Служба WLAN недоступна");
   try{
     if(!FindProfile(h,out g,out profile))throw new Exception("Нет однозначного профиля лампы");
     Target=g;
     string actual;
     int state=Current(h,g,out actual);
     if(state!=1){
       NoWifi=state>=0;missing=DateTime.MinValue;Joined=DateTime.MinValue;strikes=0;
       if(state==4){
         bool? seen=Visible(h,g,profile);
         if(reconnect){
           if(seen!=true)Scan(h,g);
           if(seen!=false||manual)Join(h,g,profile,false);
         }
         throw new Exception(seen==false?"Точка лампы не видна":reconnect?"Ожидание подключения":"Wi-Fi отключён от лампы");
       }
       if(state==-1)throw new Exception("Windows не сообщает состояние Wi-Fi");
       Status="Подключение к Wi-Fi";throw new Exception("Ожидание Wi-Fi");
     }
     if(actual!=profile){Quality=-1;NoWifi=true;Joined=missing=DateTime.MinValue;throw new Exception("Wi-Fi занят другой сетью");}
     Associated=true;
     if(Joined==DateTime.MinValue)Joined=DateTime.UtcNow;
     Address=FindIP(g);
     if(Address==""){
       Status="Получение IP-адреса";
       if(missing==DateTime.MinValue)missing=DateTime.UtcNow;
       if(reconnect&&(manual||(DateTime.UtcNow-missing).TotalSeconds>=18)){
         Scan(h,g);Join(h,g,profile,true);
       }
       throw new Exception("Нет адреса DHCP для лампы");
     }
     missing=DateTime.MinValue;
     if(reconnect&&(strikes>=3||manual)){
       if(DateTime.UtcNow>=nextJoin){
         Join(h,g,profile,true);strikes=0;
         if(Status=="Подключение к Wi-Fi")throw new Exception("Повторное соединение с лампой");
       }
     }
     Status="Восстановление miIO";return Address;
   }finally{WlanCloseHandle(h,IntPtr.Zero);}
 }
 public static void Result(bool ok){if(ok)strikes=0;else if(Associated&&Address!="")strikes++;}
 [StructLayout(LayoutKind.Sequential)]struct Notice{public uint source,code;public Guid adapter;public int length;public IntPtr data;}
 delegate void Handler(ref Notice info,IntPtr context);
 [DllImport("wlanapi")]static extern uint WlanRegisterNotification(IntPtr h,uint source,bool ignore,Handler callback,IntPtr ctx,IntPtr unused,out uint prev);
 static IntPtr events;
 static Handler callback;
 public static void Subscribe(Action<int> post){
   uint n;if(WlanOpenHandle(2,IntPtr.Zero,out n,out events)!=0)return;
   callback=delegate(ref Notice v,IntPtr ctx){
     try{
       if(v.adapter!=Target||v.source!=8)return;
       if(v.code==10||v.code==21||v.code==13||v.code==19||v.code==7)post((int)v.code);
     }catch{}
   };
   WlanRegisterNotification(events,8,true,callback,IntPtr.Zero,IntPtr.Zero,out n);
 }
 public static void Close(){
   if(events==IntPtr.Zero)return;
   uint n;WlanRegisterNotification(events,0,false,null,IntPtr.Zero,IntPtr.Zero,out n);
   WlanCloseHandle(events,IntPtr.Zero);events=IntPtr.Zero;
 }
}
