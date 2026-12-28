using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using Microsoft.Web.WebView2.Core;
partial class Browser {

 List<CoreWebView2BrowserExtension> extensions=new List<CoreWebView2BrowserExtension>();
 List<CoreWebView2PermissionSetting> permissions=new List<CoreWebView2PermissionSetting>();
 void Apply(CoreWebView2 c){
  c.Profile.IsPasswordAutosaveEnabled=false;
  c.Profile.IsGeneralAutofillEnabled=false;
  c.Profile.PreferredTrackingPreventionLevel=state.On("shield")?CoreWebView2TrackingPreventionLevel.Strict:CoreWebView2TrackingPreventionLevel.Balanced;
 }
 void Connect(Tab t,CoreWebView2 c){
  if(c.Profile.ProfileName==ui.CoreWebView2.Profile.ProfileName)throw new InvalidOperationException("Site profile is not isolated.");
  c.Settings.IsReputationCheckingRequired=true;
  c.ServerCertificateErrorDetected+=(s,e)=>e.Action=CoreWebView2ServerCertificateErrorAction.Cancel;
  c.Settings.IsWebMessageEnabled=false;c.Settings.AreHostObjectsAllowed=false;
  t.low=t.night=t.allRequests=false;Filters(t);Apply(c);lastProfile=c.Profile;
  WireSite(t,c);
  if(test&&stabilityMode)Fixture(c);
  UpdateMeter(t);
 }
 static void WireSite(Tab t,CoreWebView2 c){
  c.FaviconChanged+=(s,e)=>t.owner.SendIcon(t,c);
  c.NavigationStarting+=(s,e)=>{
   if(t.owner.ending||t.api!=c){e.Cancel=true;return;}
   t.lastError="";t.navigationId=e.NavigationId;t.iconGeneration++;
   if(!Web(e.Uri)){e.Cancel=true;t.loading=false;t.owner.Draw();return;}
   if(Threat(Domain(e.Uri))){
    e.Cancel=true;t.loading=false;t.blocked++;t.url=Web(c.Source)?c.Source:"";
    t.owner.Notify("Blocked by HaGeZi threat protection · "+Domain(e.Uri));return;
   }
   if(t.url!=e.Uri){t.scrollX=t.scrollY=0;}t.owner.thumbnails.Remove(t.id);if(e.Uri!=FeedHome)t.cleanCandidate=false;
   t.checkedAt=DateTime.MinValue;if(t==t.owner.floating)t.owner.BeginInvoke(new Action(()=>t.owner.DropPlayer(t)));t.loading=true;t.error="";t.owner.NavigatePolicy(t,e.Uri);t.owner.Draw();
  };
  c.FrameNavigationStarting+=(s,e)=>{if(Threat(Domain(e.Uri))){e.Cancel=true;t.blocked++;}};
  c.SourceChanged+=(s,e)=>{if(Web(c.Source)){if(c.Source!=FeedHome)t.cleanCandidate=false;t.owner.NavigatePolicy(t,c.Source);t.owner.Draw();t.owner.Save();}};
  c.DocumentTitleChanged+=(s,e)=>{t.title=c.DocumentTitle.Length>0?c.DocumentTitle.Substring(0,Math.Min(120,c.DocumentTitle.Length)):t.url;t.owner.Draw();};
  c.NavigationCompleted+=(s,e)=>{
   if(t.owner.ending||t.api!=c||t.navigationId!=e.NavigationId)return;
   t.loading=false;if(!e.IsSuccess)t.cleanCandidate=false;
   if(e.IsSuccess&&Web(c.Source)){
    t.url=c.Source;t.owner.RestorePosition(t);t.owner.PrepareThumb(t);
    if(!t.owner.priv){t.owner.state.historyVersion++;t.owner.state.history.RemoveAll(x=>x.url==t.url);t.owner.state.history.Insert(0,t.Link());if(t.owner.state.history.Count>2000)t.owner.state.history.RemoveAt(2000);}
   }else if(!e.IsSuccess&&e.WebErrorStatus!=CoreWebView2WebErrorStatus.OperationCanceled)t.owner.notice=t.lastError=e.WebErrorStatus.ToString();
   t.owner.Draw();t.owner.Save();
  };
  c.NewWindowRequested+=(s,e)=>{e.Handled=true;if(e.IsUserInitiated&&Web(e.Uri))t.owner.BeginInvoke(new Action(()=>t.owner.New(e.Uri)));};
  c.LaunchingExternalUriScheme+=(s,e)=>e.Cancel=true;
  c.ScreenCaptureStarting+=(s,e)=>t.capture=true;
  c.NotificationReceived+=(s,e)=>t.owner.Alert(e);
  c.PermissionRequested+=(s,e)=>{
   if(e.PermissionKind==CoreWebView2PermissionKind.Notifications&&(t.owner.priv||!t.owner.state.On("alerts")||!e.IsUserInitiated||!e.Uri.StartsWith("https://",StringComparison.OrdinalIgnoreCase))){e.SavesInProfile=false;e.State=CoreWebView2PermissionState.Deny;return;}
   if(e.PermissionKind==CoreWebView2PermissionKind.Camera||e.PermissionKind==CoreWebView2PermissionKind.Microphone)t.capture=true;var def=e.GetDeferral();t.owner.BeginInvoke(new Action(()=>{
    try{
     var choice=MessageBox.Show(t.owner,new Uri(e.Uri).GetLeftPart(UriPartial.Authority)+" requests "+e.PermissionKind+". Allow?","Site permission",MessageBoxButtons.YesNoCancel,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2);
     e.SavesInProfile=!t.owner.priv&&choice!=DialogResult.Cancel;
     e.State=choice==DialogResult.Yes?CoreWebView2PermissionState.Allow:CoreWebView2PermissionState.Deny;
    }finally{def.Complete();}
   }));
  };
  c.DownloadStarting+=(s,e)=>t.owner.Receive(t,e);
  c.IsDocumentPlayingAudioChanged+=(s,e)=>{t.media=c.IsDocumentPlayingAudio;t.owner.Draw();};
  c.ContainsFullScreenElementChanged+=(s,e)=>{if(t==t.owner.active&&t!=t.owner.floating)t.owner.Fullscreen(c.ContainsFullScreenElement);};
  c.ProcessFailed+=(s,e)=>{
   if(t.owner.ending||t.owner.IsDisposed||!t.owner.IsHandleCreated||t.api!=c)return;
   if(e.ProcessFailedKind==CoreWebView2ProcessFailedKind.RenderProcessExited||e.ProcessFailedKind==CoreWebView2ProcessFailedKind.BrowserProcessExited)
    t.owner.BeginInvoke(new Action(()=>{if(!t.owner.ending&&t.owner.tabs.Contains(t)&&t.api==c)t.owner.Failure(t,"Page process exited. Reload to recover.");}));
  };
  if(test)extraAds.Add("fixture-ads.invalid");
  c.WebResourceRequested+=(s,e)=>{
   string url=e.Request.Uri,h=Domain(url);if(h=="")return;
   bool deny=Threat(h);
   if(!deny&&t.shield&&e.ResourceContext!=CoreWebView2WebResourceContext.Document){
    string kind=e.ResourceContext.ToString().ToLowerInvariant();
    if(kind=="xhr"||kind=="fetch")kind="xmlhttprequest";
    deny=MatchAd(h)||(t.owner.Enhanced&&Filtered(h))||(brave&&BraveCheck(url,t.url,kind,e.Request.Method)==1);
   }
   if(deny){t.blocked++;e.Response=t.owner.env.CreateWebResourceResponse(null,403,"Blocked","");}
  };
 }
 void ResetSignals(Tab t){
  t.pid=0;t.network=null;t.metering=t.transitioning=false;t.policy="";t.checkedAt=DateTime.MinValue;
 }
 bool InspectTraffic {get{return panel=="sites"||panel=="performance"||panel=="tabs";}}
 void UpdateMeters(){foreach(var t in tabs)UpdateMeter(t);}
 static readonly Regex encoded=new Regex("encodedDataLength[^0-9]+([0-9]+)",RegexOptions.Compiled);
 async void UpdateMeter(Tab t){
  if(t.transitioning||t.api==null||t.metering==InspectTraffic)return;
  var c=t.api;
  t.transitioning=true;
  try{
   if(t.network==null){
    t.network=c.GetDevToolsProtocolEventReceiver("Network.loadingFinished");
    t.network.DevToolsProtocolEventReceived+=(s,e)=>{
     var m=encoded.Match(e.ParameterObjectAsJson);long n;
     if(m.Success&&long.TryParse(m.Groups[1].Value,out n))t.bytes+=n;
    };
   }
   while(!ending&&t.api==c&&t.metering!=InspectTraffic){
    bool enable=InspectTraffic;
    await c.CallDevToolsProtocolMethodAsync(enable?"Network.enable":"Network.disable",enable?"{\"maxTotalBufferSize\":1,\"maxResourceBufferSize\":1}":"{}");
    if(t.api!=c)return;
    t.metering=enable;
   }
  }catch(Exception e){Log(e.Message);}finally{if(t.api==c)t.transitioning=false;}
 }
 Dictionary<int,long> tabCpu=new Dictionary<int,long>();long tabTime;
 async Task TabMeters(){
  if(env==null)return;
  var infos=await env.GetProcessExtendedInfosAsync();
  if(ending)return;
  var stamp=DateTime.UtcNow.Ticks;
  var samples=new Dictionary<int,long>();var measured=new Dictionary<int,Tab>();
  foreach(var t in tabs.ToArray()){
   t.meter="";t.pid=0;
   if(t.api==null||t.loading||t.api.FrameId==0)continue;
   var id=t.api.FrameId;
   foreach(var info in infos){
    if(!info.AssociatedFrameInfos.Any(f=>f.FrameId==id))continue;
    int pid=info.ProcessInfo.ProcessId;Tab other;
    if(measured.TryGetValue(pid,out other)){t.meter=other.meter;t.pid=pid;t.res=other.res;t.loadPct=other.loadPct;break;}
    try{using(var proc=Process.GetProcessById(pid)){
     long old,cur=proc.TotalProcessorTime.Ticks;samples[pid]=cur;
     string cpu=tabCpu.TryGetValue(pid,out old)?Core.cpu_percent(cur-old,stamp-tabTime,Environment.ProcessorCount).ToString("F1")+"% CPU":"sampling CPU";
     long resident=Footprint.PrivateResident(proc);
     measured[pid]=t;t.pid=pid;t.res=resident;t.loadPct=tabCpu.ContainsKey(pid)?Core.cpu_percent(cur-old,stamp-tabTime,Environment.ProcessorCount):-1;
     t.meter="Renderer "+pid+" · "+(resident<0?(proc.WorkingSet64/1048576)+" MiB total":(resident/1048576)+" MiB private")+" · "+cpu;
    }}catch{}break;
   }
  }
  tabCpu=samples;tabTime=stamp;
 }
 Dictionary<int,long> previous=new Dictionary<int,long>();
 long priorTime,lastBytes;
 bool ticking;
 async void StartRules(){await RefreshRules(false);}
 async Task TickTabs(){
  if(!ready||ending||ticking)return;ticking=true;
  try{
   if(DateTime.UtcNow>=nextThreat||DateTime.UtcNow>=nextVirus)RefreshSecurity(false);
   TrimBackground();Budget();if(Enhanced&&!fetching&&!priv&&!test&&DateTime.UtcNow>=nextFetch)StartRules();await ManageIdle();if(ending)return;
   if(InspectTraffic)await TabMeters();else if(tabCpu.Count>0){tabCpu.Clear();tabTime=0;}
   if(InspectTraffic)Draw();
   if(panel!="performance"||ending)return;
   var ids=env.GetProcessInfos().Select(p=>p.ProcessId).Concat(new[]{Process.GetCurrentProcess().Id}).Distinct().ToArray();
   bool privateKnown=true;long residentTotal=0;
   long memory=0,cpu=0,now=DateTime.UtcNow.Ticks;int count=0;
   foreach(int id in ids)try{using(var proc=Process.GetProcessById(id)){
    long resident=Footprint.PrivateResident(proc);if(resident<0)privateKnown=false;else residentTotal+=resident;
    memory+=proc.WorkingSet64;count++;long ticks=proc.TotalProcessorTime.Ticks,old;
    if(previous.TryGetValue(id,out old))cpu+=Math.Max(0,ticks-old);previous[id]=ticks;
   }}catch{}
   foreach(var gone in previous.Keys.Except(ids).ToArray())previous.Remove(gone);
   long bytes=tabs.Sum(t=>t.bytes);
   SampleGpu(ids);
   ui.CoreWebView2.PostWebMessageAsJson(json.Serialize(new{kind="stats",gpu,memory=privateKnown?residentTotal:memory,privateKnown,count,cpu=priorTime==0?-1:Core.cpu_percent(cpu,now-priorTime,Environment.ProcessorCount),bytes,rate=priorTime==0?0:Math.Max(0,bytes-lastBytes)*10000000.0/(now-priorTime)}));
   priorTime=now;lastBytes=bytes;
  }finally{ticking=false;}
 }
 async Task ProfilePanel(){
  var c=active.api;
  if(panel=="extensions"&&!priv)await ListExtensions();
  else if(panel=="privacy"&&c!=null){
   permissions=(await c.Profile.GetNonDefaultPermissionSettingsAsync()).ToList();
   ui.CoreWebView2.PostWebMessageAsJson(json.Serialize(new{kind="privacy",items=permissions.Select(x=>x.PermissionOrigin+" • "+x.PermissionKind+" "+x.PermissionState)}));
  }
 }
}
