using System;
using System.Collections;
using System.Collections.Generic;
static class Yeelight{
 public static int closed;
 public static object[] State(){if(closed-->0)throw new PortUnavailable();return new object[]{null,false,100,4000};}
}
static class LanStore{
 public static bool match=true;
 public static bool Allowed(string h,string l){return true;}
 public static string Ethernet(){return Mi.Local;}
 public static string CachedAddress(){return match?Mi.Host:"";}
 public static void Mac(Dictionary<string,object> d){if(!match)throw new Exception();}
}
static class Mi{
 public static string Local="pc",Host="lamp";
 public static int auth,writes;
 public static bool reject;
 public static void Reset(){}
 public static Dictionary<string,object> Call(string m,object[] a){
   if(m=="miIO.info"){auth++;if(reject)throw new TimeoutException();return new Dictionary<string,object>{{"result",new Dictionary<string,object>()}};}
   writes++;
   if(m!="set_ps"||a.Length!=2||!Equals(a[0],"cfg_lan_ctrl")||!Equals(a[1],"1"))throw new Exception();
   return new Dictionary<string,object>{{"result",new ArrayList{"ok"}}};
 }
}
class Test{
 static void Check(bool ok,string s){if(!ok)throw new Exception(s);Console.WriteLine("OK "+s);}
 static bool Run(LanRecovery r,int closed,bool enabled=true,int failures=4,bool discovered=true,bool valid=true){
   Yeelight.closed=closed;
   try{return (bool)r.Read(enabled,failures,discovered,()=>valid)[1]==false;}catch{return false;}
 }
 static void Main(){
   var r=new LanRecovery();
   Check(Run(r,0)&&Mi.auth==0,"healthy read only");
   Check(!Run(r,2,false)&&!Run(r,2,true,2)&&!Run(r,2,true,5,false)&&!Run(r,2,true,4,true,false)&&Mi.auth==0,"disabled, transient, missing ID, stale request");
   LanStore.match=false;Check(!Run(r,2)&&Mi.auth==0,"reject changed MAC");LanStore.match=true;
   Mi.reject=true;Check(!Run(r,2)&&Mi.auth==1&&Mi.writes==0,"no write on auth timeout");
   Mi.reject=false;Check(!Run(r,2)&&Mi.auth==1,"cooldown");Check(Run(r,0),"read during cooldown");
   Check(Run(new LanRecovery(),1)&&Mi.writes==0,"port opened during boot");
   Check(Run(new LanRecovery(),2)&&Mi.writes==1,"enable then verify");
   Check(!Run(new LanRecovery(),3)&&Mi.writes==2,"no success on ack alone");
 }
}
