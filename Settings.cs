using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using Microsoft.Win32;
partial class Tray {
 Window options;
 TextBlock connection;
 const string run=@"Software\Microsoft\Windows\CurrentVersion\Run";
 static string KeyName(int k){
 return k==0?"Назначить":((k&CapsFlag)!=0?"Caps + ":"")+((k&512)!=0?"Ctrl + ":"")+((k&256)!=0?"Alt + ":"")+((k&1024)!=0?"Shift + ":"")+KeyInterop.KeyFromVirtualKey(k&255);
 }
 static bool LocalIP(string t){
 IPAddress a;if(!IPAddress.TryParse(t,out a))return false;
 var b=a.GetAddressBytes();return b.Length==4&&(b[0]==10||b[0]==192&&b[1]==168||b[0]==172&&b[1]>=16&&b[1]<=31);
 }
 void Settings(){EditSettings(null);}
 StackPanel[] sections;Action<int> selectSection;
 void EditSettings(Config imported){
 Dismiss();if(options!=null){options.Activate();return;}
 var c=imported??json.Deserialize<Config>(json.Serialize(cfg));
 var win=options=new Window{Title="Mijia Tray  ·  Настройки",Width=740,Height=585,MinWidth=680,MinHeight=420,WindowStartupLocation=WindowStartupLocation.CenterScreen,Background=baseBg,Foreground=ink,FontFamily=FontFamily,FontSize=14,ShowInTaskbar=false};
 win.Closed+=delegate{options=null;connection=null;selectSection=null;sections=null;};
 var dock=new DockPanel{Background=baseBg,Margin=new Thickness(19)};
 win.Content=dock;
 var menu=new StackPanel{Width=175,Margin=new Thickness(0,0,20,0)};
 var shell=new DockPanel();DockPanel.SetDock(menu,Dock.Left);shell.Children.Add(menu);
 string[] names={"Основные","Управление","Горячие клавиши","Внешний вид","Профили","Автоматизация","Подключение","Диагностика"};
 sections=names.Select(n=>new StackPanel()).ToArray();
 var pages=sections[0];
 var scroll=new ScrollViewer{HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,HorizontalContentAlignment=HorizontalAlignment.Stretch,Content=pages,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
 var foot=new DockPanel{Margin=new Thickness(0,12,0,0)};DockPanel.SetDock(foot,Dock.Bottom);dock.Children.Add(foot);
 var warning=Text("",12,System.Windows.Media.Brushes.Coral);warning.TextWrapping=TextWrapping.Wrap;DockPanel.SetDock(warning,Dock.Bottom);dock.Children.Add(warning);
 shell.Children.Add(scroll);dock.Children.Add(shell);
 var nav=new System.Collections.Generic.List<Button>();
 selectSection=index=>{
 for(int i=0;i<nav.Count;i++){nav[i].Background=i==index?card:System.Windows.Media.Brushes.Transparent;nav[i].Foreground=i==index?accent:sub;}
 scroll.Content=sections[index];scroll.ScrollToHome();
 };
 var brand=Text("Mijia Tray",21,ink,true);brand.Margin=new Thickness(10,6,0,20);menu.Children.Add(brand);
 for(int i=0;i<names.Length;i++){int idx=i;var label=Text(names[i],14,ink,true);label.Width=144;
 var btn=Btn(label,()=>selectSection(idx));btn.Margin=new Thickness(0,2,0,2);btn.Height=40;nav.Add(btn);menu.Children.Add(btn);}
 selectSection(0);
 Action<string> heading=s=>{var t=Text(s,17,accent,true);t.Margin=new Thickness(0,13,0,10);pages.Children.Add(t);};
 Action<string,FrameworkElement> field=(s,v)=>{var p=new DockPanel{Margin=new Thickness(0,3,9,4)};var check=v as CheckBox;
 if(check!=null){
 check.Cursor=Cursors.Hand;check.Template=(ControlTemplate)XamlReader.Parse("<ControlTemplate "+ns+@" TargetType='CheckBox'><Border x:Name='frame' CornerRadius='11' Width='40' Height='22' Background='#737B89' HorizontalAlignment='Left'><Ellipse x:Name='knob' Fill='White' Width='16' Height='16' Margin='3' HorizontalAlignment='Left'/></Border><ControlTemplate.Triggers><Trigger Property='IsChecked' Value='True'><Setter TargetName='frame' Property='Background' Value='#FFC367'/><Setter TargetName='knob' Property='HorizontalAlignment' Value='Right'/><Setter TargetName='knob' Property='Fill' Value='#352109'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");
 }
 v.Width=176;v.Height=30;Right(p,v);p.Children.Add(Text(s,14,ink));pages.Children.Add(p);};
 Func<string,TextBox> input=v=>new TextBox{Text=v,Background=card,Foreground=ink,CaretBrush=ink,BorderBrush=sub,Padding=new Thickness(6,1,3,1),VerticalContentAlignment=VerticalAlignment.Center};
 Func<string,bool,CheckBox> toggle=(label,value)=>{var x=new CheckBox{IsChecked=value,VerticalContentAlignment=VerticalAlignment.Center};field(label,x);return x;};
 heading("Основные");
 var theme=new ComboBox{ItemsSource=new[]{"Системная","Тёмная","Светлая"},SelectedIndex=c.Theme,VerticalContentAlignment=VerticalAlignment.Center};

 bool start=false;try{start=string.Equals(Convert.ToString(Registry.GetValue(@"HKEY_CURRENT_USER\"+run,"MijiaTray",null)).Trim('"'),System.Windows.Forms.Application.ExecutablePath,StringComparison.OrdinalIgnoreCase);}catch(System.Security.SecurityException){}
 var auto=new CheckBox{IsChecked=start,VerticalContentAlignment=VerticalAlignment.Center};field("Запускать с Windows",auto);
 heading("Перенос настроек");
 var tip=Text("Профили, оформление и сочетания. Без адресов, токенов и правил запуска. Экспортируются сохранённые значения.",13,sub);
 tip.TextWrapping=TextWrapping.Wrap;tip.Margin=new Thickness(0,0,0,14);pages.Children.Add(tip);
 pages.Children.Add(Btn("Экспорт в JSON",()=>{try{
 var f=new SaveFileDialog{Filter="JSON|*.json",FileName="Mijia-preferences.json"};
 if(f.ShowDialog(win)==true){
 if(string.Equals(Path.GetDirectoryName(f.FileName).TrimEnd('\\'),AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\'),StringComparison.OrdinalIgnoreCase)&&Path.GetFileName(f.FileName).StartsWith("MijiaTray.json",StringComparison.OrdinalIgnoreCase))throw new Exception("Выберите отдельное имя для экспорта.");
 File.WriteAllText(f.FileName,Portable(cfg));}
 }catch(Exception e){warning.Text=e.Message;}}));
 var import=Btn("Импорт из JSON",()=>{try{
 var f=new OpenFileDialog{Filter="JSON|*.json"};
 if(f.ShowDialog(win)==true){if(new FileInfo(f.FileName).Length>524288)throw new InvalidDataException();
 var next=ImportConfig(File.ReadAllText(f.FileName),cfg);win.Close();EditSettings(next);}
 }catch{warning.Text="Файл настроек не прошёл проверку.";}});import.Margin=new Thickness(0,8,0,12);pages.Children.Add(import);
 pages.Children.Add(Text("Импорт заменит профили и очистит правила после сохранения.",12,sub));
 if(imported!=null)warning.Text="Импортирован черновик. Для применения нажмите «Сохранить».";
 pages=sections[3];heading("Внешний вид");field("Тема",theme);
 var anim=new CheckBox{IsChecked=c.Animate,VerticalContentAlignment=VerticalAlignment.Center};field("Анимации",anim);
 heading("Экранный индикатор");
 var show=toggle("Показывать индикатор",c.Osd);
 var hideGame=toggle("Скрывать в играх и на полном экране",c.HideGame);
 var pos=new ComboBox{ItemsSource=new[]{"Сверху по центру","Снизу по центру","Справа сверху","Справа снизу"},SelectedIndex=c.Position,VerticalContentAlignment=VerticalAlignment.Center};field("Положение",pos);
 var scale=input(c.Scale.ToString());field("Размер, 70–160 %",scale);
 var opacity=input(c.Alpha.ToString());field("Непрозрачность, 30–100 %",opacity);
 pages=sections[1];heading("Управление");
 var step=input(c.Step.ToString());field("Шаг яркости, %",step);
 var kel=input(c.Kelvin.ToString());field("Шаг температуры, К",kel);
 var repeat=input(c.Repeat.ToString());field("Повтор, 60–1000 мс",repeat);
 var factor=input(c.Boost.ToString());field("Ускорение, от 1 до 4 раз",factor);
 var after=input(c.BoostAfter.ToString());field("Задержка ускорения, 300–5000 мс",after);
 heading("Значок в трее");
 pages.Children.Add(Text("Колесо   ·   яркость\nShift + колесо   ·   температура\nСредняя кнопка   ·   питание",14,sub));
 pages=sections[5];heading("Автоматизация");
 var automate=toggle("Включить правила",c.Automation);
 var help=Text("Введите время в формате 21:30 или имя процесса, например game.exe. Оба условия действуют независимо. Пустое поле отключает условие. При совпадении действует последняя строка.",13,sub);help.MaxWidth=462;help.HorizontalAlignment=HorizontalAlignment.Left;help.TextWrapping=TextWrapping.Wrap;help.Margin=new Thickness(0,8,0,16);pages.Children.Add(help);
 var rh=new DockPanel();var ah=Text("Приложение",13,accent,true);ah.Width=170;Right(rh,ah);var th=Text("Время",13,accent,true);th.Width=86;Right(rh,th);rh.Children.Add(Text("Профиль",13,accent,true));pages.Children.Add(rh);
 var rules=new StackPanel();pages.Children.Add(rules);
 pages=sections[4];heading("Профили");
 var group=new StackPanel();
 var rows=new System.Collections.Generic.Dictionary<Preset,TextBox[]>();
 Action<Preset> insert=m=>{
 var r=new DockPanel{Margin=new Thickness(0,3,10,3)};
 var name=input(m.Name);var b=input(m.B.ToString());var t=input(m.T.ToString());
 var rule=new DockPanel{Margin=new Thickness(0,4,0,4)};var time=input(m.At);var app=input(m.App);time.Height=app.Height=30;time.Width=78;app.Width=170;time.Margin=new Thickness(6,0,8,0);Right(rule,app);Right(rule,time);var title=Text(name.Text,14,ink);rule.Children.Add(title);rules.Children.Add(rule);name.TextChanged+=delegate{title.Text=name.Text;};
 var del=Btn("×",()=>{c.Modes.Remove(m);group.Children.Remove(r);rows.Remove(m);rules.Children.Remove(rule);},"Удалить");del.Width=32;Right(r,del);
 t.Width=72;b.Width=56;
 foreach(var x in new[]{t,b}){x.Margin=new Thickness(5,0,5,0);Right(r,x);}
 r.Children.Add(name);group.Children.Add(r);rows.Add(m,new[]{name,b,t,time,app});
 };
 var labels=new DockPanel{Margin=new Thickness(5,0,45,2)};
 var tc=Text("Свет, К",12,sub);tc.Width=78;Right(labels,tc);
 var bc=Text("Яркость, %",11,sub);bc.Width=68;Right(labels,bc);
 labels.Children.Add(Text("Название",12,sub));pages.Children.Add(labels);pages.Children.Add(group);
 foreach(var m in c.Modes)insert(m);
 pages.Children.Add(Btn("+   Добавить профиль",()=>{var m=new Preset("Новый",br,ct);c.Modes.Add(m);insert(m);rows[m][0].Focus();}));
 pages=sections[2];heading("Горячие клавиши");
 pages.Children.Add(Text("Удерживайте Caps, Ctrl или Alt и нажмите букву. Del — сброс.",12,sub));
 string[] actions={"Питание","Ярче","Темнее","Холоднее","Теплее","Теплее · дубль Caps","Холоднее · дубль Caps"};
 var bindings=c.Keys.Concat(c.Extra).ToArray();
 for(int i=0;i<7;i++){
 int j=i;Button b=null;b=Btn(KeyName(bindings[j]),()=>{b.Content="Нажмите клавиши";b.Focus();});
 b.LostKeyboardFocus+=delegate{b.Content=KeyName(bindings[j]);};
 b.PreviewKeyDown+=(o,e)=>{
 var k=e.Key==Key.System?e.SystemKey:e.Key;if(k==Key.Tab)return;e.Handled=true;
 int key=KeyInterop.VirtualKeyFromKey(k),mods=(int)Keyboard.Modifiers;
 if(k==Key.Delete||k==Key.Back)bindings[j]=0;
 else if(Down(CapsVK)&&((key>=65&&key<=90)||(key>=112&&key<=122)))bindings[j]=CapsFlag|key;
 else if(j<5&&(mods&3)!=0&&(mods&8)==0&&((key>=48&&key<=90)||(key>=96&&key<=135)))bindings[j]=(mods<<8)|key;
 b.Content=KeyName(bindings[j]);
 };field(actions[i],b);
 }
 Func<string,bool,CheckBox> option=(label,value)=>{var x=new CheckBox{IsChecked=value,VerticalContentAlignment=VerticalAlignment.Center};field(label,x);return x;};
 var profiles=option("Caps + 1–4 для профилей",c.ProfileKeys);
 var restore=option("Вернуть регистр",c.RestoreLock);
 heading("Исключения для игр");
 pages.Children.Add(Text("Имена процессов через запятую, например game.exe",12,sub));
 var exclude=input(c.Exclude);field("Игры",exclude);
 var keep=option("Оставить питание в играх",c.KeepPower);
 pages=sections[6];heading("Подключение");
 var hint=Text(c.YeelightLan?
    "Управление по локальной сети. При смене IP приложение попробует заново найти лампу. Для проверки запустите Check-LAN.cmd.":
    "Сначала подключитесь к Wi-Fi лампы yeelink-light-lamp22. Для работы через роутер выйдите из Mijia Tray и откройте RouterSetup.exe в папке программы.",12,sub);
 hint.TextWrapping=TextWrapping.Wrap;pages.Children.Add(hint);
 var recover=option("Восстановление LAN через miIO",c.AutoRestoreLan);recover.IsEnabled=c.YeelightLan;
 var reconnect=new CheckBox{IsChecked=c.Reconnect,VerticalContentAlignment=VerticalAlignment.Center,ToolTip="Только если Wi-Fi свободен и профиль лампы сохранён"};field("Возвращать Wi-Fi лампы",reconnect);reconnect.IsEnabled=!c.YeelightLan;
 connection=Text("",13,sub);connection.TextWrapping=TextWrapping.Wrap;pages.Children.Add(connection);PaintState();
 var host=input(c.Host);var local=input(c.Local);field("IP лампы",host);field("Локальный IP компьютера",local);
 pages=sections[7];heading("Диагностика");AddConnection(pages);
 var save=Btn("Сохранить",()=>{
 try{
 warning.Text="";
 if(!int.TryParse(step.Text,out c.Step)||c.Step<1||c.Step>100||!int.TryParse(kel.Text,out c.Kelvin)||c.Kelvin<1||c.Kelvin>3800)throw new Exception("Шаг яркости 1–100, температуры 1–3800.");
 foreach(var pair in rows){
 var m=pair.Key;var v=pair.Value;m.Name=v[0].Text.Trim();m.At=v[3].Text.Trim();m.App=v[4].Text.Trim();
 if(m.Name.Length==0||!int.TryParse(v[1].Text,out m.B)||m.B<1||m.B>100||!int.TryParse(v[2].Text,out m.T)||m.T<2700||m.T>6500)throw new Exception("Проверьте название, яркость 1–100 и температуру 2700–6500 К.");
 }
 c.Keys=bindings.Take(5).ToArray();c.Extra=bindings.Skip(5).ToArray();
 if(c.Keys.Where(x=>x!=0).GroupBy(x=>x).Any(g=>g.Count()>1))throw new Exception("Сочетания не должны повторяться.");
 c.Host=host.Text.Trim();c.Local=local.Text.Trim();
 if(!LocalIP(c.Host)||!LocalIP(c.Local)||c.Host==c.Local)throw new Exception("Укажите два разных локальных IPv4-адреса.");
 if(pending.Count!=0||busy){warning.Text="Дождитесь ответа лампы и сохраните ещё раз.";return;}
 if(!int.TryParse(repeat.Text,out c.Repeat)||c.Repeat<60||c.Repeat>1000)throw new Exception("Интервал повтора 60–1000 мс.");
 c.ProfileKeys=profiles.IsChecked==true;c.RestoreLock=restore.IsChecked==true;c.Osd=show.IsChecked==true;c.Exclude=exclude.Text.Trim();c.KeepPower=keep.IsChecked==true;
 c.Reconnect=reconnect.IsChecked==true;c.Theme=theme.SelectedIndex;c.Animate=anim.IsChecked==true;
 if(!int.TryParse(scale.Text,out c.Scale)||!int.TryParse(opacity.Text,out c.Alpha)||!int.TryParse(factor.Text,out c.Boost)||!int.TryParse(after.Text,out c.BoostAfter))throw new Exception("Введите целые числа.");
 c.Position=pos.SelectedIndex;c.HideGame=hideGame.IsChecked==true;c.Automation=automate.IsChecked==true;c.AutoRestoreLan=recover.IsChecked==true;Validate(c);
 var old=cfg;cfg=c;string error=KeysInstall();
 if(error!=""){cfg=old;KeysInstall();throw new Exception("Сочетание занято."+error);}
 try{
 SaveConfig(c);
 if(auto.IsChecked!=start)using(var k=Registry.CurrentUser.CreateSubKey(run)){
 if(auto.IsChecked==true)k.SetValue("MijiaTray","\""+System.Windows.Forms.Application.ExecutablePath+"\"");else k.DeleteValue("MijiaTray",false);}
 }catch{cfg=old;KeysInstall();throw;}
 win.Close();SetupRules();online=false;Build();Backdrop();Later(1);
 }catch(Exception e){warning.Text=e.Message;}
 });
 save.Width=126;save.Background=C("#FFC367");save.Foreground=System.Windows.Media.Brushes.Black;Right(foot,save);
 var cancel=Btn("Отмена",win.Close);cancel.Width=90;cancel.Margin=new Thickness(5,0,10,0);Right(foot,cancel);
 foot.Children.Add(Btn("Выйти из Mijia Tray",Quit));
 if(!test){win.Show();win.Activate();Later(1);}
 }
}
