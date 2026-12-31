using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Linq;
using System.Diagnostics;
using System.Collections;
using System.Collections.Generic;
internal static class RouterStatus {
    internal static string Discover(string local){
        var id=LanStore.Read().Take(4).ToArray();
        using(var s=new UdpClient(new IPEndPoint(IPAddress.Parse(local),0))){
            s.EnableBroadcast=true;
            s.Client.ReceiveTimeout=450;
            var hello=new byte[]{33,49,0,32}.Concat(Enumerable.Repeat((byte)255,28)).ToArray();
            s.Send(hello,32,new IPEndPoint(IPAddress.Parse(HomeNetwork.Broadcast(local)),54321));
            var watch=Stopwatch.StartNew();
            while(watch.ElapsedMilliseconds<2500){
                IPEndPoint src=null;
                try{
                    var r=s.Receive(ref src);
                    string ip=src.Address.ToString();
                    if(r.Length==32 && r[0]==33 && r[1]==49 && r[3]==32 && src.Port==54321 &&
                       LanStore.Allowed(ip,local) && id.SequenceEqual(r.Skip(8).Take(4)))return ip;
                }catch(SocketException e){if(e.SocketErrorCode!=SocketError.TimedOut)throw;}
            }
        }
        return "";
    }
    static string TryRead(Func<bool> query){
        Mi.Reset();
        try{return query()?"OK":"формат ответа не подтверждён";}
        catch(SocketException e){return e.SocketErrorCode==SocketError.TimedOut?"тайм-аут":e.SocketErrorCode.ToString();}
        catch(Exception e){return e.GetType().Name;}
    }
    internal static int Check(){
        var report=new StringBuilder(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")+" · Mijia Tray\r\n");
        int status=2;
        try{
            var local=LanStore.Ethernet();
            var config=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"MijiaTray.json");
            var prefs=File.Exists(config)?new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Config>(File.ReadAllText(config)):null;
            bool lan=prefs!=null&&prefs.YeelightLan;
            string host="";
            try{host=Discover(local);}catch(SocketException){if(!lan)throw;}
            if(host==""&&lan&&LanStore.Allowed(prefs.Host,local)){
                report.AppendLine("Нет ответа на поиск miIO. Проверяем сохранённый адрес через Yeelight LAN.");
                host=prefs.Host;
            }else if(host!="")report.AppendLine("Лампа ответила на поиск miIO. Идентификатор совпал.");
            if(host==""){report.AppendLine("Нет подтверждённого ответа лампы на обнаружение.");}
            else {
                report.AppendLine("Проверяем через Ethernet. Адрес "+host);
                if(LanStore.CachedAddress()!=host)report.AppendLine("MAC пока не подтверждён кэшем соседей.");
                else report.AppendLine("MAC совпал.");
                Mi.Host=host;Mi.Local=local;LanStore.Configure(host);
                if(lan){
                  string result=TryRead(()=>Yeelight.State()[1] is bool);
                  report.AppendLine("Чтение через Yeelight LAN, TCP 55443 — "+result);
                  status=result=="OK"?0:1;
                }else{
                string info=TryRead(()=>{var d=(Dictionary<string,object>)Mi.Call("miIO.info",new object[0])["result"];LanStore.Mac(d);return true;});
                report.AppendLine("Модель через miIO.info — "+info);
                string miot=TryRead(()=>Lamp.State()[1] is bool);
                report.AppendLine("Состояние через get_properties — "+miot);
                if(miot!="OK"){
                    string prop=TryRead(()=>{var v=(ArrayList)Mi.Call("get_prop",new[]{"power","bright","ct"})["result"];
                      return v!=null && v.Count==3 && (Convert.ToString(v[0])=="on"||Convert.ToString(v[0])=="off");});
                    report.AppendLine("Состояние через get_prop — "+prop);
                }
                status=info=="OK"&&miot=="OK"?0:1;
                report.AppendLine(status==0?"Проверено чтение состояния.":"Управление не подтверждено. Настройки не изменены.");}
            }
        }catch(Exception e){report.AppendLine("Проверка прервана — "+e.GetType().Name);}
        try{File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"LAN-status.txt"),report.ToString(),Encoding.UTF8);}catch{return 3;}
        return status;
    }
}
