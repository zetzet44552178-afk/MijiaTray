using System;
using System.Collections;
using System.Collections.Generic;
static class Lamp{
 public static bool available;
 public static int writes,reads;
 public static object[] State(int p=0,object v=null){
   if(p!=0)writes++;else reads++;
   if(!available)throw new TimeoutException();
   return new object[]{null,p==1&&(bool)v,55,3200};
 }
}
static class Yeelight{
 public static int closed;
 public static object[] State(){if(closed-->0)throw new PortUnavailable(true);return new object[]{null,false,100,4000};}
}
static class LanStore{
 public static bool match=true;
 public static bool Allowed(string h,string l){return true;}
 public static string Ethernet(){return Mi.Local;}
 public static DateTime SavedAt;
 public static string CachedAddress(string expected=null){return match?Mi.Host:"";}
 public static void Mac(Dictionary<string,object> d){if(!match)throw new Exception();}
}
static class Mi{
 public static string Local="pc",Host="lamp";
 public static int auth,writes,Timeouts;
 public static bool reject;
 public static void Reset(){}
 public static Dictionary<string,object> Call(string m,object[] a){
   if(m=="miIO.info"){auth++;if(reject){Timeouts++;throw new System.Net.Sockets.SocketException(10060);}return new Dictionary<string,object>{{"result",new Dictionary<string,object>()}};}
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
   Mi.reject=true;Check(!Run(r,3)&&Mi.auth==1&&Mi.writes==0,"no write on auth timeout");
   Check(r.AuthUnavailable&&r.Refused&&r.Found,"identify closed LAN and unavailable miIO");
   Mi.reject=false;Check(!Run(r,2)&&Mi.auth==1,"cooldown");Check(Run(r,0),"read during cooldown");
   Check(!r.Found&&!r.Refused&&!r.AuthUnavailable,"successful read clears stale LAN errors");
   Check(Run(new LanRecovery(),1)&&Mi.writes==0,"port opened during boot");
   Check(Run(new LanRecovery(),2)&&Mi.writes==1,"enable then verify");
   Check(!Run(new LanRecovery(),3)&&Mi.writes==2,"no success on ack alone");
   Lamp.available=true;
   var backup=new LanRecovery();
   Check(Run(backup,3)&&backup.Backup&&Mi.writes==3,"authenticated miIO fallback when TCP stays closed");
   Check(Run(backup,1,true,0,false)&&Mi.writes==3,"backup works during LAN cooldown");
   Check((bool)backup.BackupState(1,true)[1]&&Lamp.writes==1,"one absolute fallback command");
   LanStore.match=false;
   bool blocked=false;
   try{backup.BackupState(1,true);}catch{blocked=true;}
   Check(blocked&&Lamp.writes==1,"backup blocked after MAC mismatch");
   LanStore.match=true;
   Check(Run(backup,0)&&!backup.Backup,"automatic return to LAN");
   Check(Run(backup,3)&&backup.Backup,"second outage");
   Lamp.available=false;
   try{backup.BackupState(1,false);}catch{}
   Check(!backup.Backup&&Lamp.writes==2,"no replay on fallback timeout");
   var outage=new LanRecovery();Mi.reject=true;int count=Mi.writes;
   Check(!Run(outage,3)&&!outage.Backup,"no access when both reads fail");
   LanStore.SavedAt=DateTime.UtcNow;Lamp.available=true;
   Check(Run(outage,2)&&outage.Backup&&Mi.writes==count,"new pairing clears cooldown and verified MIoT read enables backup without set_ps");
   Check(Run(outage,0)&&!outage.Backup,"LAN returns after backup-only boot");
   Lamp.available=false;
   var boot=new LanRecovery();
   int reads=Lamp.reads,commands=Lamp.writes;
   Check(Run(boot,1)&&Lamp.reads==reads,"LAN opens during info timeout, no second wait");
   Check(Run(boot,2)&&Lamp.reads==reads+1,"LAN opens during property timeout");
   Check(!boot.AuthUnavailable&&!boot.Backup&&!boot.Refused&&!boot.Found,"late LAN success clears recovery flags");
   Check(Mi.writes==count&&Lamp.writes==commands,"late recovery never repeats a power command");
   Check(!Run(boot,3)&&boot.AuthUnavailable,"all transports still unavailable");
   Check(Run(boot,0)&&!boot.AuthUnavailable,"LAN resumes during miIO cooldown");
   bool cancelled=false;int attempts=0;
   try{boot.Read(true,5,true,()=>true,()=>{
     attempts++;
     if(attempts==2)LanStore.SavedAt=LanStore.SavedAt.AddSeconds(1);
     throw new PortUnavailable(true);
   });}catch(OperationCanceledException){cancelled=true;}
   Check(cancelled&&attempts==2&&Mi.writes==count,"a re-pair during retry cancels stale fallback");
   var stale=new LanRecovery();Lamp.available=true;
   Check(Run(stale,2)&&stale.Backup,"verified fallback active before re-pair");
   LanStore.SavedAt=LanStore.SavedAt.AddSeconds(2);
   Check(!stale.Backup,"cached fallback dropped when pair changes");
 }
}
