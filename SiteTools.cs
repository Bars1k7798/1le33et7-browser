using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;
partial class Browser{
 static string Domain(string url){Uri u;return Uri.TryCreate(url,UriKind.Absolute,out u)&&(u.Scheme=="http"||u.Scheme=="https")?u.IdnHost.ToLowerInvariant().TrimEnd('.'):"";}
 bool Rule(Tab t,string kind){var host=Domain(t.url);if(host!=""&&t.compatibilityHost==host)return false;return host!=""&&state.Get(kind+"@"+host,state.Get(kind,kind=="shield"?"on":"off"))=="on";}
 void SiteRule(string kind,string value){
  var host=Domain(active.url);if(host==""||(kind!="shield"&&kind!="night"))return;
  if(value=="reset")state.prefs.Remove(kind+"@"+host);else state.prefs[kind+"@"+host]=Rule(active,kind)?"off":"on";
  RefreshSites();Save();
 }
 void RefreshSites(){
  foreach(var w in windows.Where(x=>x.state==state).ToArray()){
   foreach(var t in w.tabs){w.SetNight(t);w.Filters(t);}
   w.Draw();
  }
 }
 async void SetNight(Tab t){
  var c=t.api;if(c==null||t.sleeping)return;
  bool on=Rule(t,"night");if(t.night==on)return;
  t.night=on;
  try{
   await c.CallDevToolsProtocolMethodAsync("Emulation.setEmulatedMedia",on?@"{""features"":[{""name"":""prefers-color-scheme"",""value"":""dark""}]}":@"{""features"":[]}");
   if(c==t.api&&t.night==on)await c.CallDevToolsProtocolMethodAsync("Emulation.setAutoDarkModeOverride",on?@"{""enabled"":true}":"{}");
  }catch(Exception e){Log("Dark mode "+e.Message);if(t.api==c&&on&&t==active)Notify("Only site-provided dark themes are available.");}
 }
 void TargetMemory(Tab t,bool low){
  if(t.low==low||t.api==null)return;
  try{t.api.MemoryUsageTargetLevel=low?CoreWebView2MemoryUsageTargetLevel.Low:CoreWebView2MemoryUsageTargetLevel.Normal;t.low=low;}catch(Exception e){Log(e.Message);}
 }
 void TrimBackground(){
  foreach(var t in tabs){
   if(t.sleeping||t.view==null||t.loading||t.view.IsDisposed)continue;
   bool low=state.On("trim")&&!Protected(t)&&!t.view.Visible&&(DateTime.UtcNow-t.inactive).TotalSeconds>=(tabs.Count>=6?2:5);
   TargetMemory(t,low);
  }
 }
 void SaveQr(string data,bool copy){
  if(panel!="qr"||data.Length>1500000)return;
  using(var input=new MemoryStream(Convert.FromBase64String(data)))
  using(var image=new Bitmap(input)){
   if(image.Width!=image.Height||image.Width>1600)return;
   if(copy){Clipboard.SetImage(image);Notify("QR code copied");return;}
   using(var d=new SaveFileDialog{FileName="link.png",Filter="PNG image|*.png",RestoreDirectory=true,OverwritePrompt=true}){
    if(d.ShowDialog(this)==DialogResult.OK)image.Save(d.FileName,System.Drawing.Imaging.ImageFormat.Png);
   }
  }
 }
 static readonly HashSet<string> extraAds=new HashSet<string>(new[]{"googlesyndication.com","adservice.google.com","adsafeprotected.com","openx.net","moatads.com","casalemedia.com","bidswitch.net","smartadserver.com","yieldmo.com","adform.net","contextweb.com","sharethrough.com","teads.tv","3lift.com","indexww.com","lijit.com","adservetx.media.net","ads.linkedin.com","ads.yahoo.com","ads.pubmatic.com","adsrvr.org","adroll.com","ads.tiktok.com","analytics.tiktok.com","bat.bing.com","pixel.facebook.com","adnxs-simple.com","criteo.net","ads.stickyadstv.com","serving-sys.com"},StringComparer.OrdinalIgnoreCase);
 static bool MatchAd(string host){
  if(Core.blocked(host,(UIntPtr)host.Length)!=0)return true;
  while(host.Contains(".")){if(extraAds.Contains(host))return true;host=host.Substring(host.IndexOf('.')+1);}
  return false;
 }
 void NavigatePolicy(Tab t,string url){
  var host=Domain(url);if(host!=t.site){t.compatibilityHost="";t.site=host;t.blocked=0;t.bytes=0;t.pid=0;t.meter="";}
  t.url=url;Filters(t);SetNight(t);
 }
 object SiteRows(){
  if(panel!="sites")return null;
  var live=tabs.Where(t=>Web(t.url)).ToArray();
  var sharedPids=new HashSet<int>(live.Where(t=>t.pid!=0).GroupBy(t=>t.pid).Where(g=>g.Select(t=>Domain(t.url)).Distinct().Count()>1).Select(g=>g.Key));
  return live.GroupBy(t=>Domain(t.url)).Select(g=>{
   var procs=g.Where(t=>t.pid!=0&&!sharedPids.Contains(t.pid)).GroupBy(t=>t.pid).Select(p=>p.First()).ToList();
   return new{host=g.Key,count=g.Count(),id=g.First().id,ram=procs.Any()&&procs.All(p=>p.res>=0)?procs.Sum(p=>p.res):-1,cpu=procs.Any()&&procs.All(p=>p.loadPct>=0)?procs.Sum(p=>p.loadPct):-1,shared=g.Any(t=>sharedPids.Contains(t.pid)),net=g.Sum(t=>t.bytes),blocks=g.Sum(t=>t.blocked),sleep=g.Count(t=>t.sleeping||t.released)};
  }).OrderByDescending(x=>x.ram).ToArray();
 }
}
