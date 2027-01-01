using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
partial class Tray{
 StackPanel fieldPane;
 Button fieldTab,pin;
 Canvas plot;
 Ellipse marker;
 Line stripe,cross;
 TextBlock lightRead;
 bool fieldMode,pinned;
 static int Axis(double fraction,int min,int max){return Limit((int)Math.Round(min+(max-min)*fraction),min,max);}
 void FieldValue(Point p){
   if(!online)return;
   int t=Axis(p.X/plot.ActualWidth,54,130)*50;
   int b=Axis(1-p.Y/plot.ActualHeight,Low,High);
   Apply(new Preset("",b,t));
 }
 void AddField(){
   fieldPane=new StackPanel{Margin=new Thickness(3,10,3,12)};
   lightRead=Text("",16,accent,true);fieldPane.Children.Add(lightRead);
   var gradient=new LinearGradientBrush(Color.FromRgb(255,173,79),Color.FromRgb(141,201,255),0);
   gradient.GradientStops.Add(new GradientStop(Colors.FloralWhite,.54));
   var fieldBox=new Border{Margin=new Thickness(0,9,0,5),Height=141,CornerRadius=new CornerRadius(10),Background=gradient};
   plot=new Canvas{Cursor=Cursors.Cross,ClipToBounds=true,Background=new LinearGradientBrush(Colors.Transparent,Color.FromArgb(232,19,21,30),90)};
   fieldBox.Child=plot;
   stripe=new Line{Stroke=Brushes.White,Opacity=.65,StrokeDashArray=new DoubleCollection{3,3}};
   cross=new Line{Stroke=Brushes.White,Opacity=.65,StrokeDashArray=new DoubleCollection{3,3}};
   marker=new Ellipse{Width=21,Height=21,Fill=C("#77404040"),Stroke=Brushes.White,StrokeThickness=3};
   plot.Children.Add(stripe);plot.Children.Add(cross);plot.Children.Add(marker);
   plot.SizeChanged+=delegate{PaintField();};
   plot.MouseLeftButtonDown+=(s,e)=>{if(!online)return;plot.CaptureMouse();FieldValue(e.GetPosition(plot));e.Handled=true;};
   plot.MouseMove+=(s,e)=>{if(plot.IsMouseCaptured&&e.LeftButton==MouseButtonState.Pressed)FieldValue(e.GetPosition(plot));};
   plot.MouseLeftButtonUp+=(s,e)=>{if(plot.IsMouseCaptured){FieldValue(e.GetPosition(plot));plot.ReleaseMouseCapture();}};
   fieldPane.Children.Add(fieldBox);
   var labels=new DockPanel();Right(labels,Text(L("6500 К"),12,sub));labels.Children.Add(Text(L("2700 К"),12,sub));fieldPane.Children.Add(labels);
   root.Children.Add(fieldPane);
 }
 void PaintField(){
   if(plot==null||!fieldMode)return;
   double w=plot.ActualWidth,h=plot.ActualHeight;
   double x=w*(ct-2700)/3800.0,y=h*(High-Limit(br,Low,High))/(High-Low);
   stripe.X1=stripe.X2=x;stripe.Y2=h;cross.Y1=cross.Y2=y;cross.X2=w;
   Canvas.SetLeft(marker,x-10.5);Canvas.SetTop(marker,y-10.5);
   lightRead.Text=online?br+" %      ·      "+ct+" K":"—";
   plot.Opacity=online?1:.4;
 }
 void SelectField(){
   ShowDial(false);fieldMode=true;
   sliders.Visibility=Visibility.Collapsed;fieldPane.Visibility=Visibility.Visible;
   linearTab.Background=Brushes.Transparent;linearTab.Foreground=sub;
   fieldTab.Background=card;fieldTab.Foreground=accent;PaintField();
 }
 void Pin(){
   pinned=!pinned;
   pin.Foreground=pinned?accent:sub;
   if(pinned)outside.Stop();else outside.Start();
 }
}
