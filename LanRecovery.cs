using System;
using System.Collections;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Threading;

internal sealed class LanRecovery {
 DateTime next;
 DateTime lastPair;
 int authFailures;
 string backupHost,backupLocal;
 internal bool Backup {get{return backupHost!=null&&backupHost==Mi.Host&&backupLocal==Mi.Local&&lastPair==LanStore.SavedAt;}}
 static bool SameDevice(){
   return LanStore.Allowed(Mi.Host,Mi.Local)&&LanStore.Ethernet()==Mi.Local&&LanStore.CachedAddress(Mi.Host)==Mi.Host;
 }
 internal object[] BackupState(int property=0,object value=null){
   if(!Backup||!SameDevice())throw new Exception("miIO · адрес лампы не подтверждён");
   // Never repeat a write on the other transport after a lost reply.
   try{return Lamp.State(property,value);}
   catch{backupHost=backupLocal=null;throw;}
 }
 object[] UseBackup(Func<bool> valid){
   if(!valid()||!SameDevice())throw new Exception("miIO · сеть изменилась");
   backupHost=Mi.Host;backupLocal=Mi.Local;
   var s=BackupState();
   Result=" · резерв miIO";
   return s;
 }
 internal bool Found,Refused,AuthUnavailable;
 internal void ResetStatus(){Found=Refused=AuthUnavailable=false;}
 internal string Result="";
 object[] Online(object[] state){
   backupHost=backupLocal=null;
   authFailures=0;next=DateTime.MinValue;ResetStatus();
   return state;
 }
 object[] RetryLan(Func<object[]> primary,Func<bool> valid){
   if(!valid()||lastPair!=LanStore.SavedAt||!SameDevice())throw new OperationCanceledException();
   try{return Online(primary());}
   catch(PortUnavailable e){Refused=e.Refused;return null;}
 }
 internal object[] Read(bool enabled,int failures,bool discovered,Func<bool> valid,Func<object[]> primary=null){
   if(primary==null)primary=()=>Yeelight.State();
   Result="";ResetStatus();
   if(!enabled||!Backup)backupHost=backupLocal=null;
   try{return Online(primary());}
   catch(PortUnavailable e){
     if(lastPair!=LanStore.SavedAt){
       lastPair=LanStore.SavedAt;
       backupHost=backupLocal=null;next=DateTime.MinValue;authFailures=0;Mi.Reset();
     }
     Found=discovered;Refused=e.Refused;
     AuthUnavailable=enabled&&authFailures>0;
     if(Backup&&valid()&&DateTime.UtcNow<next)return UseBackup(valid);
     if(Backup&&valid()&&!discovered)return UseBackup(valid);
     if(!enabled||(!Backup&&failures<3)||!discovered||!valid())throw;
     if(DateTime.UtcNow<next)throw new Exception(AuthUnavailable?"LAN закрыт · miIO не подтвердил доступ":"LAN недоступен · ожидание повтора miIO");
     if(!SameDevice())
       throw new Exception("LAN · адрес лампы не подтверждён");
     backupHost=backupLocal=null;
     next=DateTime.UtcNow.AddMinutes(5);
     Mi.Reset();
     try{
       var info=(Dictionary<string,object>)Mi.Call("miIO.info",new object[0])["result"];
       LanStore.Mac(info);
     }catch(Exception err){
       // Some firmwares handle MIoT reads but not miIO.info. Only a verified
       // read may enable backup; never change LAN settings on this path.
       var network=err as SocketException;
       if(network!=null&&network.SocketErrorCode==SocketError.TimedOut&&valid()&&SameDevice()){
         // During boot, discovery may work several seconds before TCP.
         // Retry a refused connection before another slow authenticated read.
         if(Refused){
           var ready=RetryLan(primary,valid);
           if(ready!=null)return ready;
         }
         if(lastPair!=LanStore.SavedAt||!valid())throw new OperationCanceledException();
         Mi.Reset();
         try{var s=UseBackup(valid);authFailures=0;AuthUnavailable=false;return s;}catch{}
         var late=RetryLan(primary,valid);
         if(late!=null)return late;
       }
       AuthUnavailable=true;
       // A fresh boot may answer discovery before authenticated commands.
       if(++authFailures==1)next=DateTime.UtcNow.AddSeconds(35);
       throw new Exception("LAN недоступен · miIO не подтвердил доступ");
     }
     authFailures=0;AuthUnavailable=false;
     // Port may have opened during boot. Never write if already working.
     var resumed=RetryLan(primary,valid);
     if(resumed!=null)return resumed;
     if(!valid()||!SameDevice()||lastPair!=LanStore.SavedAt)
       throw new Exception("LAN · сеть изменилась");
     try{
       var ack=(ArrayList)Mi.Call("set_ps",new[]{"cfg_lan_ctrl","1"})["result"];
       if(ack.Count!=1||!"ok".Equals(ack[0]))throw new InvalidOperationException();
     }catch{return UseBackup(valid);}
     Thread.Sleep(1200);
     var state=RetryLan(primary,valid);
     if(state==null)return UseBackup(valid);
     Result=" · LAN включён через miIO";
     return state;
   }
 }
}
internal class PortUnavailable:Exception{
 internal readonly bool Refused;
 internal PortUnavailable(bool refused=false):base(refused?"Yeelight LAN · порт 55443 закрыт":"Yeelight LAN · нет ответа TCP 55443"){Refused=refused;}
}
