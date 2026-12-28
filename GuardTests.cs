using System;
using System.IO;
using System.Threading.Tasks;
partial class Browser{
 async Task GuardTests(){
  await Task.Delay(350);
  Check(brave,"Brave third-party script rule");
  Check(BraveCheck("https://guard-test.invalid/public.js","https://example.org/","script","GET")==0,"Brave exception");
  Check(BraveCheck("https://guard-test.invalid/track.js","https://example.org/","image","GET")==0,"resource type");
  Check(threats.Count>1000,"cached TIF "+threats.Count);
  var baseline=ParseHosts(File.ReadAllText(TifPath));
  Check(baseline.Count==threats.Count&&System.Linq.Enumerable.All(baseline,h=>Threat(h)&&Threat("www."+h)),"every cached domain and subdomain matches");
  var original=threats;threats=new ThreatIndex(1,32);threats.Add("blocked.invalid");
  Check(Threat("sub.blocked.invalid")&&!Threat("notblocked.invalid")&&!Threat("blocked.invalid.example.org"),"suffix boundary");
  bool rejected=false;try{ParseThreats("invalid");}catch{rejected=true;}Check(rejected,"reject corrupt feed");
  New("https://blocked.invalid/");
  for(int j=0;j<100&&active.blocked==0;j++)await Task.Delay(100);
  Check(active.blocked>0&&active.url!="https://blocked.invalid/","blocked top-level navigation");
  threats=original;var web=active.api;
  bool seen=false,allowed=false;
  web.WebResourceRequested+=(sender,args)=>{
   string url=args.Request.Uri;
   if(url=="https://guard-test.invalid/track.js")seen=args.Response!=null&&args.Response.StatusCode==403;
   if(url=="https://guard-test.invalid/public.js")allowed=args.Response==null;
   if(args.Response!=null)return;
   bool doc=url=="https://sample.invalid/";
   string body=doc?"<script src='https://guard-test.invalid/track.js'></script><script src='https://guard-test.invalid/public.js'></script>":"";
   args.Response=env.CreateWebResourceResponse(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(body)),200,"OK",doc?"Content-Type: text/html":"Content-Type: application/javascript");
  };
  Navigate("https://sample.invalid/");
  for(int j=0;j<60&&!(seen&&allowed);j++)await Task.Delay(100);
  Check(seen&&allowed,"WebView2 script block and allowed exception");
  Panel("security");await Task.Delay(500);
  Check(await ui.ExecuteScriptAsync("document.querySelector('#drawer').innerText.includes('ClamAV')")=="true","security panel");
  Check(HasScanner(),"scanner and databases present");
  var target=Path.Combine(root,Guid.NewGuid().ToString("N")+".txt");var stage=target+".partial";
  Check(await ScanAndRelease(stage,target,false)=="Scan unavailable"&&!File.Exists(target),"missing file not released");
  File.WriteAllText(stage,"A harmless plain text document.");
  string result=await ScanAndRelease(stage,target,false);
  Check(result=="Completed"&&!File.Exists(stage)&&File.ReadAllText(target)=="A harmless plain text document.","local ClamAV scan and release · "+result);
  File.Delete(target);
  using(var f=File.Create(stage))f.SetLength(257L*1024*1024);
  Check(await ScanAndRelease(stage,target,false)=="Over 256 MiB scan limit"&&!File.Exists(target),"oversize held");
  File.Delete(stage);
  var feed=await Task.Run(()=>ParseThreats(DownloadHosts(ThreatUrl)));
  Check(feed.Count>1000,"HTTPS threat update");

 }
}
