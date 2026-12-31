using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Security.Cryptography;
using System.Linq;
using System.Web.Script.Serialization;
using System.Collections.Generic;
class Mi { public static string Local="10.10.1.2", Host="10.10.1.1";
 static byte[] session;
 public static byte[] ActiveSession(){
    if(session==null||session.Length!=32)throw new InvalidOperationException();
    return session.Skip(8).Take(4).Concat(session.Skip(16)).ToArray();
 }
 public static Func<string,byte[],byte[]> LanToken;
 public static bool UseAccessPointToken=true;
 public static int Timeouts;
 public static void Reset(){session=null;}
 static byte[] Receive(UdpClient client,ref IPEndPoint source){
   try{return client.Receive(ref source);}
   catch(SocketException e){if(e.SocketErrorCode==SocketError.TimedOut)Timeouts++;throw;}
 }
 static string endpoint;
 static readonly System.Diagnostics.Stopwatch age=new System.Diagnostics.Stopwatch();
 static int serial=Environment.TickCount&0x3fffffff;
 public static Dictionary<string,object> Call(string method,object args){
 try{return SendRequest(method,args);}
 catch(SocketException e){session=null;
 if(e.SocketErrorCode!=SocketError.TimedOut||method=="set_properties"||method=="set_ps"||method=="miIO.config_router")throw;
 System.Threading.Thread.Sleep(125);
 return SendRequest(method,args);
 }}
 static Dictionary<string,object> SendRequest(string method,object args){
 using(var udp=new UdpClient(new IPEndPoint(IPAddress.Parse(Local),0)))
 using(var md=MD5.Create())
 using(var aes=Aes.Create()){
 udp.Connect(Host,54321);
 udp.Client.ReceiveTimeout=1600;
 var hello=new byte[]{33,49,0,32}.Concat(Enumerable.Repeat((byte)255,28)).ToArray();

 IPEndPoint ep=null;
 if(session==null||endpoint!=Local+"/"+Host||age.ElapsedMilliseconds>20000||method=="miIO.info"){
 udp.Send(hello,32);session=Receive(udp,ref ep);endpoint=Local+"/"+Host;age.Restart();
 }
 var h=(byte[])session.Clone();
 if(h.Length!=32||h[0]!=33||h[1]!=49)throw new Exception("Ошибка приветствия miIO");
 var token=h.Skip(16).ToArray();
 if(!UseAccessPointToken){
   if(LanToken==null)throw new InvalidOperationException();
   token=LanToken(Host,h.Skip(8).Take(4).ToArray());
   if(token==null||token.Length!=16)throw new InvalidOperationException();
   token.CopyTo(h,16);
 }
 if(token.Distinct().Count()<2)throw new Exception("Лампа не выдала токен");
 uint stamp=((uint)h[12]<<24)|((uint)h[13]<<16)|((uint)h[14]<<8)|h[15];
 stamp+=(uint)(age.ElapsedMilliseconds/1000);
 for(int j=0;j<4;j++)h[15-j]=(byte)(stamp>>(j*8));
 aes.Key=md.ComputeHash(token);
 aes.IV=md.ComputeHash(aes.Key.Concat(token).ToArray());
 var js=new JavaScriptSerializer();
 int id=System.Threading.Interlocked.Increment(ref serial)%999999+1;
 var body=Encoding.UTF8.GetBytes(js.Serialize(new {id,method,@params=args}));
 var data=h.Concat(aes.CreateEncryptor().TransformFinalBlock(body,0,body.Length)).ToArray();
 data[2]=(byte)(data.Length>>8);data[3]=(byte)data.Length;
 md.ComputeHash(data).CopyTo(data,16);
 udp.Send(data,data.Length);
 var r=Receive(udp,ref ep);
 if(r.Length<=32||!r.Take(2).SequenceEqual(h.Take(2))||!r.Skip(8).Take(4).SequenceEqual(h.Skip(8).Take(4)))throw new Exception("Ошибка пакета miIO");
 var check=r.Skip(16).Take(16).ToArray();
 token.CopyTo(r,16);
 if(!md.ComputeHash(r).SequenceEqual(check))throw new Exception("Ошибка проверки miIO");
 var msg=Encoding.UTF8.GetString(aes.CreateDecryptor().TransformFinalBlock(r,32,r.Length-32)).TrimEnd('\0');
 var reply=js.Deserialize<Dictionary<string,object>>(msg);
 if(Convert.ToInt32(reply["id"])!=id)throw new Exception("Не совпадает номер ответа");
 if(reply.ContainsKey("error")){
   if(method=="miIO.config_router")throw new InvalidOperationException("Request rejected");
   throw new Exception(js.Serialize(reply["error"]));
 }
 return reply;
 }}
 public static object Prop(int p){return new {did="2."+p,siid=2,piid=p};}
 public static object[] Read(){return ((System.Collections.ArrayList)Call("get_properties",new[]{Prop(1),Prop(2),Prop(3)})["result"]).ToArray();}
}
