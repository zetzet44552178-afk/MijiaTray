using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Windows.Media.Control;

internal sealed class Activity {
 // No titles, audio, video, process commands or session control.
 GlobalSystemMediaTransportControlsSessionManager media;
 volatile bool playing;
 bool checking;
 async void CheckMedia(){
   if(checking)return;
   checking=true;
   try{
     playing=await Task.Run(async delegate {
       if(media==null){
         var op=GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
         for(int n=0;n<40&&op.Status==Windows.Foundation.AsyncStatus.Started;n++)await Task.Delay(50);
         if(op.Status!=Windows.Foundation.AsyncStatus.Completed)return false;
         media=op.GetResults();
       }
       foreach(var session in media.GetSessions()){
         var info=session.GetPlaybackInfo();
         if(info!=null&&info.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing)return true;
       }
       return false;
     });
   }catch{media=null;playing=false;}
   finally{checking=false;}
 }
 [StructLayout(LayoutKind.Sequential)]struct Pad {
   public uint Packet;public ushort Buttons;public byte L,R;public short X,Y,U,V;
 }
 [DllImport("xinput1_4.dll")]static extern uint XInputGetState(uint index,out Pad state);
 readonly uint?[] last=new uint?[4];
 bool Controller(){
   try{
     for(uint i=0;i<4;i++){
       Pad p;
       if(XInputGetState(i,out p)!=0){last[i]=null;continue;}
       bool moved=last[i].HasValue&&last[i].Value!=p.Packet;
       last[i]=p.Packet;
       if(moved||p.Buttons!=0||p.L>30||p.R>30||
          Math.Abs((int)p.X)>8000||Math.Abs((int)p.Y)>8000||Math.Abs((int)p.U)>9000||Math.Abs((int)p.V)>9000)return true;
     }
   }catch(DllNotFoundException){}catch(EntryPointNotFoundException){}
   return false;
 }
 public bool Video {get{return playing;}}
 public bool Active(){
   CheckMedia();return playing||Controller();
 }
}
