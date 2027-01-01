using System;
using System.IO;
using System.Text;
using System.Net;
using System.Net.Sockets;
using System.Collections;
using System.Collections.Generic;
using System.Web.Script.Serialization;

internal static class Yeelight {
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
 static object[] Exchange(string ip,string local,int p,object val,bool setup,int fade=0,bool peer=false){
   using(var t=new TcpClient(new IPEndPoint(IPAddress.Parse(local),0))){
     try {var connect=t.BeginConnect(ip,55443,null,null);
     using(var handle=connect.AsyncWaitHandle){if(!handle.WaitOne(1800))throw new TimeoutException();}
     t.EndConnect(connect);}catch(TimeoutException){throw new PortUnavailable();}catch(SocketException ex){if(ex.SocketErrorCode==SocketError.ConnectionRefused||ex.SocketErrorCode==SocketError.TimedOut)throw new PortUnavailable();throw;}
     if(setup?p!=0:!peer&&LanStore.CachedAddress()!=ip)throw new Exception("Адрес лампы не подтверждён");
     t.NoDelay=true;t.ReceiveTimeout=t.SendTimeout=1500;
     using(var s=t.GetStream()){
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
