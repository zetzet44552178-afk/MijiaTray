using System;
using System.Windows;
using System.Windows.Controls;
using System.Linq;
using System.Threading.Tasks;
using System.IO;
partial class Tray{
 void Chart(StackPanel panel,int[] data,int min,int max){
   var graph=new System.Windows.Controls.Primitives.UniformGrid{Rows=1,Columns=24,Height=136};
   var hint=Text("",13,accent);panel.Children.Add(hint);
   for(int i=0;i<24;i++){
     int h=i;var box=new StackPanel();
     var s=new Slider{Orientation=Orientation.Vertical,Height=110,Minimum=min,Maximum=max,Value=data[i],TickFrequency=min==1?1:50,IsSnapToTickEnabled=true,IsMoveToPointEnabled=true};
     Action read=()=>{data[h]=(int)s.Value;hint.Text=h.ToString("00")+":00    "+data[h]+(min==1?" %":" K");};
     s.ValueChanged+=delegate{read();};s.MouseEnter+=delegate{read();};
     box.Children.Add(s);box.Children.Add(Text(h%2==0?h.ToString():"",10,sub));graph.Children.Add(box);
   }
   panel.Children.Add(graph);
 }
 void PeerPanel(StackPanel page){
   if(cfg.Peers=="")return;
   var addresses=cfg.Peers.Split(',').Select(s=>s.Trim()).Distinct().ToList();
   addresses.Insert(0,L("Все дополнительные лампы"));
   var choice=new ComboBox{ItemsSource=addresses,SelectedIndex=0,Height=32};page.Children.Add(choice);
   var row=new System.Windows.Controls.Primitives.UniformGrid{Columns=3,Rows=1,Margin=new Thickness(0,8,0,4)};
   var result=Text("",13,sub);
   foreach(string label in new[]{L("Вкл"),L("Выкл"),L("Как основная")}){
     int action=row.Children.Count;
     var btn=Btn(label,async ()=>{
       if(action==2&&!online)return;
       int ok=0,b=br,t=ct;bool on=lit;
       var targets=choice.SelectedIndex==0?addresses.Skip(1).ToArray():new[]{(string)choice.SelectedItem};
       row.IsEnabled=false;result.Text="…";
       foreach(var addr in targets)try{
         await Task.Run(delegate{
           Yeelight.Peer(addr,1,action==0||action==2&&on);
           if(action==2&&on){Yeelight.Peer(addr,2,b);Yeelight.Peer(addr,3,t);}
         });ok++;
       }catch{}
       result.Text="OK   "+ok+" / "+targets.Length;row.IsEnabled=true;
     });row.Children.Add(btn);
   }
   page.Children.Add(row);page.Children.Add(result);
 }
 void RunUpdater(){
   var exe=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Bridge","MijiaBridge.exe");
   if(!File.Exists(exe)){NotifyLight("Bridge unavailable",true);return;}
   try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe,"update"){UseShellExecute=true});}catch{NotifyLight("Bridge unavailable",true);}
 }
}
