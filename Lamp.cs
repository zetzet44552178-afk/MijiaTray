using System;
using System.Collections.Generic;
using System.Threading;
class Lamp {
 public static object[] State(int p=0,object val=null){
 if(p!=0){
 var res=(System.Collections.ArrayList)Mi.Call("set_properties",new[]{new{did="2."+p,siid=2,piid=p,value=val}})["result"];
 var ack=(Dictionary<string,object>)res[0];
 if((int)ack["code"]!=0)throw new Exception("Команда отклонена, код "+ack["code"]);
 Thread.Sleep(p==1?40:95);
 }
 var state=new object[4];
 foreach(Dictionary<string,object> a in Mi.Read()){
 if((int)a["code"]!=0)throw new Exception("Ошибка чтения "+a["code"]);
 state[(int)a["piid"]]=a["value"];
 }
 if(!(state[1] is bool)||!(state[2] is int)||!(state[3] is int))throw new Exception("Неполный ответ лампы");
 if(p!=0&&!object.Equals(state[p],val)){Thread.Sleep(220);return State();}
 return state;
 }
}
