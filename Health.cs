using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Diagnostics;
using System.Net.Sockets;

internal sealed class Health {
 static string L(string key){return Tray.L(key);}
 internal class Entry {
   public DateTime At;
   public int Ok,WifiDrop,Ms,Timeouts,Recovery;
   public string Detail;
   public string Line(){
     return string.Join("\t",At.ToString("o"),Ok,WifiDrop,Ms,Timeouts,Recovery,Detail);
   }
 }
 public readonly string PathName;
 readonly List<Entry> rows=new List<Entry>();
 public DateTime LastOk,Since;
 DateTime lost,lastTrim;
 public string LastError="—",StorageError="";
 public int LastMs=-1,LastRecovery=-1;
 bool hadWifi;
 public Health(bool load,string path=null){
   PathName=path??Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"connection.tsv");
   if(!load)return;
   try{
     if(File.Exists(PathName))foreach(var line in File.ReadLines(PathName)){
       var f=line.Split('\t');DateTime t;
       if(f.Length!=7||!DateTime.TryParse(f[0],null,System.Globalization.DateTimeStyles.RoundtripKind,out t)||t<DateTime.UtcNow.AddDays(-1))continue;
       int ok,wifi,ms,to,rec;
       if(!int.TryParse(f[1],out ok)||!int.TryParse(f[2],out wifi)||!int.TryParse(f[3],out ms)||!int.TryParse(f[4],out to)||!int.TryParse(f[5],out rec))continue;
       rows.Add(new Entry{At=t,Ok=ok,WifiDrop=wifi,Ms=ms,Timeouts=to,Recovery=rec,Detail=f[6]});
       if(ok==1){LastOk=t;LastMs=ms;}else LastError=f[6];
       if(rec>=0)LastRecovery=rec;
     }
   }catch(IOException){StorageError=L("Журнал занят");}catch(UnauthorizedAccessException){StorageError=L("Нет доступа к журналу");}
 }
 public void Mark(bool ok,bool associated,bool wifiDown,int ms,int timeouts,string detail){
    var now=DateTime.UtcNow;
    int drop=hadWifi&&wifiDown?1:0;
    if(wifiDown||associated)hadWifi=associated;
    int recovery=-1;
    if(ok){
      if(Since==DateTime.MinValue)Since=now;
      LastOk=now;LastMs=ms;
      if(lost!=DateTime.MinValue)LastRecovery=recovery=(int)Math.Max(0,(now-lost).TotalSeconds);
      lost=DateTime.MinValue;
    }else{
      if(lost==DateTime.MinValue)lost=now;
      Since=DateTime.MinValue;LastError=detail;
    }
    var row=new Entry{At=now,Ok=ok?1:0,Ms=ms,WifiDrop=drop,Timeouts=timeouts,Recovery=recovery,Detail=detail.Replace('\t',' ').Replace('\r',' ').Replace('\n',' ')};
    rows.Add(row);
    try{
      if(rows.Count>30000||now-lastTrim>TimeSpan.FromMinutes(10)){
        if(rows.Count>30000)rows.RemoveRange(0,rows.Count-25000);
        rows.RemoveAll(r=>r.At<now.AddHours(-24));
        File.WriteAllLines(PathName+".tmp",rows.Select(r=>r.Line()),Encoding.UTF8);
        if(File.Exists(PathName))File.Replace(PathName+".tmp",PathName,null);else File.Move(PathName+".tmp",PathName);
        lastTrim=now;
      }else File.AppendAllText(PathName,row.Line()+"\r\n",Encoding.UTF8);
      StorageError="";
    }catch(IOException){StorageError=L("Журнал занят");}catch(UnauthorizedAccessException){StorageError=L("Нет доступа к журналу");}
 }
 public string Totals(){
   var window=rows.Where(r=>r.At>=DateTime.UtcNow.AddHours(-24)).ToList();
   var good=window.Where(r=>r.Ok==1).ToList();
   double measured=0,passed=0;
   for(int i=1;i<window.Count;i++){
     double dt=(window[i].At-window[i-1].At).TotalSeconds;
     if(dt>0&&dt<=75){measured+=dt;if(window[i-1].Ok==1)passed+=dt;}
   }
   string coverage=measured>0?((int)(measured/3600)).ToString()+L(" ч ")+((int)(measured/60)%60).ToString("00")+L(" мин · ≈ ")+(100*passed/measured).ToString("F1")+"%":L("нет интервалов");
   int outages=0;for(int j=1;j<window.Count;j++)if(window[j-1].Ok==1&&window[j].Ok==0)outages++;
   string ratio=window.Count==0?"—":(100.0*good.Count/window.Count).ToString("F1")+"%";
   return L("За последние 24 ч\nУспешные проверки   ")+good.Count+L(" из ")+window.Count+"  ·  "+ratio+
   L("\nНаблюдение   ")+coverage+L("\nПотери связи   ")+outages+L("\nОбрывы Wi-Fi   ")+window.Sum(r=>r.WifiDrop)+L("  ·  Тайм-ауты UDP   ")+window.Sum(r=>r.Timeouts)+
   L("\nСреднее / максимум   ")+(good.Count==0?"—":Math.Round(good.Average(r=>r.Ms))+" / "+good.Max(r=>r.Ms)+L(" мс"))+
   (StorageError==""?"":"\n"+StorageError);
 }
}

partial class Tray {
 Health history;
 string phase=L("Поиск лампы"),firmware="—";
 bool manual,refreshModel=true,diagnosing;
 int epoch;
 DateTime retryAt;
 TextBlock details;
 DispatcherTimer detailsTimer;
 static readonly int[] schedule={1,2,5,10,15,30};
 static int DelaySeconds(int failures){return schedule[Limit(failures-1,0,5)];}
 static string LanPhase(bool found,bool refused,bool auth){
   if(!found)return L("Лампа недоступна");
   if(auth)return L("Лампа найдена · нет доступа");
   return L(refused?"Лампа найдена · LAN закрыт":"Лампа найдена · нет ответа LAN");
 }
 static string Fault(Exception e){
   if(e is PortUnavailable)return L(e.Message);
   var se=e as SocketException;
   if(se!=null)return se.SocketErrorCode==SocketError.TimedOut?L("Нет ответа miIO"):L("Сеть · ")+se.SocketErrorCode;
   return e.GetType()==typeof(Exception)&&e.Message.Length<105&&!e.Message.Contains("{")?e.Message:L("Ошибка miIO · ")+e.GetType().Name;
 }
 void ResumeLink(){
   if(!test&&!quitting)KeysInstall();
     ResetSession();
   powerOwner=null;epoch++;hold.Stop();pending.Clear();online=false;refreshModel=true;
   phase=cfg.YeelightLan?L("Поиск в локальной сети"):L("Восстановление miIO");reason=L("Возобновление работы");
   history.Since=DateTime.MinValue;
   PaintState();IconUpdate();Later(cfg.YeelightLan&&cfg.StopFlows?150:900);
 }
 void Changed(bool drop){
   if(quitting)return;
   if(drop){
     epoch++;pending.Clear();hold.Stop();online=false;refreshModel=true;
     phase=L("Поиск лампы");reason=L("Wi-Fi отключён");
     if(history!=null)history.Mark(false,false,true,-1,0,reason);
     PaintState();IconUpdate();
   }
   if(!pending.Any())Later(drop?1000:600);
 }
 void Recheck(bool join){
   if(busy){refresh=true;manual|=join;refreshModel=true;return;}
   manual=join;refreshModel=true;if(!cfg.YeelightLan)fail=0;Later(1);
 }
 static string Elapsed(DateTime since){
   if(since==DateTime.MinValue)return "—";
   var d=DateTime.UtcNow-since;
   return ((int)d.TotalHours).ToString("00")+d.ToString(@"\:mm\:ss");
 }
 void DisplayHealth(){
   if(details==null||history==null)return;
   int wait=Math.Max(0,(int)Math.Ceiling((retryAt-DateTime.UtcNow).TotalSeconds));
   var last=history.LastOk==DateTime.MinValue?"—":history.LastOk.ToLocalTime().ToString("dd.MM HH:mm:ss");
   details.Text=L("Лампа   ")+cfg.Host+L("   ·   ПК   ")+(Wifi.Address==""?"—":Wifi.Address)+
     L("\nСигнал   ")+(Wifi.Quality<0?"—":Wifi.Quality+"%")+L("   ·   Ответ   ")+(history.LastMs<0?"—":history.LastMs+L(" мс"))+
     L("\nПоследний ответ   ")+last+L("\nНа связи   ")+Elapsed(history.Since)+
     (cfg.YeelightLan?(recovery.Backup?"\nmiIO   ·   UDP 54321":"\nYeelight LAN   ·   TCP 55443"):L("\nАвтовозврат Wi-Fi   ")+(cfg.Reconnect?L("включён"):L("выключен")))+
     (!online&&!busy&&wait>0?L("   ·   повтор через ")+wait+L(" с"):"")+
     L("\nПоследний сбой   ")+history.LastError+
     L("\nВосстановление   ")+(history.LastRecovery<0?"—":history.LastRecovery+L(" с"))+
     "\n\n"+history.Totals()+
     (diagnosing?L("\n\nДиагностика")+(cfg.YeelightLan?"":L("\nПрошивка   ")+firmware)+(cfg.YeelightLan?"\nYeelight  ·  TCP 55443   ·   ":"\nmiIO  ·  UDP 54321   ·   ")+(online?L("есть ответ"):reason)+"\n"+Wifi.LastAction:"");
 }
 void AddConnection(StackPanel pages){
   details=Text("",13,sub);details.TextWrapping=TextWrapping.Wrap;details.Margin=new Thickness(0,5,8,10);
   pages.Children.Add(details);
   var buttons=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
   buttons.Children.Add(Btn(L("Переподключить"),()=>Recheck(true),L("Повторное подключение только к сети лампы")));
   buttons.Children.Add(Btn(L("Проверить"),()=>Recheck(false)));
   buttons.Children.Add(Btn(L("Диагностика"),()=>{diagnosing=!diagnosing;DisplayHealth();if(diagnosing)Recheck(false);}));
   buttons.Children.Add(Btn(L("Открыть журнал"),()=>{
     try{if(File.Exists(history.PathName))Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"notepad.exe"),"\""+history.PathName+"\""){UseShellExecute=false});}
     catch{connection.Text=L("Журнал рядом с программой · connection.tsv");}
   }));
   if(cfg.YeelightLan)buttons.Children.Add(Btn(englishUI?"Check miIO backup":"Резерв miIO",()=>{
     if(test)return;
     try{Process.Start(new ProcessStartInfo(System.Windows.Forms.Application.ExecutablePath,englishUI?"--backup-en":"--backup"){UseShellExecute=false});}
     catch{details.Text=englishUI?"Could not start check":"Проверка не запустилась";}
   }));
   foreach(Button b in buttons.Children)b.Margin=new Thickness(2);
   pages.Children.Add(buttons);DisplayHealth();
   detailsTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
   detailsTimer.Tick+=delegate{if(details!=null&&details.IsVisible)DisplayHealth();};detailsTimer.Start();
   options.Closed+=delegate{detailsTimer.Stop();details=null;diagnosing=false;};
 }
}
