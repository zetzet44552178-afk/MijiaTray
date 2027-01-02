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
 static string AppPath {get{return System.Windows.Forms.Application.ExecutablePath;}}
 static bool RunMatches(){
   try{return string.Equals(Convert.ToString(Registry.GetValue(@"HKEY_CURRENT_USER\"+run,"MijiaTray",null)).Trim('"'),AppPath,StringComparison.OrdinalIgnoreCase);}
   catch(System.Security.SecurityException){return false;}
   catch(UnauthorizedAccessException){return false;}
 }
 // Only manage this user's early logon task if it targets this exact portable copy.
 static object LogonTask(){
   try{
     dynamic svc=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
     svc.Connect();
     string sid=System.Security.Principal.WindowsIdentity.GetCurrent().User.Value;
     dynamic task=svc.GetFolder(@"\").GetTask("MijiaTray-Logon-"+sid);
     dynamic d=task.Definition;
     if(d.Actions.Count!=1||d.Actions.Item(1).Type!=0||d.Principal.RunLevel!=0||
        d.Principal.LogonType!=3||d.Triggers.Count!=1||d.Triggers.Item(1).Type!=9||
        !string.Equals((string)d.Actions.Item(1).Path,AppPath,StringComparison.OrdinalIgnoreCase)||
        !string.IsNullOrEmpty((string)d.Actions.Item(1).Arguments))return null;
     return task;
   }catch(System.Runtime.InteropServices.COMException){return null;}
    catch(UnauthorizedAccessException){return null;}
    catch(ArgumentNullException){return null;}
    catch(Microsoft.CSharp.RuntimeBinder.RuntimeBinderException){return null;}
 }
 static bool EarlyEnabled(){
   dynamic task=LogonTask();
   return task!=null&&(bool)task.Enabled;
 }
 static void ChangeStartup(bool enable){
   dynamic task=LogonTask();
   if(task!=null)task.Enabled=enable;
   if(task==null&&enable){
     using(var k=Registry.CurrentUser.CreateSubKey(run))k.SetValue("MijiaTray","\""+AppPath+"\"");
   }else if(RunMatches()){
     using(var k=Registry.CurrentUser.OpenSubKey(run,true))k.DeleteValue("MijiaTray",false);
   }
 }
 static string KeyName(int k){
 return k==0?L("Назначить"):((k&CapsFlag)!=0?"Caps + ":"")+((k&512)!=0?"Ctrl + ":"")+((k&256)!=0?"Alt + ":"")+((k&1024)!=0?"Shift + ":"")+KeyInterop.KeyFromVirtualKey(k&255);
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
 var win=options=new Window{Title=L("Mijia Tray  ·  Настройки"),Width=740,Height=637,MinWidth=680,MinHeight=420,WindowStartupLocation=WindowStartupLocation.CenterScreen,Background=baseBg,Foreground=ink,FontFamily=FontFamily,FontSize=14,ShowInTaskbar=false};
 win.Closed+=delegate{options=null;connection=null;selectSection=null;sections=null;};
 var dock=new DockPanel{Background=baseBg,Margin=new Thickness(19)};
 win.Content=dock;
 var menu=new StackPanel{Width=175,Margin=new Thickness(0,0,20,0)};
 var shell=new DockPanel();var navScroll=new ScrollViewer{Margin=new Thickness(0,0,10,0),Content=menu,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
 DockPanel.SetDock(navScroll,Dock.Left);shell.Children.Add(navScroll);
 string[] names={L("Основные"),L("Управление"),L("Горячие клавиши"),L("Внешний вид"),L("Профили"),L("Автоматизация"),L("Подключение"),L("Диагностика"),L("Быстрый доступ"),L("Программы"),L("Сценарии"),L("Устройства")};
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
 var btn=Btn(label,()=>selectSection(idx));btn.Margin=new Thickness(0,2,0,2);btn.Height=32;nav.Add(btn);menu.Children.Add(btn);}
 selectSection(0);
 Action<string> heading=s=>{var t=Text(s,17,accent,true);t.Margin=new Thickness(0,13,0,10);pages.Children.Add(t);};
 Action<string,FrameworkElement> field=(s,v)=>{var p=new DockPanel{Margin=new Thickness(0,3,9,4)};var check=v as CheckBox;
 if(check!=null){
 check.Cursor=Cursors.Hand;check.Template=(ControlTemplate)XamlReader.Parse("<ControlTemplate "+ns+@" TargetType='CheckBox'><Border x:Name='frame' CornerRadius='11' Width='40' Height='22' Background='#737B89' HorizontalAlignment='Left'><Ellipse x:Name='knob' Fill='White' Width='16' Height='16' Margin='3' HorizontalAlignment='Left'/></Border><ControlTemplate.Triggers><Trigger Property='IsChecked' Value='True'><Setter TargetName='frame' Property='Background' Value='#FFC367'/><Setter TargetName='knob' Property='HorizontalAlignment' Value='Right'/><Setter TargetName='knob' Property='Fill' Value='#352109'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");
 }
 v.Width=176;v.Height=30;Right(p,v);p.Children.Add(Text(s,14,ink));pages.Children.Add(p);};
 Func<string,TextBox> input=v=>new TextBox{Text=v,Background=card,Foreground=ink,CaretBrush=ink,BorderBrush=sub,Padding=new Thickness(6,1,3,1),VerticalContentAlignment=VerticalAlignment.Center};
 Func<string,bool,CheckBox> toggle=(label,value)=>{var x=new CheckBox{IsChecked=value,VerticalContentAlignment=VerticalAlignment.Center};field(label,x);return x;};
 heading(L("Основные"));var english=toggle("English interface",c.English);
 var theme=new ComboBox{ItemsSource=new[]{L("Системная"),L("Тёмная"),L("Светлая")},SelectedIndex=c.Theme,VerticalContentAlignment=VerticalAlignment.Center};

 bool start=!test&&(RunMatches()||EarlyEnabled());
 var auto=new CheckBox{IsChecked=start,VerticalContentAlignment=VerticalAlignment.Center};field(L("Запускать с Windows"),auto);
 heading(L("Перенос настроек"));
 var tip=Text(L("Профили, оформление и сочетания. Без адресов, токенов и правил запуска. Экспортируются сохранённые значения."),13,sub);
 tip.TextWrapping=TextWrapping.Wrap;tip.Margin=new Thickness(0,0,0,14);pages.Children.Add(tip);
 pages.Children.Add(Btn(L("Экспорт в JSON"),()=>{try{
 var f=new SaveFileDialog{Filter="JSON|*.json",FileName="Mijia-preferences.json"};
 if(f.ShowDialog(win)==true){
 if(string.Equals(Path.GetDirectoryName(f.FileName).TrimEnd('\\'),AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\'),StringComparison.OrdinalIgnoreCase)&&Path.GetFileName(f.FileName).StartsWith("MijiaTray.json",StringComparison.OrdinalIgnoreCase))throw new Exception(L("Выберите отдельное имя для экспорта."));
 File.WriteAllText(f.FileName,Portable(cfg));}
 }catch(Exception e){warning.Text=e.Message;}}));
 var import=Btn(L("Импорт из JSON"),()=>{try{
 var f=new OpenFileDialog{Filter="JSON|*.json"};
 if(f.ShowDialog(win)==true){if(new FileInfo(f.FileName).Length>524288)throw new InvalidDataException();
 var next=ImportConfig(File.ReadAllText(f.FileName),cfg);win.Close();EditSettings(next);}
 }catch{warning.Text=L("Файл настроек не прошёл проверку.");}});import.Margin=new Thickness(0,8,0,12);pages.Children.Add(import);
 pages.Children.Add(Text(L("Импорт заменит профили и очистит правила после сохранения."),12,sub));
 if(imported!=null)warning.Text=L("Импортирован черновик. Для применения нажмите «Сохранить».");
 pages=sections[3];heading(L("Внешний вид"));field(L("Тема"),theme);
 var anim=new CheckBox{IsChecked=c.Animate,VerticalContentAlignment=VerticalAlignment.Center};field(L("Анимации"),anim);
 heading(L("Индикатор на основном мониторе"));
 var show=toggle(L("Показывать индикатор"),c.Osd);
 var gameOverlay=toggle(L("Компактный игровой индикатор"),c.GameOverlay);
 var keepOsd=toggle(L("Виден до отпускания Caps"),c.KeepOverlay);
 var hideGame=toggle(L("Скрывать в играх и на полном экране"),c.HideGame);
 var pos=new ComboBox{ItemsSource=new[]{L("Сверху по центру"),L("Снизу по центру"),L("Справа сверху"),L("Справа снизу")},SelectedIndex=c.Position,VerticalContentAlignment=VerticalAlignment.Center};field(L("Положение"),pos);
 var scale=input(c.Scale.ToString());field(L("Размер, 70–160 %"),scale);
 var opacity=input(c.Alpha.ToString());field(L("Непрозрачность, 30–100 %"),opacity);
 pages=sections[1];heading(L("Управление"));
 var step=input(c.Step.ToString());field(L("Шаг яркости, %"),step);
 var kel=input(c.Kelvin.ToString());field(L("Шаг температуры, К"),kel);
 var repeat=input(c.Repeat.ToString());field(L("Повтор, 60–1000 мс"),repeat);
 var factor=input(c.Boost.ToString());field(L("Ускорение, от 1 до 4 раз"),factor);
 var after=input(c.BoostAfter.ToString());field(L("Задержка ускорения, 300–5000 мс"),after);
 heading(L("Значок в трее"));
 pages.Children.Add(Text(L("Колесо   ·   яркость\nShift + колесо   ·   температура\nСредняя кнопка   ·   питание"),14,sub));
 pages=sections[5];heading(L("Автоматизация"));
 Action<string> dailyHint=msg=>{var line=Text(msg,13,sub);line.TextWrapping=TextWrapping.Wrap;line.HorizontalAlignment=HorizontalAlignment.Left;line.MaxWidth=420;line.Margin=new Thickness(0,0,8,10);pages.Children.Add(line);};
 var memory=toggle(L("Запоминать мой свет"),c.Remember);
 dailyHint(L("Последние ручные настройки можно вернуть кнопкой «Мой свет». Автоматика их не заменяет."));
 var game=toggle(L("Игровой режим"),c.AutoGame);
 var games=input(c.Games);games.TextWrapping=TextWrapping.Wrap;games.MinHeight=58;games.MaxHeight=96;
 games.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;games.Margin=new Thickness(0,2,10,6);
 pages.Children.Add(games);
 dailyHint(L("Когда игра из списка активна, включается первый профиль. При выходе или сворачивании вернётся прежний свет. Ручная правка действует до выхода из игры. Пример списка — cs2.exe, dota2.exe."));
 dailyHint(L("Для разных игр и приложений можно назначить отдельный свет в разделе «Программы»."));
 heading(L("Освещение в течение дня"));
 var warm=toggle(L("Тёплый вечер"),c.Evening);
 dailyHint(L("С 20 до 22 часов свет теплеет до 3000 К. В 7 утра вернётся исходный оттенок. Ручная настройка отменяет переход до следующего вечера."));
 var dimTone=toggle(L("Теплее при уменьшении яркости"),c.WarmDim);
 dailyHint(L("При ручной регулировке яркости оттенок меняется от 2700 до 5000 К. В профилях сохраняется заданная температура."));
 var guard=toggle(L("Ночное включение до 15 %"),c.NightGuard);
 dailyHint(L("При ручном включении кнопкой питания с 00 до 07 часов. Явно выбранные профили не меняются."));
 var learn=toggle(L("Мои привычки по часам"),c.Learn);
 dailyHint(L("По желанию сохраняет на ПК ручную настройку для каждого часа. После 7 разных дней в разделе «Профили» появится предложение. Выключение удаляет данные из активной конфигурации."));
 heading(L("Без движения мыши и нажатий клавиш"));
 var idle=toggle(L("Выключать свет при AFK"),c.IdleOff);
 var minutes=input(c.IdleMinutes.ToString());field(L("Минут до отключения"),minutes);
 var dim=toggle(L("Приглушать за 5 минут"),c.DimIdle);
 var wake=toggle(L("Вернуть свет при вводе"),c.WakeIdle);
 var smart=toggle(L("Учитывать медиа и геймпад"),c.SmartIdle);
 var warnIdle=toggle(L("«Я здесь» за минуту до AFK"),c.IdleWarning);
 Action idleState=()=>{smart.IsEnabled=warnIdle.IsEnabled=minutes.IsEnabled=dim.IsEnabled=wake.IsEnabled=idle.IsChecked==true;};
 idle.Click+=delegate{idleState();};idleState();
 dailyHint(L("От 10 до 720 минут. Таймер не гасит свет в играх из списка и при активном полноэкранном окне на основном экране. Ввод вернёт только свет, погашенный таймером. Система проверяет статус воспроизведения Windows и XInput. Движение мыши при предупреждении перезапускает отсчёт."));
 pages=sections[9];heading(L("Свет для активного окна"));
 var followApps=toggle(L("Профиль активной программы"),c.FollowApps);
 dailyHint(L("Укажите файл EXE напротив профиля. Его яркость и оттенок применятся при переходе в окно. Вернётесь на рабочий стол — вернётся прежний свет. Выключенная лампа не загорится."));
 dailyHint(L("Пример — cs2.exe для профиля «Игры» и notepad.exe для «Чтения». Свои уровни задайте в разделе «Профили»."));
 heading(L("Расписание и привязки"));
 var automate=toggle(L("Расписание и запуск EXE"),c.Automation);
 var help=Text(L("Укажите время (например, 21:30) или имя процесса (game.exe). В режиме активного окна столбец EXE управляет профилями по фокусу. При совпадении действует последняя строка."),13,sub);help.MaxWidth=462;help.HorizontalAlignment=HorizontalAlignment.Left;help.TextWrapping=TextWrapping.Wrap;help.Margin=new Thickness(0,8,0,16);pages.Children.Add(help);
 var rh=new DockPanel();var ah=Text(L("Приложение"),13,accent,true);ah.Width=170;Right(rh,ah);var th=Text(L("Время"),13,accent,true);th.Width=86;Right(rh,th);rh.Children.Add(Text(L("Профиль"),13,accent,true));pages.Children.Add(rh);
 var rules=new StackPanel();pages.Children.Add(rules);
 pages=sections[4];heading(L("Профили"));
 dailyHint(L("После температуры укажите плавность в мс. Справа — значок, копия и удаление."));var group=new StackPanel();
 var rows=new System.Collections.Generic.Dictionary<Preset,TextBox[]>();
 Action<Preset> insert=null;insert=m=>{
 var r=new DockPanel{Margin=new Thickness(0,3,10,3)};
 var name=input(m.Name);var b=input(m.B.ToString());var t=input(m.T.ToString());
 var rule=new DockPanel{Margin=new Thickness(0,4,0,4)};var time=input(m.At);var app=input(m.App);time.Height=app.Height=30;time.Width=78;app.Width=170;time.Margin=new Thickness(6,0,8,0);Right(rule,app);Right(rule,time);var entry=new StackPanel();var title=Text(name.Text,14,ink);entry.Children.Add(title);
 var values=Text(b.Text+" %  ·  "+t.Text+L(" К"),11,sub);entry.Children.Add(values);
 b.TextChanged+=delegate{values.Text=b.Text+" %  ·  "+t.Text+L(" К");};t.TextChanged+=delegate{values.Text=b.Text+" %  ·  "+t.Text+L(" К");};rule.Children.Add(entry);rules.Children.Add(rule);name.TextChanged+=delegate{title.Text=name.Text;};
 var del=Btn("×",()=>{c.Modes.Remove(m);group.Children.Remove(r);rows.Remove(m);rules.Children.Remove(rule);},L("Удалить"));del.Width=28;Right(r,del);
 var duplicate=Btn("⧉",()=>{if(c.Modes.Count>=100)return;int v1,v2;if(!int.TryParse(b.Text,out v1)||!int.TryParse(t.Text,out v2))return;var clone=new Preset(name.Text+" +",v1,v2){Icon=m.Icon,Fade=m.Fade};c.Modes.Add(clone);insert(clone);},L("Копия"));duplicate.Width=30;Right(r,duplicate);
 var icons=new[]{"","\uE706","\uE708","\uE736","\uE7FC","\uE734"};
 Button ico=null;ico=Btn(Glyph(string.IsNullOrEmpty(m.Icon)?icons[1]:m.Icon,14,accent),()=>{m.Icon=icons[(Array.IndexOf(icons,m.Icon)+1)%icons.Length];ico.Content=Glyph(m.Icon==""?"\uE8A5":m.Icon,14,accent);},L("Значок"));ico.Width=29;Right(r,ico);
 var speed=input(m.Fade.ToString());speed.Width=46;speed.ToolTip=L("мс");Right(r,speed);
 t.Width=72;b.Width=56;
 foreach(var x in new[]{t,b}){x.Margin=new Thickness(5,0,5,0);Right(r,x);}
 r.Children.Add(name);group.Children.Add(r);rows.Add(m,new[]{name,b,t,time,app,speed});
 };
 var labels=new DockPanel{Margin=new Thickness(5,0,148,2)};
 var tc=Text(L("Свет, К"),12,sub);tc.Width=78;Right(labels,tc);
 var bc=Text(L("Яркость, %"),11,sub);bc.Width=68;Right(labels,bc);
 labels.Children.Add(Text(L("Название"),12,sub));pages.Children.Add(labels);pages.Children.Add(group);
 foreach(var m in c.Modes)insert(m);
 pages.Children.Add(Btn(L("+   Добавить профиль"),()=>{var m=new Preset(L("Новый"),br,ct);c.Modes.Add(m);insert(m);rows[m][0].Focus();}));
 if(c.Learn){
   heading(L("Привычки по часам"));
   bool any=false;
   for(int hour=0;hour<24;hour++){
     var rec=c.Suggestion(hour);
     if(rec==null)continue;
     any=true;
     var addSuggestion=Btn("+   "+rec.Name+"    ·    "+rec.B+" %    "+rec.T+L(" К"),()=>{
       if(c.Modes.Count>=100||c.Modes.Contains(rec))return;
       c.Modes.Add(rec);insert(rec);
     });
     addSuggestion.Margin=new Thickness(0,4,0,0);pages.Children.Add(addSuggestion);
   }
   if(!any)dailyHint(L("Пока мало данных. Используйте ручное управление в одно и то же время в течение недели."));
 }
 pages=sections[2];heading(L("Горячие клавиши"));
 pages.Children.Add(Text(L("Удерживайте Caps, Ctrl или Alt и нажмите букву. Del — сброс."),12,sub));
 string[] actions={L("Питание"),L("Ярче"),L("Темнее"),L("Холоднее"),L("Теплее"),L("Теплее · дубль Caps"),L("Холоднее · дубль Caps")};
 var bindings=c.Keys.Concat(c.Extra).ToArray();
 for(int i=0;i<7;i++){
 int j=i;Button b=null;b=Btn(KeyName(bindings[j]),()=>{b.Content=L("Нажмите клавиши");b.Focus();});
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
 var profiles=option(L("Caps + 1–4 для профилей"),c.ProfileKeys);
 var restore=option(L("Вернуть регистр"),c.RestoreLock);
 heading(L("Исключения для игр"));
 pages.Children.Add(Text(L("Имена процессов через запятую, например game.exe"),12,sub));
 var exclude=input(c.Exclude);field(L("Игры"),exclude);
 var keep=option(L("Оставить питание в играх"),c.KeepPower);
 pages=sections[6];heading(L("Подключение"));
 var hint=Text(c.YeelightLan?
    L("Управление по локальной сети. При смене IP приложение попробует заново найти лампу. Для проверки запустите Check-LAN.cmd."):
    L("Сначала подключитесь к Wi-Fi лампы yeelink-light-lamp22. Для работы через роутер выйдите из Mijia Tray и откройте RouterSetup.exe в папке программы."),12,sub);
 hint.TextWrapping=TextWrapping.Wrap;pages.Children.Add(hint);
 var recover=option(L("Восстановление LAN через miIO"),c.AutoRestoreLan);recover.IsEnabled=c.YeelightLan;
 var flowGuard=option(c.English?"Stop light effects (Yeelight LAN)":"Защита от мигания (Yeelight LAN)",c.StopFlows);
 flowGuard.IsEnabled=c.YeelightLan;
 flowGuard.ToolTip=c.English?"Stops active effects, including those from other apps. Remembers if the light was off across restarts. Requires an awake PC and a LAN connection.":"Останавливает эффекты, в том числе из других приложений. Помнит после перезапуска, был ли выключен свет. Работает только при активном ПК и связи с лампой.";
 var reconnect=new CheckBox{IsChecked=c.Reconnect,VerticalContentAlignment=VerticalAlignment.Center,ToolTip=L("Только если Wi-Fi свободен и профиль лампы сохранён")};field(L("Возвращать Wi-Fi лампы"),reconnect);reconnect.IsEnabled=!c.YeelightLan;
 connection=Text("",13,sub);connection.TextWrapping=TextWrapping.Wrap;pages.Children.Add(connection);PaintState();
 var host=input(c.Host);var local=input(c.Local);field(L("IP лампы"),host);field(L("Локальный IP компьютера"),local);
 pages=sections[7];heading(L("Диагностика"));AddConnection(pages);
 pages=sections[10];heading(L("Сценарии"));
 var lockOff=toggle(L("Свет вместе с блокировкой ПК"),c.LockOff);
 var exitOff=toggle(L("Гасить при выходе из Windows"),c.ExitOff);
 var cinema=toggle(L("Кино на основном мониторе"),c.Cinema);
 var gamesAuto=toggle(L("Распознавать игры по папке"),c.AutoGames);
 var adapt=toggle(L("По яркости основного экрана"),c.Adapt);
 dailyHint(L("Только по этой галочке читаются 24 точки на основном экране раз в 15 секунд. Изображения не сохраняются."));
 var breaks=toggle(L("Напоминать о перерыве"),c.Breaks);
 var rest=input(c.Rest.ToString());field(L("Интервал, мин"),rest);
 var fade=input(c.Fade.ToString());field(L("Питание, плавность 0–3000 мс"),fade);
 var dawn=toggle(L("Будильник светом"),c.Dawn);
 var rise=input(TimeSpan.FromMinutes(c.Rise).ToString(@"hh\:mm"));field(L("Начало, ЧЧ:ММ"),rise);
 var length=input(c.RiseLength.ToString());field(L("Длительность, мин"),length);
 var sun=toggle(L("По восходу и закату"),c.Sun);
 var lat=input(c.Latitude.ToString());field(L("Широта"),lat);
 var lon=input(c.Longitude.ToString());field(L("Долгота"),lon);
 dailyHint(L("Укажите координаты своего города. Используется часовой пояс Windows. Будильник может включить лампу."));
 var dayPlan=toggle(L("Суточная кривая"),c.DayPlan);
 dailyHint(L("Верхний график — яркость, нижний — температура. Перетащите столбик нужного часа. Между часами действует плавный переход."));
 Chart(pages,c.Levels,1,100);Chart(pages,c.ColorsK,2700,6500);
 pages=sections[11];heading(L("Устройства"));
 var peers=input(c.Peers);field(L("Дополнительные IP"),peers);
 dailyHint(L("Через запятую, до восьми адресов Yeelight LAN в домашней сети. Сохраните и откройте настройки снова."));
 PeerPanel(pages);
 heading(L("За 24 часа"));
 var watts=input(c.Watts.ToString());field(L("Полная мощность, Вт"),watts);
 Report(pages);
 dailyHint(L("Высота — средняя яркость, красный — ошибки связи. Энергия рассчитана приблизительно по яркости и мощности."));
 heading(L("Обновления"));
 var updates=toggle(L("Проверять GitHub при старте"),c.CheckUpdates);
 var updateBtn=Btn(L("Проверить и скачать обновление"),()=>RunUpdater());pages.Children.Add(updateBtn);
 pages=sections[8];heading(L("Удержание Caps Lock"));
 var capsWheel=toggle(L("Caps + колёсико"),c.CapsWheel);
 dailyHint(L("Колёсико регулирует яркость, с Shift — температуру. В играх с прямым вводом событие может получить и игра."));
 var precision=toggle(L("Точный шаг с Shift"),c.Precise);
 dailyHint(L("Caps + Shift вместе с A / S меняет яркость на 1 %, с Q / W или Z / X — температуру на 50 К."));
 var shortcuts=toggle(L("Быстрые команды"),c.Shortcuts);
 dailyHint(L("C — отменить сеанс, V — сменить любимый профиль, T — временный свет, F — сохранить профиль, E — открыть шайбу. Переназначенные вручную клавиши имеют приоритет."));
 var quick=input(c.QuickKeys);field(L("Caps + 5 букв по порядку"),quick);
 var seconds=input(c.LightSeconds.ToString());field(L("Временный свет, 5–600 с"),seconds);
 heading(L("Любимые профили"));
 var twice=toggle(L("Также по двойному Caps"),c.DoubleCaps);
 var pairList=c.Modes.Select(m=>m.Name).ToArray();
 var favA=new ComboBox{ItemsSource=pairList,SelectedIndex=c.FavoriteA,VerticalContentAlignment=VerticalAlignment.Center};
 var favB=new ComboBox{ItemsSource=pairList,SelectedIndex=c.FavoriteB,VerticalContentAlignment=VerticalAlignment.Center};
 field(L("Первый"),favA);field(L("Второй"),favB);
 dailyHint(L("После добавления или удаления профилей сохраните настройки и откройте их снова для обновления списка."));
 heading(L("Комфортная яркость"));
 var bounds=toggle(L("Ограничить диапазон"),c.Bounded);
 var lower=input(c.Bottom.ToString());var upper=input(c.Top.ToString());field(L("Минимум, %"),lower);field(L("Максимум, %"),upper);
 Action rangeState=()=>{lower.IsEnabled=upper.IsEnabled=bounds.IsChecked==true;};rangeState();bounds.Click+=delegate{rangeState();};
 var save=Btn(L("Сохранить"),()=>{
 try{
 warning.Text="";
 if(!int.TryParse(step.Text,out c.Step)||c.Step<1||c.Step>100||!int.TryParse(kel.Text,out c.Kelvin)||c.Kelvin<1||c.Kelvin>3800)throw new Exception(L("Шаг яркости 1–100, температуры 1–3800."));
 foreach(var pair in rows){
 var m=pair.Key;var v=pair.Value;if(!int.TryParse(v[5].Text,out m.Fade))throw new Exception(L("0–3000 мс"));m.Name=v[0].Text.Trim();m.At=v[3].Text.Trim();m.App=v[4].Text.Trim();
 if(m.Name.Length==0||!int.TryParse(v[1].Text,out m.B)||m.B<1||m.B>100||!int.TryParse(v[2].Text,out m.T)||m.T<2700||m.T>6500)throw new Exception(L("Проверьте название, яркость 1–100 и температуру 2700–6500 К."));
 }
 c.Keys=bindings.Take(5).ToArray();c.Extra=bindings.Skip(5).ToArray();
 if(c.Keys.Where(x=>x!=0).GroupBy(x=>x).Any(g=>g.Count()>1))throw new Exception(L("Сочетания не должны повторяться."));
 c.Host=host.Text.Trim();c.Local=local.Text.Trim();
 if(!LocalIP(c.Host)||!LocalIP(c.Local)||c.Host==c.Local)throw new Exception(L("Укажите два разных локальных IPv4-адреса."));
 if(pending.Count!=0||busy){warning.Text=L("Дождитесь ответа лампы и сохраните ещё раз.");return;}
 if(!int.TryParse(repeat.Text,out c.Repeat)||c.Repeat<60||c.Repeat>1000)throw new Exception(L("Интервал повтора 60–1000 мс."));
 c.ProfileKeys=profiles.IsChecked==true;c.RestoreLock=restore.IsChecked==true;c.Osd=show.IsChecked==true;c.Exclude=exclude.Text.Trim();c.KeepPower=keep.IsChecked==true;
 c.Reconnect=reconnect.IsChecked==true;c.Theme=theme.SelectedIndex;c.Animate=anim.IsChecked==true;
 if(!int.TryParse(scale.Text,out c.Scale)||!int.TryParse(opacity.Text,out c.Alpha)||!int.TryParse(factor.Text,out c.Boost)||!int.TryParse(after.Text,out c.BoostAfter))throw new Exception(L("Введите целые числа."));
 c.English=english.IsChecked==true;c.Cinema=cinema.IsChecked==true;c.LockOff=lockOff.IsChecked==true;c.ExitOff=exitOff.IsChecked==true;
 c.AutoGames=gamesAuto.IsChecked==true;c.Adapt=adapt.IsChecked==true;c.Breaks=breaks.IsChecked==true;
 c.Sun=sun.IsChecked==true;c.DayPlan=dayPlan.IsChecked==true;c.Dawn=dawn.IsChecked==true;c.CheckUpdates=updates.IsChecked==true;
 c.Peers=peers.Text.Trim();c.QuickKeys=quick.Text.Trim().ToUpperInvariant();
 if(c.Shortcuts&&(c.QuickKeys.Any(ch=>c.Keys.Concat(c.Extra).Contains(CapsFlag|ch))||c.QuickKeys.Length!=5||c.QuickKeys.Distinct().Count()!=5||c.QuickKeys.Any(ch=>ch<'A'||ch>'Z')))throw new Exception(englishUI?"Choose five unused A–Z letters.":"Укажите пять свободных латинских букв без повторов.");
 if(c.Peers!=""&&(c.Peers.Split(',').Length>8||c.Peers.Split(',').Any(ip=>!HomeNetwork.Allowed(ip.Trim(),c.Local)||ip.Trim()==c.Host||ip.Trim().EndsWith(".1"))))throw new Exception(L("Проверьте IP ламп"));
 TimeSpan startAt;
 if(!TimeSpan.TryParseExact(rise.Text,@"hh\:mm",System.Globalization.CultureInfo.InvariantCulture,out startAt)||!int.TryParse(length.Text,out c.RiseLength)||!int.TryParse(watts.Text,out c.Watts)||!int.TryParse(fade.Text,out c.Fade)||!int.TryParse(rest.Text,out c.Rest)||!double.TryParse(lat.Text,out c.Latitude)||!double.TryParse(lon.Text,out c.Longitude)||double.IsNaN(c.Longitude)||double.IsNaN(c.Latitude))throw new Exception(L("Проверьте числа и время"));
 c.Rise=(int)startAt.TotalMinutes;
 if((c.DayPlan||c.Sun)&&c.Evening)throw new Exception(L("Выключите тёплый вечер для суточного режима"));
 c.CapsWheel=capsWheel.IsChecked==true;c.Precise=precision.IsChecked==true;c.Shortcuts=shortcuts.IsChecked==true;
 c.DoubleCaps=twice.IsChecked==true;c.FavoriteA=Math.Max(0,favA.SelectedIndex);c.FavoriteB=favB.SelectedIndex<0?1:favB.SelectedIndex;
 if(c.Modes.Count>=2&&c.FavoriteA==c.FavoriteB)throw new Exception(L("Выберите два разных любимых профиля."));
 c.Bounded=bounds.IsChecked==true;
 if(!int.TryParse(lower.Text,out c.Bottom)||!int.TryParse(upper.Text,out c.Top)||c.Bottom<1||c.Top>100||c.Bottom>=c.Top)throw new Exception(L("Укажите диапазон от 1 до 100 %, минимум ниже максимума."));
 if(!int.TryParse(seconds.Text,out c.LightSeconds)||c.LightSeconds<5||c.LightSeconds>600)throw new Exception(L("Временный свет от 5 до 600 секунд."));
 c.FollowApps=followApps.IsChecked==true;c.SmartIdle=smart.IsChecked==true;c.IdleWarning=warnIdle.IsChecked==true;
 c.WarmDim=dimTone.IsChecked==true;c.NightGuard=guard.IsChecked==true;
 c.GameOverlay=gameOverlay.IsChecked==true;c.KeepOverlay=keepOsd.IsChecked==true;
 c.AutoGame=game.IsChecked==true;c.Games=games.Text.Trim();c.Evening=warm.IsChecked==true;
 c.IdleOff=idle.IsChecked==true;c.WakeIdle=wake.IsChecked==true;c.DimIdle=dim.IsChecked==true;
 c.Learn=learn.IsChecked==true;c.Hours=c.Learn?cfg.Hours:null;
 c.Remember=memory.IsChecked==true;
 c.LastB=c.Remember?cfg.LastB:0;c.LastT=c.Remember?cfg.LastT:0;
 if(!int.TryParse(minutes.Text,out c.IdleMinutes)||c.IdleMinutes<10||c.IdleMinutes>720)throw new Exception(L("Укажите длительность AFK от 10 до 720 минут."));
 c.Position=pos.SelectedIndex;c.HideGame=hideGame.IsChecked==true;c.Automation=automate.IsChecked==true;c.AutoRestoreLan=recover.IsChecked==true;c.StopFlows=flowGuard.IsChecked==true;Validate(c);
 var old=cfg;cfg=c;string error=KeysInstall();
 if(error!=""){cfg=old;KeysInstall();throw new Exception(L("Сочетание занято.")+error);}
 try{
 SaveConfig(c);
 if(auto.IsChecked!=start)ChangeStartup(auto.IsChecked==true);
 }catch{cfg=old;KeysInstall();throw;}
 if(old.Host!=cfg.Host||old.Local!=cfg.Local)ResetSession();win.Close();SetupRules();online=false;Build();Backdrop();Later(1);
 }catch(Exception e){warning.Text=e.Message;}
 });
 save.Width=126;save.Background=C("#FFC367");save.Foreground=System.Windows.Media.Brushes.Black;Right(foot,save);
 var cancel=Btn(L("Отмена"),win.Close);cancel.Width=90;cancel.Margin=new Thickness(5,0,10,0);Right(foot,cancel);
 foot.Children.Add(Btn(L("Выйти из Mijia Tray"),Quit));
 if(!test){win.Show();win.Activate();Later(1);}
 }
}
