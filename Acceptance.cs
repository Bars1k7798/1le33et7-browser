using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Text;
using Microsoft.Web.WebView2.WinForms;
partial class Browser{
 async Task Acceptance(){
  if(!test)return;
  var c=active.api;
  Panel("passkeys");await Task.Delay(430);Log("Windows Hello status "+helloStatus);
  Check(await ui.ExecuteScriptAsync("document.querySelectorAll('#drawer [data-a=hello]').length===3")=="true","Windows Hello controls");Panel("");
  Check(!c.Profile.IsPasswordAutosaveEnabled&&!c.Profile.IsGeneralAutofillEnabled,"password saving and autofill disabled");
  Check(!ValidFeed("http://example.org/")&&!ValidFeed("https://a@example.org")&&ValidFeed("https://github.com/example/project/releases/latest/download/next.leet"),"HTTPS updater validation");
  Check((await c.ExecuteScriptAsync(articleJS)).Length>30,"reader text");
  var pdf=Path.Combine(root,"example.pdf");
  if(File.Exists(pdf))File.Delete(pdf);
  Check(await c.PrintToPdfAsync(pdf)&&Encoding.ASCII.GetString(File.ReadAllBytes(pdf),0,5)=="%PDF-","export PDF");
  using(var viewer=new WebView2{Width=420,Height=310}){
   Controls.Add(viewer);viewer.BringToFront();
   var done=new TaskCompletionSource<bool>();
   viewer.NavigationCompleted+=(s,e)=>{if(viewer.Source!=null&&viewer.Source.IsFile)done.TrySetResult(e.IsSuccess);};
   await LoadDocument(viewer,pdf);
   await Task.WhenAny(done.Task,Task.Delay(9000));
   Check(done.Task.IsCompleted&&done.Task.Result&&!viewer.CoreWebView2.Settings.IsWebMessageEnabled,"isolated PDF navigation");
  }
  foreach(string key in new[]{"alerts","downloads"}){
   Panel(key);await Task.Delay(230);
   Check(await ui.ExecuteScriptAsync("document.querySelector('#drawer').innerText.length>12")=="true",key+" drawer");
  }
  Panel("");state.prefs["vertical"]="on";
  foreach(string layout in new[]{"classic","original"}){
   state.prefs["layout"]=layout;Draw();await Task.Delay(310);
   Check(await ui.ExecuteScriptAsync("document.querySelector('#strip').getBoundingClientRect().width===194&&getComputedStyle(document.querySelector('#strip')).flexDirection==='column'")=="true"&&viewport.Left>=194,"vertical tabs "+layout);
  }
  state.prefs["vertical"]="off";Draw();
 }
 async Task VisitForTest(string url){
  New(url);var t=active;
  for(int j=0;j<125&&(t.loading||t.api==null);j++)await Task.Delay(100);
  await Task.Delay(2300);
  if(t.api!=null)Log("Public page "+new Uri(url).Host+" "+await t.api.ExecuteScriptAsync("[location.hostname,document.readyState,document.body.innerText.length,document.title.slice(0,55),document.querySelectorAll('input,button,a').length,typeof navigator.requestMediaKeySystemAccess]"));
  CloseTab(t);await Task.Delay(250);
 }
 async Task Fixture(){
  if(!test)return;
  var original=active;
  string folder=Path.Combine(root,"Origin");
  Directory.CreateDirectory(folder);
  File.WriteAllText(Path.Combine(folder,"test.html"),"<title>Local test</title><article><h1>Article</h1><p>Visible</p><nav><p>Hidden</p></nav></article><form><input autocomplete=username><input type=password autocomplete=current-password></form>");
  New("https://example.org/");
  var t=active;
  for(int j=0;j<90&&(t.api==null||t.loading);j++)await Task.Delay(100);
  var c=t.api;
  const string origin="https://testsite.invalid";
  c.SetVirtualHostNameToFolderMapping("testsite.invalid",folder,Microsoft.Web.WebView2.Core.CoreWebView2HostResourceAccessKind.Deny);
  var loaded=new TaskCompletionSource<bool>();
  c.NavigationCompleted+=(s,e)=>loaded.TrySetResult(e.IsSuccess);
  c.Navigate(origin+"/test.html");
  await Task.WhenAny(loaded.Task,Task.Delay(9000));
  Check(loaded.Task.IsCompleted&&loaded.Task.Result,"local web fixture");
  await TestPasskeys(c);
  string article=await c.ExecuteScriptAsync(articleJS);
  Check(article.Contains("Visible")&&!article.Contains("Hidden"),"reader skips navigation");
  Check(await c.ExecuteScriptAsync("document.forms[0].elements[1].type==='password'&&!!navigator.credentials")=="true","login form and credentials API");
  var kind=Microsoft.Web.WebView2.Core.CoreWebView2PermissionKind.Notifications;
  Exception fault=null;try{
   await c.Profile.SetPermissionStateAsync(kind,origin,Microsoft.Web.WebView2.Core.CoreWebView2PermissionState.Allow);
   Log("Test notification "+await c.ExecuteScriptAsync("(()=>{try{window.testNotice=new Notification('Fixture',{body:'Test',silent:true});return Notification.permission}catch(e){return e.name}})()"));
   await Task.Delay(700);Log("Test notifications received "+alerts.Count);
   state.prefs["alerts"]="off";int n=alerts.Count;
   await c.ExecuteScriptAsync("new Notification('Disabled',{silent:true})");await Task.Delay(400);
   Check(alerts.Count==n,"disabled notifications suppressed");
  }catch(Exception ex){fault=ex;}state.prefs.Remove("alerts");alerts.Clear();await c.Profile.SetPermissionStateAsync(kind,origin,Microsoft.Web.WebView2.Core.CoreWebView2PermissionState.Default);if(fault!=null)throw fault;
  SelectTab(original);CloseTab(t);
 }
 async Task Soak(){
  if(!test)return;
  await Fixture();
  await VisitForTest("https://www.hsbc.co.uk/");
  await VisitForTest("https://www.youtube.com/");
  await VisitForTest("https://github.com/login");
  state.prefs["ram"]="8192";Budget();
  var keep=active;int count=tabs.Count;
  for(int n=0;n<40;n++){
   New("https://example.org/");
   var t=active;
   for(int j=0;j<90&&(t.api==null||t.loading);j++)await Task.Delay(100);
   if(t.api==null||t.loading||t.failed)throw new Exception("Cycle "+n);
   SelectTab(keep);CloseTab(t);await Task.Delay(350);
   if(n%10==9){await Task.Delay(1500);Budget();Log("Cycle "+(n+1)+" resident "+residentMiB+" MiB");}
  }
  state.prefs.Remove("ram");Check(tabs.Count==count&&keep.api!=null,"40 tab lifecycles");
 }
}
