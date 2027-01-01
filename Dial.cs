using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Input;
using System.Windows.Interop;

partial class Tray{
 StackPanel sliders,dial;
 Button linearTab,dialTab,star,flash,revert;
 TextBlock levelLabel,toneLabel;
 Border dialFace;
 Path meterPath;
 Ellipse dialPin;
 bool dialMode,pressDial,turned;
 int dialDelta;
 void ToggleDial(){
   if(IsVisible&&dialMode){Dismiss();return;}
   ShowDial(true);
   if(!IsVisible&&!test)OpenPanel(true);
 }
 void ShowDial(bool enable){
   fieldMode=false;fieldPane.Visibility=Visibility.Collapsed;fieldTab.Background=Brushes.Transparent;fieldTab.Foreground=sub;
   dialMode=enable;
   sliders.Visibility=enable?Visibility.Collapsed:Visibility.Visible;
   dial.Visibility=enable?Visibility.Visible:Visibility.Collapsed;
   linearTab.Background=enable?Brushes.Transparent:card;
   dialTab.Background=enable?card:Brushes.Transparent;
   linearTab.Foreground=enable?sub:accent;
   dialTab.Foreground=enable?accent:sub;
   if(!enable)EndDial(false);
 }
 void Tabs(){
   var tabs=new UniformGrid{Columns=3,Margin=new Thickness(1,12,1,1)};
   linearTab=Btn(L("Ползунки"),()=>ShowDial(false));
   dialTab=Btn(L("Шайба"),()=>ShowDial(true),"Caps + E");
   linearTab.Height=dialTab.Height=31;
   tabs.Children.Add(linearTab);tabs.Children.Add(dialTab);fieldTab=Btn(L("Поле"),SelectField);fieldTab.Height=31;tabs.Children.Add(fieldTab);root.Children.Add(tabs);
   sliders=new StackPanel();root.Children.Add(sliders);
 }
 static Point Ring(double percent,double radius){
   double angle=(135+percent*2.7)*Math.PI/180;
   return new Point(85+radius*Math.Cos(angle),85+radius*Math.Sin(angle));
 }
 static Geometry Arc(double percent){
   if(percent<=0)return Geometry.Empty;
   var fig=new PathFigure{StartPoint=Ring(0,77),IsFilled=false};
   fig.Segments.Add(new ArcSegment(Ring(percent,77),new Size(77,77),0,percent>100*2.0/3,SweepDirection.Clockwise,true));
   return new PathGeometry(new[]{fig});
 }
 void DrawDial(){
   dial=new StackPanel{Margin=new Thickness(0,8,0,9)};
   var pad=new Canvas{Width=170,Height=170,Background=Brushes.Transparent,Cursor=Cursors.Hand,HorizontalAlignment=HorizontalAlignment.Center};
   pad.Children.Add(new Path{Data=Arc(100),Stroke=card,StrokeThickness=6,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round});
   meterPath=new Path{Stroke=accent,StrokeThickness=6,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round};
   pad.Children.Add(meterPath);
   for(int n=0;n<=40;n++){
     Point a=Ring(2.5*n,69),b=Ring(2.5*n,n%5==0?63:66);
     pad.Children.Add(new Line{X1=a.X,Y1=a.Y,X2=b.X,Y2=b.Y,Stroke=sub,Opacity=n%5==0?.86:.33,StrokeThickness=1.2});
   }
   dialPin=new Ellipse{Width=12,Height=12,Fill=ink,Stroke=baseBg,StrokeThickness=2};
   pad.Children.Add(dialPin);
   dialFace=new Border{Width=116,Height=116,CornerRadius=new CornerRadius(58),BorderThickness=new Thickness(1),BorderBrush=card,
     Background=new LinearGradientBrush(dark?Color.FromRgb(64,68,76):Colors.White,dark?Color.FromRgb(38,40,47):Color.FromRgb(224,228,235),90)};
   Canvas.SetLeft(dialFace,27);Canvas.SetTop(dialFace,27);pad.Children.Add(dialFace);
   var read=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
   levelLabel=Text("",23,ink,true);toneLabel=Text("",14,accent);
   levelLabel.HorizontalAlignment=toneLabel.HorizontalAlignment=HorizontalAlignment.Center;
   read.Children.Add(levelLabel);read.Children.Add(toneLabel);dialFace.Child=read;
   var symbol=Glyph("\uE7E8",17,accent);Canvas.SetLeft(symbol,76);Canvas.SetTop(symbol,149);pad.Children.Add(symbol);
   pad.PreviewMouseLeftButtonDown+=(s,e)=>{if(!online)return;turned=false;pressDial=pad.CaptureMouse();e.Handled=true;};
   pad.PreviewMouseLeftButtonUp+=(s,e)=>{
     var p=e.GetPosition(pad);
     EndDial(p.X>=0&&p.X<=170&&p.Y>=0&&p.Y<=170);
     pad.ReleaseMouseCapture();e.Handled=true;
   };
   pad.LostMouseCapture+=delegate{EndDial(false);};
   pad.PreviewMouseWheel+=(s,e)=>{TurnDial(e.Delta,(Keyboard.Modifiers&ModifierKeys.Shift)!=0);e.Handled=true;};
   dial.Children.Add(pad);
   var how=Text(L("Клик — питание   ·   Колесо — яркость"),12,sub);
   var how2=Text(L("Зажмите кнопку и крутите для оттенка"),12,sub);
   how.HorizontalAlignment=how2.HorizontalAlignment=HorizontalAlignment.Center;
   dial.Children.Add(how);dial.Children.Add(how2);root.Children.Add(dial);
   AddField();if(fieldMode)SelectField();else ShowDial(dialMode);
 }
 void EndDial(bool click){
   if(click&&pressDial&&!turned&&online)ActionKey(0);
   pressDial=turned=false;dialDelta=0;
 }
 void TurnDial(int delta,bool shift){
   if(pressDial)turned=true;
   if(!online)return;
   bool temp=pressDial||shift;
   if(temp!=dialTemp)dialDelta=0;
   dialTemp=temp;dialDelta+=delta;
   int n=dialDelta/120;dialDelta%=120;
   if(n!=0)Queue(temp?3:2,temp?Limit(ct+n*cfg.Kelvin,2700,6500):Limit(br+n*cfg.Step,1,100));
 }
 bool dialTemp;
 void AddTools(){
   var row=new UniformGrid{Columns=3,Margin=new Thickness(0,7,0,0)};
   star=Btn(L("Сохранить"),StoreFavorite,L("В профили · Caps + F"));
   flash=Btn("",Temporary,L("Временный свет · Caps + T"));
   revert=Btn(L("Отменить"),UndoSession,L("Вернуть свет до сеанса · Caps + C"));
   foreach(var b in new[]{star,flash,revert}){b.Margin=new Thickness(2);b.FontSize=13;row.Children.Add(b);}
   root.Children.Add(row);
 }
 void PaintTools(){
   if(flash==null)return;
   star.IsEnabled=online&&lit;flash.IsEnabled=online;revert.IsEnabled=online&&undo!=null;
   star.Opacity=star.IsEnabled?1:.48;revert.Opacity=revert.IsEnabled?1:.48;
   flash.Content=brief==null?L("Свет ")+cfg.LightSeconds+L(" с"):L("Вернуть ")+Math.Max(0,(briefEnd-ticks.ElapsedMilliseconds+999)/1000)+L(" с");
   flash.Foreground=brief==null?ink:accent;
   PaintField();if(!dialMode)return;
   levelLabel.Text=!online?"—":lit?br+" %":L("Выкл.");
   toneLabel.Text=online?ct+L(" К"):L("Нет связи");
   meterPath.Data=Arc(online&&lit?br:0);
   meterPath.Stroke=beam.Background;
   var point=Ring(br,77);
   Canvas.SetLeft(dialPin,point.X-6);Canvas.SetTop(dialPin,point.Y-6);
   dialPin.Visibility=online&&lit?Visibility.Visible:Visibility.Hidden;
 }
 void StartSleep(int minutes){
   sleepEnd=minutes==0?0:ticks.ElapsedMilliseconds+minutes*60000L;
   NotifyLight(minutes==0?L("Таймер отменён"):L("Сон через ")+minutes+L(" мин"),true);
 }
}
