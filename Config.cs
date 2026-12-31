using System.Collections.Generic;

public class Preset {
 public string At="",App=""; public string Name; public int B,T;
 public Preset(){}
 public Preset(string n,int b,int t){Name=n;B=b;T=t;}
}
public class Config {
 public string Local="10.10.1.2",Host="10.10.1.1";
 public int Theme=0,Step=5,Kelvin=100;
 public bool AutoRestoreLan=false; public bool YeelightLan=false; public bool Animate=true,Reconnect=false;
 public int[] Keys={4164,4179,4161,4184,4186};
 public bool ProfileKeys=true,RestoreLock=true,Osd=false,KeepPower=false;
 public int Repeat=100,Boost=2,BoostAfter=1000,Position=1,Scale=100,Alpha=95;
 public bool HideGame=true,Automation=false,HasReading=false;
 public int[] Extra={4177,4183};
 public string Exclude="";
 public List<Preset> Modes=new List<Preset>{new Preset("Игры",65,4000),new Preset("Работа",100,5000),new Preset("Вечер",35,3000),new Preset("Ночь",5,2700)};
}
