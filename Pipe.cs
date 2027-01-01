using System;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Security.AccessControl;
using System.Security.Principal;
partial class Tray{
 string Command(string command){
   var args=command.Trim().ToLowerInvariant().Split(' ');
   string op=args[0];
   int n;
   if(op=="prepare-update"){
     if(busy||pending.Count>0||brief!=null)return "busy";
     var later=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(450)};
     later.Tick+=delegate{later.Stop();Quit();};later.Start();return "ready";
   }
   if(op!="status"){
     if(!online||quitting)return "offline";
     if(op=="on"||op=="off"){if((op=="on")!=lit)ActionKey(0);}
     else if(op=="toggle")ActionKey(0);
     else if(op=="boost")Temporary();
     else if(op=="undo")UndoSession();
     else if(args.Length==2&&int.TryParse(args[1],out n)){
       if(op=="bright"&&n>=1&&n<=100)Queue(2,n);
       else if(op=="ct"&&n>=2700&&n<=6500)Queue(3,n);
       else if(op=="profile"&&n>0&&n<=cfg.Modes.Count)Apply(cfg.Modes[n-1]);
       else if(op=="sleep"&&n>=0&&n<=720)StartSleep(n);
       else return "invalid";
     }else return "invalid";
   }
   return json.Serialize(new {online,lit,br,ct,queued=busy||pending.Count>0,profiles=cfg.Modes.Select(m=>m.Name).ToArray()});
 }
 static readonly string channel="MijiaTray-"+WindowsIdentity.GetCurrent().User.Value;
 void Listen(){
   Task.Run(async delegate{
     var acl=new PipeSecurity();
     acl.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User,PipeAccessRights.FullControl,AccessControlType.Allow));
     acl.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid,null),PipeAccessRights.FullControl,AccessControlType.Deny));
     while(!quitting)try{
       using(var server=new NamedPipeServerStream(channel,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,4096,4096,acl)){
         server.WaitForConnection();
         using(var timeout=new Timer(x=>server.Dispose(),null,4000,Timeout.Infinite)){
           var buf=new StringBuilder();int ch;
           while((ch=server.ReadByte())>=0&&ch!=10&&buf.Length<96)buf.Append((char)ch);
           if(ch!=10)continue;
           var result=await Dispatcher.InvokeAsync(()=>Command(buf.ToString()));
           byte[] bytes=Encoding.UTF8.GetBytes(result+"\n");server.Write(bytes,0,bytes.Length);
         }
       }
     }catch{Thread.Sleep(350);}
   });
 }
}
