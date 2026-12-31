using System;
using System.IO;
using System.IO.Ports;
using System.Threading;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Globalization;

// No discovery or probing of arbitrary ports. Only a configured USB serial source.
internal sealed class FirstGen {
    internal static readonly string[] Events={"press","turn_clockwise","turn_counterclockwise","press_turn_clockwise","press_turn_counterclockwise","hold"};
    static readonly Regex wire=new Regex(@"^V1 ([0-9A-Fa-f]{6}) ([0-9A-Fa-f]{2}) ([1-6])$");
    static readonly Regex mqtt=new Regex(@"^\[MQTT\] Sending message \([^()\r\n]+/0x([0-9a-fA-F]{1,6})/state\): ([a-z_]+)$");
    static readonly int[] index={-1,0,3,4,1,2,5};
    readonly int target;
    readonly long[] last=new long[256];
    public FirstGen(int serial){target=serial;for(int n=0;n<last.Length;n++)last[n]=-10000;}
    public int Read(string text,long ms){
        if(text==null||text.Length>256)return -1;
        string line=text.TrimEnd('\r','\n');
        var m=wire.Match(line);
        if(m.Success){
            if(Convert.ToInt32(m.Groups[1].Value,16)!=target)return -1;
            int seq=Convert.ToInt32(m.Groups[2].Value,16);
            if(ms-last[seq]<1200)return -1;
            last[seq]=ms;
            return index[m.Groups[3].Value[0]-'0'];
        }
        m=mqtt.Match(line);
        if(!m.Success||Convert.ToInt32(m.Groups[1].Value,16)!=target)return -1;
        // lightbar2mqtt already removes repeated packets before emitting this event.
        return Array.IndexOf(Events,m.Groups[2].Value);
    }
}
partial class Tray {
    volatile bool stopReceiver;
    int nextProfile;
    readonly string receiverFile=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"receiver-v1.txt");
    string receiverState="Пульт 1 · нет приёмника";
    void FromFirstGen(int action){
        if(action<0||action>=6||!online||quitting||loading)return;
        if(action<5){ActionKey(action);return;}
        if(cfg.Modes.Count>0){
            nextProfile%=cfg.Modes.Count;
            Apply(cfg.Modes[nextProfile]);
            nextProfile=(nextProfile+1)%cfg.Modes.Count;
        }
    }
    void StartFirstGen(){
        if(!File.Exists(receiverFile))return;
        string setting;
        try{setting=File.ReadAllText(receiverFile).Trim();}
        catch{receiverState="Пульт 1 · ошибка файла";return;}
        var match=Regex.Match(setting,@"^(COM[1-9][0-9]{0,2}) +([A-F0-9]{6})$",RegexOptions.IgnoreCase);
        if(!match.Success){receiverState="Пульт 1 · проверь receiver-v1.txt";return;}
        string port=match.Groups[1].Value.ToUpperInvariant();
        var input=new FirstGen(Convert.ToInt32(match.Groups[2].Value,16));
        var elapsed=Stopwatch.StartNew();
        var worker=new Thread(delegate(){
            while(!stopReceiver){
                try{
                    using(var usb=new SerialPort(port,115200)){
                        usb.ReadTimeout=500;usb.Open();usb.DiscardInBuffer();
                        receiverState="Пульт 1 · "+port;
                        string part="";bool tooLong=false;
                        while(!stopReceiver){
                            int value;
                            try{value=usb.ReadByte();}catch(TimeoutException){part="";tooLong=false;continue;}
                            if(value!='\n'){
                                if(part.Length>=256)tooLong=true;
                                if(!tooLong)part+=(char)value;continue;
                            }
                            long received=elapsed.ElapsedMilliseconds;
                            int action=tooLong?-1:input.Read(part,received);
                            part="";tooLong=false;
                            if(action<0)continue;
                            Dispatcher.BeginInvoke(new Action(delegate{
                                if(!stopReceiver && elapsed.ElapsedMilliseconds-received<500)FromFirstGen(action);
                            }));
                        }
                    }
                }catch(Exception){receiverState="Пульт 1 · недоступен "+port;}
                for(int i=0;i<30&&!stopReceiver;i++)Thread.Sleep(100);
            }
        });
        worker.IsBackground=true;worker.Start();
    }
}
