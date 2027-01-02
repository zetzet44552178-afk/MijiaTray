using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Web.Script.Serialization;

class Wizard:Form{
 static bool repair;
 static bool attemptedRepair;
 internal static bool MatchesPair(byte[] saved,byte[] session){
    return saved!=null&&saved.Length==26&&session!=null&&session.Length==20&&saved.Take(4).SequenceEqual(session.Take(4));
 }
 static void JoinAfterReset(){
    // Only the single saved lamp profile on an idle Wi-Fi adapter.
    for(int i=0;i<24;i++){
       try{Wifi.Prepare(true,"10.10.1.1","",false);return;}
       catch{if(i==23)throw;System.Threading.Thread.Sleep(900);}
    }
 }
 TextBox ssid,pass,ip;
 CheckBox ack;
 Label status;
 Button send,check,search;
 bool running,sent;
 static string Base {get{return AppDomain.CurrentDomain.BaseDirectory;}}
 static string Attempt {get{return Path.Combine(Base,"wifi-requested.flag");}}
 static string Result {get{return Path.Combine(Base,"router-result.txt");}}
 static void Report(string s){try{File.WriteAllText(Result,DateTime.Now.ToString("s")+"  "+s,Encoding.UTF8);}catch{}}
 static string Direct(bool enroll=false){
    Mi.Reset();Mi.Host="10.10.1.1";
    Mi.Local=Wifi.Prepare(false,Mi.Host,"",false);
    LanStore.Configure(Mi.Host);
    var info=(Dictionary<string,object>)Mi.Call("miIO.info",new object[0])["result"];
    if(!"yeelink.light.lamp22".Equals(info["model"])||!(Lamp.State()[1] is bool))
       throw new InvalidOperationException();
    if(repair&&!MatchesPair(LanStore.Read(),Mi.ActiveSession()))throw new InvalidOperationException();
    return LanStore.Mac(info,enroll&&!repair);
 }
 internal static void EnsureLan(Func<object[]> read,Action enable){
    try{if(read()[1] is bool)return;throw new InvalidDataException();}
    catch(PortUnavailable){enable();}
    if(!(read()[1] is bool))throw new InvalidDataException();
 }
 static string Provision(string name,string secret){
    string mac;
    try{LanStore.Ethernet();}
    catch{return "Нужна одна домашняя сеть Ethernet с маской 255.255.255.0 и шлюзом. Данные не отправлены.";}
    try{if(repair)JoinAfterReset();mac=Direct(true);}
    catch{return "Проверьте Wi-Fi лампы и профиль yeelink-light-lamp22 в Windows. Не удалось подтвердить модель или привязку. Данные не отправлены.";}
    try{
       EnsureLan(Yeelight.ProbeSetup,()=>{
          var ack=(System.Collections.ArrayList)Mi.Call("set_ps",new[]{"cfg_lan_ctrl","1"})["result"];
          if(ack.Count!=1||!"ok".Equals(ack[0]))throw new InvalidOperationException();
          System.Threading.Thread.Sleep(1200);
       });
    }catch{return "Лампа не подтвердила Yeelight LAN на TCP 55443. Данные Wi-Fi не отправлены. Проверьте совместимость прошивки.";}
    try{
       if(Direct()!=mac)throw new InvalidOperationException();
       LanStore.Save(mac,Mi.ActiveSession());
       if(Wifi.Prepare(false,Mi.Host,Mi.Local,false)!=Mi.Local)throw new InvalidOperationException();
    }catch{return "Не удалось повторно подтвердить лампу и сохранить привязку. Данные не отправлены.";}
    try{if(repair)attemptedRepair=true;else using(File.Open(Attempt,FileMode.CreateNew,FileAccess.Write)){}}
    catch{return "Повтор заблокирован. Сначала проверьте состояние устройства.";}
    try{
       var reply=Mi.Call("miIO.config_router",new {ssid=name,passwd=secret,uid=0});
       return reply.ContainsKey("result")?"Лампа ответила. Ждём выдачи адреса роутером.":"Нет подтверждения настройки. Проверьте адрес.";
    }catch(InvalidOperationException){return "Лампа отклонила команду настройки. Повтора не будет.";}
    catch{return "Подтверждения нет. Проверьте, появилась ли лампа на роутере. Запрос не повторится.";}
    finally{Mi.Reset();}
 }
 internal static string ConfigureTray(string previous,string address,string local){
    if(!LanStore.Allowed(address,local))throw new ArgumentException();
    var js=new JavaScriptSerializer();
    var obj=previous==null?new Config():js.Deserialize<Config>(previous);
    if(obj==null||obj.Modes==null||obj.Keys==null)throw new InvalidDataException();
    obj.Host=address;obj.Local=local;obj.Reconnect=false;obj.YeelightLan=true;
    return js.Serialize(obj);
 }
 static string Verify(string address){
    try{
       var local=LanStore.Ethernet();
       if(!LanStore.Allowed(address,local))return "Нужен адрес лампы в той же сети /24, что и ПК. Проверьте список клиентов роутера.";
       Mi.Reset();Mi.Host=address;Mi.Local=local;LanStore.Configure(address);
       var state=Yeelight.State();
       if(!(state[1] is bool))throw new InvalidOperationException();
       // The running tray owns its settings. It rediscovers the paired device itself.
       if(repair)return "Связь с лампой подтверждена по Yeelight LAN. Закройте мастер. Mijia Tray обновит статус автоматически.";
       string source=Path.Combine(Base,"MijiaTray.json");
       var previous=File.Exists(source)?File.ReadAllText(source):null;
       File.WriteAllText(source+".new",ConfigureTray(previous,address,local));
       if(File.Exists(source))File.Replace(source+".new",source,null);else File.Move(source+".new",source);
       return "Проверено через Ethernet. Yeelight LAN работает. Можно закрыть это окно.";
    }catch{return "Управление не подтверждено. Проверьте IP, доступ между Wi-Fi и Ethernet и возможную смену токена. Настройки приложения не переключены.";}
 }
 internal static bool Valid(string n,string p){
    return !string.IsNullOrWhiteSpace(n)&&!n.Any(char.IsControl)&&Encoding.UTF8.GetByteCount(n)<=32&&
        p.Length>=8&&p.Length<=63&&p.All(c=>c>=32&&c<=126);
 }
 Label Line(string t,int y,int h,int size=10,bool strong=false){
    var l=new Label{Text=t,Left=24,Width=506,Top=y,Height=h,Font=new Font("Segoe UI",size,strong?FontStyle.Bold:FontStyle.Regular),ForeColor=Color.FromArgb(223,232,240)};
    Controls.Add(l);return l;
 }
 TextBox Box(int y,int width){
    var t=new TextBox{Top=y,Left=24,Width=width,Font=new Font("Segoe UI",12),MaxLength=64}; Controls.Add(t);return t;
 }
 Button Btn(string t,int x,int y,int w){
    var b=new Button{Text=t,Top=y,Left=x,Width=w,Height=36,FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(42,65,84),ForeColor=Color.White};
    b.FlatAppearance.BorderSize=0;Controls.Add(b);return b;
 }
 void Mode(bool busy){
    running=busy;sent=repair?attemptedRepair:File.Exists(Attempt);
    send.Enabled=!busy&&!sent&&ack.Checked;
    ssid.Enabled=pass.Enabled=ack.Enabled=!sent&&!busy;
    check.Enabled=search.Enabled=ip.Enabled=!busy;
 }
 async Task Discover(bool auto){
    string value=ip.Text.Trim();
    Mode(true);
    try{
      if(auto||value==""){
        for(int i=0;i<(auto?15:1);i++){
          if(auto)await Task.Delay(3000);
          value=await Task.Run(()=>RouterStatus.Discover(LanStore.Ethernet()));
          if(value!="")break;
        }
      }
      if(value==""){status.Text="Лампа не ответила на поиск. Введите IP лампы из списка клиентов роутера и нажмите «Проверить IP».";return;}
      ip.Text=value;status.Text="Проверка адреса и свойств лампы…";
      status.Text=await Task.Run(()=>Verify(value));Report(status.Text);
    }catch{status.Text="Данные перехода не найдены или недоступны для текущей учётной записи.";}
    finally{Report(status.Text);Mode(false);}
 }
 async void Submit(object sender,EventArgs e){
    if(running||sent||!ack.Checked)return;
    string name=ssid.Text;
    if(!Valid(name,pass.Text)){status.Text="SSID до 32 байт. Пароль WPA2 от 8 до 63 печатных символов ASCII.";return;}
    if(MessageBox.Show(this,"Разрешить управление без пароля через Yeelight LAN и один раз передать лампе данные сети «"+name+"»? Лампа может потерять текущую привязку miIO. Переход на роутер не гарантирует работу без облака.","Подключение лампы",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
    Mode(true);
    string secret=pass.Text;pass.Clear();
    status.Text=repair?"Подключаемся к сохранённой точке лампы и проверяем привязку…":"Проверяем лампу перед передачей…";
    try{status.Text=await Task.Run(()=>Provision(name,secret));}
    catch{status.Text="Ошибка подключения. Проверьте состояние лампы.";}
    finally{secret=null;Report(status.Text);Mode(false);}
    if(sent&&!status.Text.Contains("отклонила"))await Discover(true);
 }
 public Wizard(){
    Text="Mijia Tray · Настройка Wi-Fi";Font=new Font("Segoe UI",10);AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
    ClientSize=new Size(554,648);BackColor=Color.FromArgb(22,29,39);MaximizeBox=false;
    FormBorderStyle=FormBorderStyle.FixedDialog;StartPosition=FormStartPosition.CenterScreen;
    Line(repair?"Восстановление лампы 1S":"Подключение лампы 1S",18,38,17,true);
    Line("Yeelight LAN · 2,4 ГГц. Устройства в этой сети смогут управлять светом без пароля. Желательна отдельная сеть с доступом с ПК.",62,58);
    Line("Имя сети Wi-Fi",125,25);ssid=Box(151,506);
    Line("Пароль WPA2",190,24);pass=Box(216,506);pass.UseSystemPasswordChar=true;
    Line("Сеть настройки лампы открыта. Есть риск перехвата данных. Пароль не записывается в файл. Токен miIO сохраняется через DPAPI Windows. Если токен изменится, управление может пропасть.",254,87);
    ack=new CheckBox{Top=344,Left=24,Width=508,Height=30,Text="Понимаю риск и разрешаю одну попытку подключения",ForeColor=Color.White};Controls.Add(ack);
    send=Btn("Подключить лампу к роутеру",24,382,506);
    Line("Проверка после подключения",437,27,11,true);
    ip=Box(475,198);ip.MaxLength=15;search=Btn("Найти адрес",230,472,139);check=Btn("Проверить IP",377,472,153);
    status=Line("Подключите Wi-Fi ПК к точке лампы и оставьте Ethernet подключённым к роутеру. Введите данные отдельной сети роутера.",527,108);status.ForeColor=Color.FromArgb(143,226,221);
    if(repair){
       StartPosition=FormStartPosition.Manual;
       var area=Screen.PrimaryScreen.WorkingArea;
       Location=new Point(area.Left+Math.Max(0,(area.Width-Width)/2),area.Top+Math.Max(0,(area.Height-Height)/2));
       status.Text="Только после сброса лампы. Оставьте Wi-Fi ПК свободным, Ethernet подключённым. Мастер сам найдёт сохранённую точку лампы и проверит её идентификатор. Профили света сохранятся.";
    }else if(File.Exists(Result))status.Text=File.ReadAllText(Result);
    Mode(false);ack.CheckedChanged+=(s,e)=>Mode(running);send.Click+=Submit;
    check.Click+=async(s,e)=>await Discover(false);search.Click+=async(s,e)=>{ip.Clear();await Discover(false);};
    FormClosing+=(s,e)=>{if(running)e.Cancel=true;};
 }
 [STAThread] static int Main(string[] args){
    Application.EnableVisualStyles();
    repair=string.Equals(Path.GetFileName(Application.ExecutablePath),"RestoreLamp.exe",StringComparison.OrdinalIgnoreCase);
    if(repair)try{LanStore.Read();}catch{return 4;}
    if(repair&&args.Length==1&&args[0]=="--check-pair")return 0;
    if(args.Length==1&&args[0]=="--preflight"){
      try{Direct();LanStore.Ethernet();return 0;}catch{return 2;}
    }
    if(args.Length==1&&args[0]=="--render"){
      using(var f=new Wizard())using(var bmp=new Bitmap(f.ClientSize.Width,f.ClientSize.Height)){using(var g=Graphics.FromImage(bmp)){g.Clear(f.BackColor);foreach(Control c in f.Controls){using(var item=new Bitmap(c.Width,c.Height)){c.DrawToBitmap(item,new Rectangle(0,0,c.Width,c.Height));g.DrawImageUnscaled(item,c.Left,c.Top);}}}bmp.Save("wizard.png");}return 0;
    }
    bool first;
    using(var mutex=new System.Threading.Mutex(true,repair?@"Local\MijiaTray_1S_22_repair":@"Local\MijiaTray_1S_22",out first)){
       if(!first){MessageBox.Show("Сначала выйдите из Mijia Tray через значок в трее и закройте другие окна мастера.","Mijia Tray");return 2;}
       var wizard=new Wizard();
       if(repair&&args.Length==2&&args[0]=="--ssid")wizard.ssid.Text=args[1];
       Application.Run(wizard);
    }
    return 0;
 }
}
