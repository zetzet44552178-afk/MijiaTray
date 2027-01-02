using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Animation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Markup;
using Microsoft.Win32;
using F=System.Windows.Forms;
partial class Tray {
 bool dark;
 Brush ink,sub,card,accent,baseBg;
 StackPanel root;
 TextBlock status,bv,tv,dot;
 Button power;
 Slider bs,ts;
 UniformGrid modes;
 static readonly System.Collections.Generic.Dictionary<string,Brush> palette=new System.Collections.Generic.Dictionary<string,Brush>();
 static Brush C(string s){Brush b;if(!palette.TryGetValue(s,out b)){b=(Brush)new BrushConverter().ConvertFromString(s);b.Freeze();palette[s]=b;}return b;}
 Border beam;TextBlock powerMark;Button activeMode;
 bool Dark(){return cfg.Theme==0?Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",0))==0:cfg.Theme==1;}
 TextBlock Text(string t,double size,Brush color,bool bold=false){
 return new TextBlock{Text=t,FontSize=size,Foreground=color,VerticalAlignment=VerticalAlignment.Center,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,TextTrimming=TextTrimming.CharacterEllipsis};
 }
 TextBlock Glyph(string s,double size,Brush b){var g=Text(s,size,b);g.FontFamily=new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");return g;}
 const string ns=" xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' ";
 Button Btn(object label,Action action,string tip=null){
 var b=new Button{Content=label,Foreground=ink,Background=card,Height=36,Padding=new Thickness(7,0,7,0),Cursor=System.Windows.Input.Cursors.Hand,ToolTip=tip};
 b.Template=(ControlTemplate)XamlReader.Parse("<ControlTemplate "+ns+@" TargetType='Button'><Border x:Name='b' Background='{TemplateBinding Background}' Padding='{TemplateBinding Padding}' CornerRadius='10'><ContentPresenter VerticalAlignment='Center' HorizontalAlignment='Center'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Opacity' Value='0.76'/></Trigger><Trigger Property='IsPressed' Value='True'><Setter TargetName='b' Property='Opacity' Value='0.55'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");
 b.Click+=delegate{action();};return b;
 }
 static void Right(DockPanel p,UIElement c){DockPanel.SetDock(c,Dock.Right);p.Children.Add(c);}
 static double DragValue(Slider s,double x){
   double travel=Math.Max(1,s.ActualWidth-20);
   double ratio=Math.Max(0,Math.Min(1,(x-10)/travel));
   double value=s.Minimum+Math.Round(ratio*(s.Maximum-s.Minimum)/s.TickFrequency,MidpointRounding.AwayFromZero)*s.TickFrequency;
   return Math.Max(s.Minimum,Math.Min(s.Maximum,value));
 }
 void TrackDrag(Slider s){
   bool moving=false;double offset=0;
   Action<double> update=x=>{
     if(!moving||!online||!s.IsEnabled)return;
     double value=DragValue(s,x-offset);
     if(value!=s.Value)s.Value=value;
   };
   Action finish=()=>{
     if(!moving)return;
     moving=false;
     if(s.IsMouseCaptured)s.ReleaseMouseCapture();
     if(!busy&&online&&pending.Count>0)Later(1);
   };
   s.PreviewMouseDown+=(o,e)=>{
     if(e.ChangedButton!=System.Windows.Input.MouseButton.Left||!online||!s.IsEnabled)return;
     double x=e.GetPosition(s).X;
     double center=10+(s.ActualWidth-20)*(s.Value-s.Minimum)/(s.Maximum-s.Minimum);
     offset=Math.Abs(x-center)<=10?x-center:0;
     if(!s.CaptureMouse())return;
     moving=true;e.Handled=true;update(x);
   };
   s.PreviewMouseMove+=(o,e)=>{
     if(!moving)return;
     if(e.LeftButton!=System.Windows.Input.MouseButtonState.Pressed){finish();return;}
     update(e.GetPosition(s).X);e.Handled=true;
   };
   s.PreviewMouseUp+=(o,e)=>{
     if(!moving||e.ChangedButton!=System.Windows.Input.MouseButton.Left)return;
     update(e.GetPosition(s).X);finish();e.Handled=true;
   };
   s.LostMouseCapture+=delegate{finish();};
   s.Unloaded+=delegate{finish();};
 }
 Slider Bar(bool temp){
 var s=new Slider{Minimum=temp?2700:1,Maximum=temp?6500:100,Height=32,IsMoveToPointEnabled=false,IsSnapToTickEnabled=true,TickFrequency=temp?50:1,SmallChange=temp?50:1,LargeChange=temp?500:10,Cursor=System.Windows.Input.Cursors.Hand};
 string line=temp?"<Border CornerRadius='4' Height='8' Margin='8,0'><Border.Background><LinearGradientBrush StartPoint='0,0' EndPoint='1,0'><GradientStop Color='#FFAA4D' Offset='0'/><GradientStop Color='#FFF3D1' Offset='0.52'/><GradientStop Color='#91C8FF' Offset='1'/></LinearGradientBrush></Border.Background></Border>":"<Border CornerRadius='4' Height='8' Margin='8,0' Background='"+(dark?"#53555C":"#CDD1D6")+"'/>";
 string repeat="<RepeatButton Focusable='False' Command='Slider.DecreaseLarge'><RepeatButton.Template><ControlTemplate TargetType='RepeatButton'><Grid Background='Transparent'><Border CornerRadius='4' Height='8' Background='"+(temp?"Transparent":"#FFC062")+"' /></Grid></ControlTemplate></RepeatButton.Template></RepeatButton>";
 s.Template=(ControlTemplate)XamlReader.Parse("<ControlTemplate "+ns+@" TargetType='Slider'><Grid Background='Transparent'>"+line+@"<Track x:Name='PART_Track'><Track.DecreaseRepeatButton>"+repeat+@"</Track.DecreaseRepeatButton><Track.IncreaseRepeatButton>"+repeat.Replace("Decrease","Increase").Replace("#FFC062","Transparent")+@"</Track.IncreaseRepeatButton><Track.Thumb><Thumb Width='20' Height='20'><Thumb.Template><ControlTemplate TargetType='Thumb'><Ellipse Fill='White' Stroke='#493A27' StrokeThickness='1.5'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb></Track></Grid></ControlTemplate>");
 TrackDrag(s);
 s.ValueChanged+=delegate{if(!loading)Queue(temp?3:2,(int)Math.Round(s.Value));};
 s.MouseLeave+=delegate{wheelRemainder[temp?1:0]=0;};
 s.PreviewMouseWheel+=(o,e)=>{Wheel(e.Delta,temp,false);e.Handled=true;};
 return s;
 }
 void Row(bool temp){
 var row=new DockPanel{Margin=new Thickness(3,19,3,4)};
 var value=Text("",15,accent,true);Right(row,value);
 var icon=Glyph(temp?"\uE9CA":"\uE706",17,sub);icon.Margin=new Thickness(0,0,10,0);row.Children.Add(icon);
 row.Children.Add(Text(temp?L("Температура света"):L("Яркость"),14,ink,true));sliders.Children.Add(row);
 var bar=Bar(temp);sliders.Children.Add(bar);
 if(temp){tv=value;ts=bar;}else{bv=value;bs=bar;}
 }
 void Build(){
 englishUI=cfg.English;dark=Dark();ink=C(dark?"#F6F5F3":"#20232A");sub=C(dark?"#BCC1CB":"#535B68");card=C(dark?"#393C44":"#E5E8ED");accent=C(dark?"#FFCA78":"#925000");baseBg=C(dark?"#22252C":"#FAFBFC");
 Background=baseBg;Foreground=ink;
 root=new StackPanel{Margin=new Thickness(20,19,20,19)};
 Content=new Border{Child=root,Background=baseBg,CornerRadius=new CornerRadius(14)};
 var head=new DockPanel();root.Children.Add(head);
 power=Btn("",()=>{if(online)ActionKey(0);else Recheck(true);},L("Питание"));power.Width=52;power.Height=48;powerMark=Glyph("\uE7E8",22,ink);power.Content=powerMark;Right(head,power);
 pin=Btn(Glyph("\uE718",16,pinned?accent:sub),Pin,L("Закрепить"));pin.Width=31;pin.Background=Brushes.Transparent;Right(head,pin);
 var gear=Btn(Glyph("\uE713",18,sub),Settings,L("Настройки"));gear.Width=35;gear.Background=Brushes.Transparent;gear.Margin=new Thickness(0,0,6,0);Right(head,gear);
 var title=new StackPanel();title.Children.Add(Text("Mijia Light Bar 1S",18,ink,true));
 var line=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,3,0,0)};
 dot=Text("●  ",11,accent);line.Children.Add(dot);
 status=Text("",12,sub);line.Children.Add(status);title.Children.Add(line);head.Children.Add(title);
 beam=new Border{Margin=new Thickness(3,16,3,0),Height=5,CornerRadius=new CornerRadius(3)};
 root.Children.Add(beam);
 Tabs();Row(false);Row(true);
 var scale=new DockPanel{Margin=new Thickness(3,0,3,18)};Right(scale,Text(L("Холоднее"),12,sub));scale.Children.Add(Text(L("Теплее"),12,sub));sliders.Children.Add(scale);DrawDial();
 root.Children.Add(new Border{Height=1,Background=card,Margin=new Thickness(0,0,0,12)});
 modes=new UniformGrid{Columns=cfg.Modes.Count==5?5:4};activeMode=null;
 foreach(var m in cfg.Modes){
 var item=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center};
 string symbol=m.Name=="Игры"?"\uE7FC":m.Name=="Работа"?"\uE821":m.Name=="Вечер"?"\uE706":m.Name=="Чтение"?"\uE736":m.Name=="Ночь"?"\uE708":"\uE734";
 if(!string.IsNullOrEmpty(m.Icon))symbol=m.Icon;var ico=Glyph(symbol,17,accent);ico.HorizontalAlignment=HorizontalAlignment.Center;item.Children.Add(ico);
 var name=Text(L(m.Name),12,ink);name.Margin=new Thickness(0,5,0,0);name.MaxWidth=62;name.HorizontalAlignment=HorizontalAlignment.Center;item.Children.Add(name);
 var b=Btn(item,()=>Apply(m),m.Name+" · "+m.B+"% · "+m.T+L(" К"));b.Tag=m;b.Height=64;b.Padding=new Thickness(1);b.Margin=new Thickness(2);modes.Children.Add(b);
 }
 root.Children.Add(new ScrollViewer{Content=modes,MaxHeight=204,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
 if(cfg.Remember){
   recall=Btn(L("Вернуть ручные настройки"),()=>{if(cfg.LastB>0)Apply(new Preset("",cfg.LastB,cfg.LastT));});
   recall.Margin=new Thickness(2,8,2,0);root.Children.Add(recall);
 }else recall=null;
 AddTools();
 PaintState();
 }
 Button recall;
 void PaintState(){
 if(recall!=null){
   recall.IsEnabled=online&&cfg.LastB>0;
   recall.Content=cfg.LastB>0?L("Мой свет    ·    ")+cfg.LastB+" %    "+cfg.LastT+L(" К"):L("Мой свет    ·    настройте свет вручную");
 }
 loading=true;
 status.Text=online?(lit?(cfg.YeelightLan?(recovery.Backup?L("В сети  ·  резерв miIO"):L("В сети  ·  Yeelight LAN")):L("Подключено")):L("В сети  ·  свет выключен")):phase;status.ToolTip=reason;
 dot.Foreground=online?C(dark?"#79DBAA":"#087452"):Brushes.Salmon;
 power.Background=online&&lit?C("#FFC367"):card;powerMark.Foreground=online&&lit?Brushes.Black:ink;
 beam.Background=!online||!lit?card:ct<3500?C("#FFAE58"):ct<4500?C("#FFDB9A"):ct<5300?C("#FFF4DF"):C("#A5D6FF");
 beam.Opacity=online&&lit?.2+.008*br:1;
 bv.Text=online?br+" %":"—";tv.Text=online?ct.ToString("0")+L(" К"):"—";
 bs.Value=br;ts.Value=ct;
 foreach(UIElement x in new UIElement[]{bs,ts,modes}){x.IsEnabled=online;x.Opacity=online?1:.45;}
 powerMark.Text=online?"\uE7E8":"\uE72C";
 power.ToolTip=online?L("Питание"):L("Переподключить");
 Button current=null;foreach(Button b in modes.Children){var p=(Preset)b.Tag;if(lit&&p.B==br&&p.T==ct)current=b;}if(current!=activeMode){if(activeMode!=null)activeMode.Background=card;if(current!=null)current.Background=C(dark?"#634C32":"#FFE2AE");activeMode=current;}
 if(connection!=null)connection.Text=online?L("Подключено · ")+br+" % · "+ct+L(" К"):phase+" · "+reason;
 PaintTools();loading=false;
 }
 void Backdrop(){
 int corner=2,theme=dark?1:0,back=3;
 DwmSetWindowAttribute(hwnd,33,ref corner,4);DwmSetWindowAttribute(hwnd,20,ref theme,4);
 Box edges=new Box{l=-1,t=-1,r=-1,b=-1};
 if(DwmSetWindowAttribute(hwnd,38,ref back,4)==0&&DwmExtendFrameIntoClientArea(hwnd,ref edges)==0){
 HwndSource.FromHwnd(hwnd).CompositionTarget.BackgroundColor=Colors.Transparent;
 Background=Brushes.Transparent;((Border)Content).Background=C(dark?"#D922252C":"#D9FAFBFC");
 }}
 void Fade(double target,Action done){
 double start=Opacity;BeginAnimation(OpacityProperty,null);Opacity=target;
 if(!cfg.Animate||!SystemParameters.ClientAreaAnimation){if(done!=null)done();return;}
 var a=new DoubleAnimation(start,target,TimeSpan.FromMilliseconds(160)){FillBehavior=FillBehavior.Stop};
 if(done!=null)a.Completed+=delegate{done();};BeginAnimation(OpacityProperty,a);
 }
 void Dismiss(){if(closing||!IsVisible)return;closing=true;outside.Stop();Fade(0,()=>{Hide();closing=false;});}
 void OpenPanel(){OpenPanel(false);}
 void OpenPanel(bool primary){
 if(options!=null){options.Activate();return;}
 var pt=F.Cursor.Position;var a=primary?F.Screen.PrimaryScreen.WorkingArea:F.Screen.FromPoint(pt).WorkingArea;
 if(primary)pt=new System.Drawing.Point(a.Right-30,a.Bottom-10);
 Opacity=0;Show();UpdateLayout();
 for(int i=0;i<2;i++){
 var d=PresentationSource.FromVisual(this).CompositionTarget.TransformToDevice;
 int w=(int)Math.Ceiling(ActualWidth*d.M11),h=(int)Math.Ceiling(ActualHeight*d.M22);
 int x=Limit(pt.X-w/2,a.Left+10,a.Right-w-10),y=pt.Y<a.Top+a.Height/2?a.Top+10:a.Bottom-h-10;
 SetWindowPos(hwnd,new IntPtr(-1),x,y,w,h,16);UpdateLayout();
 }
 Fade(1,null);if(!pinned)outside.Start();Later(1);
 }
 void MenuShow(){
 Dismiss();var menu=new ContextMenu{Placement=PlacementMode.MousePoint};
 Action<string,Action> add=(s,a)=>{var it=new MenuItem{Header=s};it.Click+=delegate{a();};menu.Items.Add(it);};
 add(L("Панель лампы"),OpenPanel);
 add(L("Шайба"),ToggleDial);
 var sleep=new MenuItem{Header=sleepEnd==0?L("Таймер сна"):L("До выключения · ")+Math.Max(1,(sleepEnd-ticks.ElapsedMilliseconds+59999)/60000)+L(" мин")};
 foreach(int min in new[]{15,30,45,60,90,0}){
   var item=new MenuItem{Header=min==0?L("Отменить таймер"):min+L(" мин")};
   int picked=min;item.Click+=delegate{StartSleep(picked);};sleep.Items.Add(item);
 }
 menu.Items.Add(sleep);add(lit?L("Выключить"):L("Включить"),()=>ActionKey(0));add(L("Обновить"),()=>Later(1));add(L("Переподключить"),()=>Recheck(true));add(paused?L("Включить сочетания"):L("Приостановить сочетания"),PauseKeys);menu.Items.Add(new MenuItem{Header=receiverState,IsEnabled=false});add(L("Настройки"),Settings);add(L("Выход"),Quit);
 menu.IsOpen=true;
 }
 void Preview(){
 online=lit=true;br=65;ct=4000;cfg.YeelightLan=true;
 for(int i=1;i<=2;i++){
 cfg.Theme=i;Build();var el=(Border)Content;el.Width=368;el.Measure(new Size(368,999));el.Arrange(new Rect(el.DesiredSize));el.UpdateLayout();
 var bmp=new RenderTargetBitmap(736,(int)Math.Ceiling(el.ActualHeight*2),192,192,PixelFormats.Pbgra32);
 bmp.Render(el);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));using(var f=File.Create("Preview"+i+".png"))enc.Save(f);
 }
 cfg.Theme=1;cfg.FollowApps=true;cfg.Modes[0].App="cs2.exe";cfg.Modes[4].App="notepad.exe";cfg.LastB=45;cfg.LastT=3550;Build();var preview=(FrameworkElement)Content;
 preview.Measure(new Size(368,1200));Capture(preview,368,(int)Math.Ceiling(preview.DesiredSize.Height),"Panel.png");
 SelectField();Capture(preview,368,535,"Field.png");fieldMode=false;dialMode=true;Build();PaintTools();var demo=(FrameworkElement)Content;demo.Measure(new Size(368,1200));Capture(demo,368,(int)Math.Ceiling(demo.DesiredSize.Height),"Dial.png");Settings();
 foreach(int index in new[]{3,4,5,2,8,9,10,11}){
 selectSection(index);Capture((FrameworkElement)options.Content,740,585,"Settings"+index+".png");}
 options.Close();cfg.Osd=true;cfg.HideGame=false;NotifyLight(L("Игры"),false);
 Capture((FrameworkElement)osd.Content,254,78,"Indicator.png");
 cfg.English=true;Build();Capture((FrameworkElement)Content,368,542,"English.png");Settings();selectSection(10);Capture((FrameworkElement)options.Content,740,585,"EnglishSettings.png");options.Close();
 }
 static void Capture(FrameworkElement el,int w,int h,string path){
 el.Width=w-el.Margin.Left-el.Margin.Right;el.Height=h-el.Margin.Top-el.Margin.Bottom;el.Measure(new Size(w,h));el.Arrange(new Rect(0,0,w,h));el.UpdateLayout();
 var bmp=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
 var v=new DrawingVisual();using(var dc=v.RenderOpen()){dc.DrawRectangle(el is DockPanel?((DockPanel)el).Background:Brushes.Transparent,null,new Rect(0,0,w,h));dc.DrawRectangle(new VisualBrush(el){AutoLayoutContent=false,ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(el.Margin.Left,el.Margin.Top,el.ActualWidth,el.ActualHeight)},null,new Rect(el.Margin.Left,el.Margin.Top,el.ActualWidth,el.ActualHeight));}
 bmp.Render(v);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));using(var f=File.Create(path))enc.Save(f);
 }
}
