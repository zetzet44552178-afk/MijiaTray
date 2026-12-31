using System;
using System.Collections;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Threading;

internal sealed class LanRecovery {
 DateTime next;
 internal string Result="";
 internal object[] Read(bool enabled,int failures,bool discovered,Func<bool> valid){
   Result="";
   try{return Yeelight.State();}
   catch(PortUnavailable){
     if(!enabled||failures<3||!discovered||!valid())throw;
     if(DateTime.UtcNow<next)throw new Exception("LAN недоступен · ожидание повтора miIO");
     if(!LanStore.Allowed(Mi.Host,Mi.Local)||LanStore.Ethernet()!=Mi.Local||LanStore.CachedAddress()!=Mi.Host)
       throw new Exception("LAN · адрес лампы не подтверждён");
     next=DateTime.UtcNow.AddMinutes(5);
     Mi.Reset();
     try{
       var info=(Dictionary<string,object>)Mi.Call("miIO.info",new object[0])["result"];
       LanStore.Mac(info);
     }catch{throw new Exception("LAN недоступен · miIO не подтвердил доступ");}
     // Port may have opened during boot. Never write if already working.
     try{return Yeelight.State();}catch(PortUnavailable){}
     if(!valid()||LanStore.Ethernet()!=Mi.Local||LanStore.CachedAddress()!=Mi.Host)
       throw new Exception("LAN · сеть изменилась");
     try{
       var ack=(ArrayList)Mi.Call("set_ps",new[]{"cfg_lan_ctrl","1"})["result"];
       if(ack.Count!=1||!"ok".Equals(ack[0]))throw new InvalidOperationException();
     }catch{throw new Exception("miIO · включение LAN не подтверждено");}
     Thread.Sleep(1200);
     var state=Yeelight.State();
     Result=" · LAN включён через miIO";
     return state;
   }
 }
}
internal class PortUnavailable:Exception{
 internal PortUnavailable():base("Yeelight LAN · нет ответа TCP 55443"){}
}
