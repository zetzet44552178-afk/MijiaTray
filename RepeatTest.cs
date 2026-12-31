using System;
class RepeatTest {
 static void Check(bool value,string label) {
   if(!value)throw new Exception(label);
 }
 static void Main() {
   var r=new HoldRepeat();
   for(int key=0;key<9;key++){
     r.Start(key,0);
     if(key==0||key>=5){
       Check(!r.Take(5000,100),"toggle or profile repeated");
       continue;
     }
     int normal=0,fast=0;
     for(int t=0;t<1700;t++){
       if(!r.Take(t,100))continue;
       Check(t>=300,"started too early");
       if(t<1000)normal++;else fast++;
     }
     Check(normal==7 && fast==14,"expected 7 and 14 repeats in equal 700ms windows");
     r.Stop();
     Check(!r.Take(5000,100),"repeat after stop");
     r.Start(key,6000);
     Check(!r.Take(6299,200)&&r.Take(6300,200)&&!r.Take(6400,200),"reset/interval");
     Check(r.Take(9000,200)&&!r.Take(9001,200)&&r.Take(9100,200),"stalled timer");
     Console.WriteLine("OK Caps+"+"DSAXZ"[key]+" 7 -> 14 repeats");
   }
   Console.WriteLine("PASS: release, restart, speed, custom interval, power and profiles");
 }
}
