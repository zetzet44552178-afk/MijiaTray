using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Linq;
using System.Diagnostics;
using System.Collections;
using System.Collections.Generic;
using F=System.Windows.Forms;
internal static class RouterStatus {
    // Called in a separate process, so a failed check cannot alter the live session.
    internal static byte[] ParseLocalToken(string text){
        if(text==null||text.Length!=32||!text.All(Uri.IsHexDigit))throw new FormatException();
        return Enumerable.Range(0,16).Select(i=>Convert.ToByte(text.Substring(i*2,2),16)).ToArray();
    }
    internal static int CheckBackup(string input=null){
        try{
            var candidate=input==null?null:ParseLocalToken(input);
            var pair=LanStore.Read();
            var cfg=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Config>(
                File.ReadAllText(Path.Combine(LanStore.Folder,"MijiaTray.json")));
            var local=LanStore.Ethernet();
            string address=Discover(local,cfg.Host);
            if(address==""||LanStore.CachedAddress(address)!=address)return 2;
            Mi.Local=local;Mi.Host=address;Mi.Reset();LanStore.Configure(address);
            var existing=Mi.LanToken;
            if(candidate!=null)Mi.LanToken=(h,id)=>{
                existing(h,id); // Enforce the pinned device ID for every handshake.
                return candidate;
            };
            string mac;
            try{
                var info=(Dictionary<string,object>)Mi.Call("miIO.info",new object[0])["result"];
                mac=LanStore.Mac(info);
            }catch(SocketException e){
                if(e.SocketErrorCode!=SocketError.TimedOut)throw;
                Mi.Reset();
                if(!(Lamp.State()[1] is bool))return 4;
                // A manual replacement always requires a verified model and MAC.
                return candidate==null?5:6;
            }
            if(!(Lamp.State()[1] is bool))return 4;
            if(candidate!=null){
                if(local!=LanStore.Ethernet()||address!=LanStore.CachedAddress(address)||
                    !LanStore.Read().SequenceEqual(pair))return 2;
                LanStore.Save(mac,pair.Take(4).Concat(candidate).ToArray());
            }
            return 0;
        }catch(FormatException){return 1;}
        catch(SocketException e){return e.SocketErrorCode==SocketError.TimedOut?3:4;}
        catch{return 4;}
        finally{Mi.Reset();Mi.LanToken=null;}
    }
    internal static void BackupDialog(bool en){
        F.Application.EnableVisualStyles();
        using(var form=new F.Form()){
          form.Text="Mijia Tray  ·  miIO";
          form.FormBorderStyle=F.FormBorderStyle.FixedDialog;form.MaximizeBox=false;
          form.Font=new System.Drawing.Font("Segoe UI",10);
          form.ClientSize=new System.Drawing.Size(500,295);
          form.StartPosition=F.FormStartPosition.Manual;
          var bounds=F.Screen.PrimaryScreen.WorkingArea;
          form.Location=new System.Drawing.Point(bounds.Left+Math.Max(0,(bounds.Width-form.Width)/2),bounds.Top+Math.Max(0,(bounds.Height-form.Height)/2));
          var note=new F.Label{Left=20,Top=15,Width=460,Height=85,Text=en?
            "Check the saved miIO token without changing the light. If you have a current token for this lamp, enter it below. It is saved locally only after verification. Never enter your Wi-Fi password.":
            "Проверьте резервный доступ без изменения света. Если есть актуальный токен miIO этой лампы, его можно заменить после проверки. Пароль Wi-Fi сюда вводить нельзя."};
          var box=new F.TextBox{Left=20,Top=102,Width=460,UseSystemPasswordChar=true};
          var check=new F.Button{Left=20,Top=144,Width=218,Height=38,Text=en?"Check saved token":"Проверить сохранённый"};
          var save=new F.Button{Left=250,Top=144,Width=230,Height=38,Enabled=false,Text=en?"Verify and save":"Проверить и сохранить"};
          var status=new F.Label{Left=20,Top=199,Width=459,Height=90,Text=en?"Optional token · 32 hexadecimal characters":"Токен необязателен. Формат — 32 шестнадцатеричных символа."};
          box.TextChanged+=delegate{save.Enabled=box.Text.Length==32;};
          bool running=false;
          form.FormClosing+=(s,e)=>{if(running)e.Cancel=true;};
          EventHandler run=async (sender,e)=>{
            if(running)return;
            running=true;
            string value=sender==save?box.Text:null;
            box.Clear();box.Enabled=check.Enabled=save.Enabled=false;
            status.Text=en?"Checking lamp…":"Проверяю лампу…";
            int code=await System.Threading.Tasks.Task.Run(()=>CheckBackup(value));
            string[] results=en?new[]{
              value==null?"miIO read verified.":"Token verified and saved for this Windows user.",
              "Expected 32 hexadecimal characters.","Could not confirm the paired device.",
              "No authenticated reply. The token may have changed.","Could not verify access. The saved token was not replaced.",
              "Property reads work. LAN reactivation is unconfirmed.","Model verification failed. Token unchanged."}:
              new[]{value==null?"Чтение через miIO подтверждено.":"Токен проверен и сохранён для текущего пользователя Windows.",
              "Нужны 32 шестнадцатеричных символа.","Не удалось подтвердить адрес привязанной лампы.",
              "Лампа не ответила на запрос с токеном. Возможно, токен изменился.","Проверка не пройдена. Токен не заменён.",
              "Свойства читаются, включение LAN не подтверждено.","Не подтверждена модель. Токен не заменён."};
            value=null;status.Text=results[code];running=false;box.Enabled=check.Enabled=true;
          };
          check.Click+=run;save.Click+=run;
          form.Controls.AddRange(new F.Control[]{note,box,check,save,status});
          F.Application.Run(form);
        }
    }
    internal static bool Matches(byte[] reply,byte[] id){
        return reply!=null&&reply.Length==32&&reply[0]==33&&reply[1]==49&&
           reply[2]==0&&reply[3]==32&&id.Length==4&&id.SequenceEqual(reply.Skip(8).Take(4));
    }
    internal static string Discover(string local,string known=null){
        var id=LanStore.Read().Take(4).ToArray();
        string cached=LanStore.Allowed(known,local)?LanStore.CachedAddress(known):"";
        if(cached=="")cached=LanStore.CachedAddress();
        string confirmed=FindPairedAddress(local,cached,
            ()=>LanStore.CachedAddress(null,cached),ip=>Query(local,id,ip,850));
        if(confirmed!="")return confirmed;
        return Query(local,id,null,2500);
    }
    // Windows can retain both the expired DHCP lease and a new address for the
    // paired MAC. A cache entry alone never proves identity. Query checks the ID.
    internal static string FindPairedAddress(string local,string cached,Func<string> alternate,Func<string,string> probe){
        if(!LanStore.Allowed(cached,local))return "";
        for(int i=0;i<2;i++){
            string ip=i==0?cached:alternate();
            if(i==1&&(ip==cached||!LanStore.Allowed(ip,local)))break;
            try{if(probe(ip)==ip)return ip;}catch(SocketException){}
        }
        return "";
    }
    static string Query(string local,byte[] id,string direct,int waitMs){
        using(var s=new UdpClient(new IPEndPoint(IPAddress.Parse(local),0))){
            s.EnableBroadcast=direct==null;
            var hello=new byte[]{33,49,0,32}.Concat(Enumerable.Repeat((byte)255,28)).ToArray();
            s.Send(hello,32,new IPEndPoint(IPAddress.Parse(direct??HomeNetwork.Broadcast(local)),54321));
            var watch=Stopwatch.StartNew();
            while(watch.ElapsedMilliseconds<waitMs){
                IPEndPoint src=null;
                try{
                    s.Client.ReceiveTimeout=Math.Max(1,waitMs-(int)watch.ElapsedMilliseconds);
                    var r=s.Receive(ref src);
                    string ip=src.Address.ToString();
                    if((direct==null||ip==direct)&&src.Port==54321&&LanStore.Allowed(ip,local)&&Matches(r,id))return ip;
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
            try{host=Discover(local,lan?prefs.Host:null);}catch(SocketException){if(!lan)throw;}
            if(host==""&&lan&&LanStore.Allowed(prefs.Host,local)){
                report.AppendLine("Нет ответа на поиск miIO. Проверяем сохранённый адрес через Yeelight LAN.");
                host=prefs.Host;
            }else if(host!="")report.AppendLine("Лампа ответила на поиск miIO. Идентификатор совпал.");
            if(host==""){report.AppendLine("Нет подтверждённого ответа лампы на обнаружение.");}
            else {
                report.AppendLine("Проверяем через Ethernet. Адрес "+host);
                if(LanStore.CachedAddress(host)!=host)report.AppendLine("MAC пока не подтверждён кэшем соседей.");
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
