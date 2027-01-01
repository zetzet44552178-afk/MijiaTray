using System.IO.Pipes;
using System.Security.Principal;
using System.Security.Cryptography;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Net.Http.Json;
using QRCoder;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
static async Task<string> Send(string line){
 using var timeout=new CancellationTokenSource(4500);
 var ct=timeout.Token;
 using var pipe=new NamedPipeClientStream(".","MijiaTray-"+WindowsIdentity.GetCurrent().User!.Value,PipeDirection.InOut,PipeOptions.Asynchronous,TokenImpersonationLevel.Identification);
 await pipe.ConnectAsync(1600,ct);
 await pipe.WriteAsync(Encoding.UTF8.GetBytes(line+"\n"),ct);
 using var reader=new StreamReader(pipe);
 return await reader.ReadLineAsync(ct)??"offline";
}
static bool Allowed(string cmd)=>System.Text.RegularExpressions.Regex.IsMatch(cmd,@"\A(status|toggle|on|off|boost|undo|(bright|ct|profile|sleep) [0-9]{1,4})\z");
if(args.Length==0){Console.WriteLine("status | on | off | toggle | bright 50 | ct 4000 | profile 1 | sleep 30 | boost | undo | serve <LAN IP> | telegram");return 0;}
if(args[0]=="self-test"){
 var dir=Directory.CreateTempSubdirectory("MijiaTest").FullName;var f=Path.Combine(dir,"demo");var g=f+".new";
 File.WriteAllText(f,"old");File.WriteAllText(g,"new");bool restored=false;
 if(Updater.Swap(f,g,()=>false,()=>restored=true)||!restored||File.ReadAllText(f)!="old")return 2;
 if(!Updater.Swap(f,g,()=>true,()=>{})||File.ReadAllText(f)!="new")return 3;
 if(Allowed("prepare-update")||Allowed("on\\n")||!Allowed("bright 45"))return 4;
 Console.WriteLine("Passed rollback, swap, command allowlist");return 0;
}
if(args[0]=="update"){int code=await Updater.Run(Send);if(!Console.IsInputRedirected){Console.WriteLine("Enter to close");Console.ReadLine();}return code;}
if(args[0]=="telegram"){
 string token=Environment.GetEnvironmentVariable("MIJIA_BOT_TOKEN")??"";
 string owner=Environment.GetEnvironmentVariable("MIJIA_CHAT_ID")??"";
 string appUrl=Environment.GetEnvironmentVariable("MIJIA_MINI_URL")??"";
 if(!long.TryParse(owner,out var uid)||uid<=0||!System.Text.RegularExpressions.Regex.IsMatch(token,@"\A\d+:[\w-]+\z"))return 2;
 using var client=new HttpClient{BaseAddress=new Uri("https://api.telegram.org/bot"+token+"/"),Timeout=TimeSpan.FromSeconds(42)};
 long next=0;
 while(true)try{
   var res=await client.PostAsJsonAsync("getUpdates",new{offset=next,timeout=25,allowed_updates=new[]{"message"}});
   res.EnsureSuccessStatusCode();
   using var batch=JsonDocument.Parse(await res.Content.ReadAsStringAsync());
   foreach(var ev in batch.RootElement.GetProperty("result").EnumerateArray()){
     next=ev.GetProperty("update_id").GetInt64()+1;
     if(!ev.TryGetProperty("message",out var msg)||msg.GetProperty("chat").GetProperty("id").GetInt64()!=uid||
        msg.GetProperty("from").GetProperty("id").GetInt64()!=uid||DateTimeOffset.UtcNow.ToUnixTimeSeconds()-msg.GetProperty("date").GetInt64()>45)continue;
     var cmd=msg.TryGetProperty("web_app_data",out var web)?web.GetProperty("data").GetString():msg.TryGetProperty("text",out var txt)?txt.GetString():"";
     cmd=(cmd??"").Trim().TrimStart('/');
     string text="/on  /off  /toggle  /status\n/bright 60  /ct 4000  /profile 1\n/sleep 30  /undo  /boost";
     if(Allowed(cmd)){
       try{var s=await Send(cmd);if(!s.StartsWith('{'))text=s;else{
         using var state=JsonDocument.Parse(s);var v=state.RootElement;
         text=!v.GetProperty("online").GetBoolean()?"Нет связи":(v.GetProperty("queued").GetBoolean()?"Запрос принят · ":"")+(v.GetProperty("lit").GetBoolean()?"Вкл":"Выкл")+" · "+v.GetProperty("br")+" % · "+v.GetProperty("ct")+" K";
       }}catch{text="Mijia Tray недоступна";}
     }
     var reply=new Dictionary<string,object>{{"chat_id",uid},{"text",text}};
     if(Uri.TryCreate(appUrl,UriKind.Absolute,out var u)&&u.Scheme=="https")
       reply["reply_markup"]=new{keyboard=new[]{new[]{new{text="Mijia Tray",web_app=new{url=appUrl}}}},resize_keyboard=true};
     using var sent=await client.PostAsJsonAsync("sendMessage",reply);sent.EnsureSuccessStatusCode();
   }
 }catch{Console.Error.WriteLine("Telegram unavailable. Check bot credentials and connection.");await Task.Delay(5000);}
}
if(args[0]=="test-web")args=["test-web","127.0.0.1"];
if(args[0]!="serve"&&args[0]!="test-web"){
 var cmd=string.Join(' ',args);if(!Allowed(cmd))return 2;
 try{var s=await Send(cmd);Console.WriteLine(s);return s.StartsWith('{')?0:1;}catch{Console.Error.WriteLine("Mijia Tray unavailable");return 1;}
}
if(args.Length!=2||!IPAddress.TryParse(args[1],out var ip))return 2;
var b=ip.GetAddressBytes();
if(!IPAddress.IsLoopback(ip)&&(b.Length!=4||!(b[0]==10||b[0]==192&&b[1]==168||b[0]==172&&b[1]>=16&&b[1]<=31)))return 2;
var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ContentRootPath=AppContext.BaseDirectory});
builder.Logging.ClearProviders();
var cert=Environment.GetEnvironmentVariable("MIJIA_PFX");
var host=(cert==null?ip.ToString():Environment.GetEnvironmentVariable("MIJIA_DNS")??ip.ToString())+":18731";
var url=(cert==null?"http://":"https://")+host;
builder.WebHost.ConfigureKestrel(k=>{k.Listen(ip,18731,l=>{if(cert!=null)l.UseHttps(cert,Environment.GetEnvironmentVariable("MIJIA_PFX_PASSWORD"));});k.Limits.MaxRequestBodySize=256;});
builder.Services.AddRateLimiter(o=>o.AddFixedWindowLimiter("light",x=>{x.PermitLimit=12;x.Window=TimeSpan.FromSeconds(1);}));
var app=builder.Build();
var key=Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
app.Use(async (ctx,next)=>{
 var r=ctx.Request;
 if(r.Host.Value!=host||r.Headers.Origin.Count>0&&r.Headers.Origin!=url){ctx.Response.StatusCode=403;return;}
 ctx.Response.Headers.CacheControl="no-store";ctx.Response.Headers["Referrer-Policy"]="no-referrer";
 ctx.Response.Headers.ContentSecurityPolicy="default-src 'self'; frame-ancestors 'none'; base-uri 'none'";
 await next();
});
app.UseDefaultFiles();app.UseStaticFiles();app.UseRateLimiter();
app.MapPost("/lamp",async (HttpContext ctx)=>{
 var auth=ctx.Request.Headers.Authorization.ToString();
 if(!CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(auth),Encoding.ASCII.GetBytes("Bearer "+key)))return Results.Unauthorized();
 using var sr=new StreamReader(ctx.Request.Body);var cmd=await sr.ReadToEndAsync();
 if(!Allowed(cmd))return Results.BadRequest();
 try{var s=await Send(cmd);return s.StartsWith('{')?Results.Content(s,"application/json"):Results.BadRequest();}
 catch{return Results.StatusCode(503);}
}).RequireRateLimiting("light");
await app.StartAsync();
if(args[0]=="test-web"){
 using var test=new HttpClient(new HttpClientHandler{UseProxy=false}){BaseAddress=new Uri(url)};
 try{
 if(!(await test.GetStringAsync("/")).Contains("Mijia Tray"))return 5;
 if((await test.PostAsync("/lamp",new StringContent("status"))).StatusCode!=HttpStatusCode.Unauthorized)return 6;
 test.DefaultRequestHeaders.Authorization=new("Bearer",key);
 if((await test.PostAsync("/lamp",new StringContent("prepare-update"))).StatusCode!=HttpStatusCode.BadRequest)return 7;
 var status=await test.PostAsync("/lamp",new StringContent("status"));
 Console.WriteLine("Web UI, authentication, rejected invalid command. Read-only status: "+status.StatusCode);
 return status.IsSuccessStatusCode?0:8;
 }finally{await app.StopAsync();}
}
var address=url+"/#"+key;
var path=Path.Combine(Path.GetTempPath(),"Mijia-"+Guid.NewGuid().ToString("N")+".png");
try{
 File.WriteAllBytes(path,PngByteQRCodeHelper.GetQRCode(address,QRCodeGenerator.ECCLevel.M,9));
 Console.WriteLine("Private session. Trusted LAN only. Ctrl+C to stop.\n"+address+"\nQR: "+path);
 await app.WaitForShutdownAsync();
}finally{File.Delete(path);}
return 0;
