using System;
using System.IO;
using System.Threading.Tasks;
using System.Linq;
partial class Browser{
 async Task SiteTests(){
  if(!test)return;
  var t=active;var c=t.api;
  Panel("qr");await Task.Delay(420);
  string data=json.Deserialize<string>(await ui.ExecuteScriptAsync("document.getElementById('qrCanvas').toDataURL().split(',')[1]"));
  Check(data!=null&&data.Length>500,"QR canvas");File.WriteAllBytes(Path.Combine(app,"testQR.png"),Convert.FromBase64String(data));
  Panel("siteTools");SiteRule("night","");await Task.Delay(650);
  Check(await c.ExecuteScriptAsync("matchMedia('(prefers-color-scheme: dark)').matches")=="true","dark preference");
  Log("Dark rendering "+await c.ExecuteScriptAsync("getComputedStyle(document.body).backgroundColor"));
  SiteRule("night","reset");SiteRule("shield","");Check(!t.shield,"ad blocking exception");SiteRule("shield","reset");
  Check(t.shield&&MatchAd("a.openx.net")&&!MatchAd("notopenx.net"),"ad host boundaries");
  int blocks=t.blocked;
  await c.ExecuteScriptAsync("window.probe=new Image();document.body.append(window.probe);window.probe.src='https://sub.fixture-ads.invalid/leet-test.png'");await Task.Delay(650);
  Check(t.blocked>blocks,"blocked image request");
  Panel("sites");await TabMeters();Draw();await Task.Delay(350);
  Check(t.pid>0&&await ui.ExecuteScriptAsync("document.getElementById('drawer').innerText.includes('example.com')")=="true","per-site renderer data");
  Panel("");await Task.Delay(350);
  Check(!t.metering,"traffic meter off");
  if(File.Exists(Path.Combine(app,"compat.flag"))){
   foreach(var url in new[]{"https://www.netflix.com/","https://discord.com/login","https://accounts.google.com/","https://www.hsbc.co.uk/","https://open.spotify.com/","https://www.youtube.com/"})await VisitForTest(url);
  }
 }
}
