using System;
using System.IO;
using System.Text;
using System.Net;
using System.Net.Sockets;
using System.Collections;
using System.Collections.Generic;
using System.Web.Script.Serialization;

internal static class Yeelight {
 // A hint for confirmed effects only. Never replay a power command at startup.
 // Invalidate it on re-pairing, even if the device receives its old IP.
 static string GuardFile {get{return Path.Combine(LanStore.Folder,"flow-state.txt");}}
 static string PairStamp(){
   return LanStore.SavedAt.Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture)
          +" "+File.ReadAllText(LanStore.Pin).Trim()+" ";
 }
 internal static bool? PreviousPower(){
   try{
     if(new FileInfo(GuardFile).Length>128)return null;
     string value=File.ReadAllText(GuardFile),pair=PairStamp();
     if(value==pair+"off")return false;
     if(value==pair+"on")return true;
   }catch(IOException){}catch(UnauthorizedAccessException){}
   return null;
 }
 internal static void RememberPower(bool on){
   try{File.WriteAllText(GuardFile,PairStamp()+(on?"on":"off"));}
   catch(IOException){}catch(UnauthorizedAccessException){}
 }
 internal static bool QuickProbe(int failures,bool refused,bool previouslyOnline){
   return previouslyOnline&&!refused&&failures>=1&&failures<=2;
 }
 internal static object[] Parse(ArrayList values){
   if(values==null||values.Count!=3)throw new InvalidDataException();
   string power=Convert.ToString(values[0]);
   int b,t;
   if((power!="on"&&power!="off")||!int.TryParse(Convert.ToString(values[1]),out b)||b<1||b>100||
      !int.TryParse(Convert.ToString(values[2]),out t)||t<2700||t>6500)throw new InvalidDataException();
   return new object[]{null,power=="on",b,t};
 }
 static ArrayList Call(NetworkStream s,int id,string method,params object[] args){
   var js=new JavaScriptSerializer();
   var data=Encoding.UTF8.GetBytes(js.Serialize(new{id,method,@params=args})+"\r\n");
   s.Write(data,0,data.Length);
   var line=new StringBuilder();var timer=System.Diagnostics.Stopwatch.StartNew();
   for(int i=0;i<8192&&timer.ElapsedMilliseconds<2500;i++){
     int c=s.ReadByte();if(c<0)throw new EndOfStreamException();
     if(c!='\n'){line.Append((char)c);continue;}
     var reply=js.Deserialize<Dictionary<string,object>>(line.ToString());line.Clear();
     if(!reply.ContainsKey("id")||Convert.ToInt32(reply["id"])!=id)continue;
     if(!reply.ContainsKey("result"))throw new InvalidDataException();
     return (ArrayList)reply["result"];
   }
   throw new TimeoutException();
 }
 internal static object[] State(int p=0,object val=null,int fade=0){
   string ip=Mi.Host,local=Mi.Local;
   if(!LanStore.Allowed(ip,local)||local!=HomeNetwork.Source(ip))throw new InvalidOperationException();
   return Exchange(ip,local,p,val,false,fade);
 }
 // Read-only probe on the lamp's setup network before sending router credentials.
 internal static object[] ProbeSetup(){
   if(Mi.Host!="10.10.1.1"||!Mi.UseAccessPointToken||Wifi.Prepare(false,Mi.Host,Mi.Local,false)!=Mi.Local)
       throw new InvalidOperationException();
   return Exchange(Mi.Host,Mi.Local,0,null,true);
 }
 internal static object[] Peer(string address,int p,object value){
   string source=HomeNetwork.Source(address);
   if(!LanStore.Allowed(address,source)||address==Mi.Host)throw new InvalidOperationException();
   return Exchange(address,source,p,value,false,0,true);
 }
 internal static object[] GuardedRead(bool wasOff,Func<bool> valid){
   string ip=Mi.Host,local=Mi.Local;
   if(!LanStore.Allowed(ip,local)||local!=HomeNetwork.Source(ip))throw new InvalidOperationException();
   return Exchange(ip,local,0,null,false,0,false,()=>valid()&&Mi.Host==ip&&Mi.Local==local&&
     LanStore.CachedAddress(ip)==ip&&HomeNetwork.Source(ip)==local,wasOff);
 }
 static object[] ReadFlow(Func<string,object[],ArrayList> request,out bool flowing){
   var values=request("get_prop",new object[]{"power","bright","ct","flowing"});
   flowing=values!=null&&values.Count==4&&Convert.ToString(values[3])=="1";
   return Parse(values!=null&&values.Count==4?values.GetRange(0,3):values);
 }
 static void Ack(ArrayList a){
   if(a==null||a.Count!=1||!"ok".Equals(a[0]))throw new InvalidDataException();
 }
 // Only routine reads of the pinned primary lamp opt in. Never start a flow or
 // turn the lamp on. Recheck on the same connection before intervening.
 internal static object[] Guard(Func<string,object[],ArrayList> request,bool wasOff,Func<bool> valid){
   bool flowing;
   var state=ReadFlow(request,out flowing);
   if(!flowing)return state;
   state=ReadFlow(request,out flowing);
   if(!flowing)return state;
   if(!valid())throw new OperationCanceledException();
   bool rejected=false;
   try{Ack(request("stop_cf",new object[0]));}
   catch(InvalidDataException){
     // Some lamps reject stop_cf. Re-read before an absolute OFF. Never
     // retry writes after a transport error or turn off a now steady light.
     if(!wasOff)throw;
     rejected=true;
   }
   state=ReadFlow(request,out flowing);
   if(rejected&&!flowing)return state;
   if(wasOff&&(bool)state[1]){
     if(!valid())throw new OperationCanceledException();
     Ack(request("set_power",new object[]{"off","sudden",0}));
     state=ReadFlow(request,out flowing);
   }
   if(flowing||wasOff&&(bool)state[1])throw new Exception("Yeelight LAN · эффект не остановлен");
   state[0]=true; // intervention confirmed by get_prop
   return state;
 }
 static object[] Exchange(string ip,string local,int p,object val,bool setup,int fade=0,bool peer=false,Func<bool> guard=null,bool wasOff=false){
   using(var t=new TcpClient(new IPEndPoint(IPAddress.Parse(local),0))){
     try {var connect=t.BeginConnect(ip,55443,null,null);
     using(var handle=connect.AsyncWaitHandle){if(!handle.WaitOne(3200))throw new TimeoutException();}
     t.EndConnect(connect);}catch(TimeoutException){throw new PortUnavailable();}catch(SocketException ex){
       if(ex.SocketErrorCode==SocketError.ConnectionRefused)throw new PortUnavailable(true);
       if(ex.SocketErrorCode==SocketError.TimedOut)throw new PortUnavailable();
       throw;
     }
     if(setup?p!=0:!peer&&LanStore.CachedAddress(ip)!=ip)throw new Exception("Адрес лампы не подтверждён");
     t.NoDelay=true;t.ReceiveTimeout=t.SendTimeout=1500;
     using(var s=t.GetStream()){
       if(guard!=null&&!peer&&!setup&&p==0){
         int id=10;
         return Guard((methodName,parameters)=>Call(s,++id,methodName,parameters),wasOff,guard);
       }
       if(peer)Parse(Call(s,5,"get_prop","power","bright","ct"));
       if(p!=0){
         string method=p==1?"set_power":p==2?"set_bright":p==3?"set_ct_abx":null;
         if(method==null)throw new ArgumentException();
         object v=p==1?((bool)val?"on":"off"):val;
         var ack=Call(s,1,method,v,fade>0?"smooth":"sudden",fade);
         if(ack.Count!=1||!"ok".Equals(ack[0]))throw new InvalidDataException();

       }
       if(fade>0)System.Threading.Thread.Sleep(fade);
       var state=Parse(Call(s,2,"get_prop","power","bright","ct"));
       if(p!=0&&!object.Equals(state[p],val)){
         System.Threading.Thread.Sleep(85);
         state=Parse(Call(s,3,"get_prop","power","bright","ct"));
       }
       return state;
     }
   }
 }
}
