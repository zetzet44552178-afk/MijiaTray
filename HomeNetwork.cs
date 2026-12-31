using System;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;

internal static class HomeNetwork {
    static bool Private(byte[] a){
        return a.Length==4 && (a[0]==10 || a[0]==192&&a[1]==168 || a[0]==172&&a[1]>=16&&a[1]<=31);
    }
    // A single trusted Ethernet segment. Never guess a subnet mask or send global broadcasts.
    internal static bool Allowed(string host,string local){
        IPAddress h,l;
        if(!IPAddress.TryParse(host,out h)||!IPAddress.TryParse(local,out l)||
           h.ToString()!=host||l.ToString()!=local||h.Equals(l))return false;
        var a=h.GetAddressBytes();var b=l.GetAddressBytes();
        return Private(a)&&Private(b)&&a.Take(3).SequenceEqual(b.Take(3))&&
               a[3]>0&&a[3]<255&&b[3]>0&&b[3]<255&&!local.StartsWith("10.10.1.");
    }
    internal static string Broadcast(string local){
        IPAddress ip;
        if(!IPAddress.TryParse(local,out ip)||ip.ToString()!=local||!Private(ip.GetAddressBytes())||local.StartsWith("10.10.1."))
            throw new InvalidOperationException();
        var bytes=ip.GetAddressBytes();bytes[3]=255;
        return new IPAddress(bytes).ToString();
    }
    internal static string Source(string host=null){
        string match=null;
        foreach(var nic in NetworkInterface.GetAllNetworkInterfaces()){
            if(nic.OperationalStatus!=OperationalStatus.Up||nic.NetworkInterfaceType!=NetworkInterfaceType.Ethernet)continue;
            var ip=nic.GetIPProperties();
            foreach(var a in ip.UnicastAddresses){
                if(!Private(a.Address.GetAddressBytes())||a.IPv4Mask==null||a.IPv4Mask.ToString()!="255.255.255.0")continue;
                string local=a.Address.ToString();
                if(!ip.GatewayAddresses.Any(g=>Allowed(g.Address.ToString(),local)))continue;
                if(host!=null&&ip.GatewayAddresses.Any(g=>g.Address.ToString()==host))throw new InvalidOperationException();
                if(match!=null&&match!=local)throw new Exception("Несколько домашних сетей Ethernet");
                match=local;
            }
        }
        if(match==null)throw new Exception("Нужна частная сеть Ethernet с маской /24");
        return match;
    }
}
