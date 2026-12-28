using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Windows.Forms;
using Microsoft.Web.WebView2.WinForms;
using System.Reflection;
[assembly:AssemblyTitle("1le33et7")]
[assembly:AssemblyProduct("1le33et7 Browser")]
[assembly:AssemblyVersion("17.0.1.0")]
partial class Browser {
 static void Check(bool ok,string name){if(!ok)throw new Exception("Failed "+name);Log("OK "+name);}
 async Task ConsumerTests(){
  if(!test)return;
  Check(ExternalUrl(new[]{"--open","https://example.org/"})!=null&&ExternalUrl(new[]{"--open","file:///D:/ignore"})==null&&ExternalUrl(new[]{"--open","javascript:void(0)"})==null&&ExternalUrl(new[]{"--open","https://a.b/","x"})==null,"HTTP routing only");
  Check(Risky("photo.png.exe")&&Risky("flip\u202Etxt")&&!Risky("readme.txt"),"risky download prompts");
  var sample=new Transfer{path="sample.txt",status="Completed",site="example.com",bytes=600};
  state.transfers.Add(sample);FlushProfile();
  Check(json.Deserialize<State>(File.ReadAllText(file)).transfers.Last().site=="example.com","persistent downloads");
  Panel("downloads");await Task.Delay(240);
  Check(await ui.ExecuteScriptAsync("!!document.querySelector('[data-a=showfile]')")=="true","download drawer");
  Panel("");state.prefs["layout"]="classic";Draw();await Task.Delay(260);
  Check(await ui.ExecuteScriptAsync("document.querySelector('#nav').getBoundingClientRect().bottom")=="86","Classic toolbar");
  using(var f=File.Create(Path.Combine(app,"classic.jpg")))await ui.CoreWebView2.CapturePreviewAsync(Microsoft.Web.WebView2.Core.CoreWebView2CapturePreviewImageFormat.Jpeg,f);
  var fldr=Path.Combine(root,"Fixtures");Directory.CreateDirectory(fldr);
  File.WriteAllText(Path.Combine(fldr,"Bookmarks"),@"{""roots"":{""store"":{""name"":""School"",""children"":[{""url"":""https://www.example.org/lesson"",""name"":""Lesson""},{""url"":""https://www.example.org/lesson""},{""url"":""file:///no""}]}}}");
  File.WriteAllText(Path.Combine(fldr,"Preferences"),@"{""homepage"":""https://example.org/"",""default_search_provider_data"":{""template_url_data"":{""keyword"":""bing.com""}}}");
  var plan=new Migration();plan.ReadProfile(fldr,"Edge");
  plan.Html("<DL><H3>Maths</H3><DL><A HREF=\"https://www.example.net/math\">Test</A></DL></DL>");
  Check(plan.links.Count==2&&plan.links[0].folder=="Edge / School"&&plan.settings["search"]=="bing"&&plan.links[1].folder=="Imported / Maths","profile and HTML import with folders, duplicate filtering");
  var ext=Path.Combine(root,"Widget");Directory.CreateDirectory(ext);
  File.WriteAllText(Path.Combine(ext,"manifest.json"),@"{""manifest_version"":3,""name"":""Popup test"",""version"":""1.0"",""action"":{""default_popup"":""test.html""}}");
  File.WriteAllText(Path.Combine(ext,"test.html"),"<body>Popup ready</body>");
  var archive=Path.Combine(root,"test.zip");if(File.Exists(archive))File.Delete(archive);
  ZipFile.CreateFromDirectory(ext,archive);var dest=Path.Combine(root,Guid.NewGuid().ToString("N"));UnzipExtension(archive,dest);
  bool reject=false;try{SafeChild(dest,@"..\outside.txt");}catch(InvalidDataException){reject=true;}
  Check(reject&&File.Exists(Path.Combine(dest,"manifest.json")),"ZIP path containment and extraction");
  Panel("extensions");var p=await ExtensionProfile();
  var a=await p.AddBrowserExtensionAsync(dest);
  try{
   await a.EnableAsync(false);await a.EnableAsync(true);await ListExtensions();
   Check(extensions.Any(x=>x.Id==a.Id),"install, disable and enable extension");
   var frame=await ShowAction(a,"test.html");await Task.Delay(1450);
   bool ok=!frame.IsDisposed&&await ((WebView2)frame.Controls[0]).ExecuteScriptAsync("document.body.innerText")=="\"Popup ready\"";
   if(!frame.IsDisposed)frame.Close();
   Check(ok,"extension popup content");
  }catch{throw;}await a.RemoveAsync();
  Panel("");
  var before=tabs.Count;
  Check(await Task.Run(()=>Forward("https://example.com/")),"send link to running process");
  for(int i=0;i<100&&(before==tabs.Count||active.loading||active.api==null);i++)await Task.Delay(120);
  Check(tabs.Count==before+1&&active.title=="Example Domain"&&active.api.Settings.IsReputationCheckingRequired,"forwarded site and reputation checks");
  await active.api.ExecuteScriptAsync("document.body.style.height='4000px';scrollTo(0,421)");CapturePosition(active);await Task.Delay(280);
  var snapshot=Snapshot();
  Check(snapshot.pages[snapshot.selected].y==421&&snapshot.pages.Count>=2&&viewport.Top==(int)Math.Round(ui.DeviceDpi*86/96.0),"scroll checkpoint and Classic viewport");
  var second=new Browser(false){opening=snapshot};second.Show();
  for(int i=0;i<100&&(!second.ready||second.active==null||second.active.loading||second.active.api==null);i++)await Task.Delay(120);
  Check(second.active.title=="Example Domain"&&second.tabs.Count==snapshot.pages.Count&&second.tabs.Count(x=>x.view!=null)==1,"lazy window restoration");
  await second.active.api.ExecuteScriptAsync("document.body.style.height='4000px'");await Task.Delay(550);
  Check(await second.active.api.ExecuteScriptAsync("Math.round(scrollY)")=="421","scroll restored");
  FlushProfile();Check(json.Deserialize<State>(File.ReadAllText(file)).layouts.Count==2,"two window checkpoint");second.Close();
  Panel("");Draw();await Task.Delay(200);
  Check(await ui.ExecuteScriptAsync("getComputedStyle(document.querySelector('.tab .siteBadge')).display!=='none'")=="true","Classic icons");
  await active.api.ExecuteScriptAsync("(()=>{const l=document.createElement('link'),c=document.createElement('canvas');c.width=c.height=32;const g=c.getContext('2d');g.fillStyle='blue';g.fillRect(0,0,32,32);l.rel='icon';l.href=c.toDataURL();document.head.append(l)})()");
  for(int n=0;n<24&&await ui.ExecuteScriptAsync("siteIcons.has('https://example.com')")!="true";n++)await Task.Delay(150);
  Check(await ui.ExecuteScriptAsync("siteIcons.has('https://example.com')")=="true","decoded page favicon");
  Log("Favicon sources "+await ui.ExecuteScriptAsync("siteIcons.size"));
  KeysDown(ui,new KeyEventArgs(Keys.Control|Keys.Shift|Keys.A));await Task.Delay(420);
  Check(await ui.ExecuteScriptAsync("document.querySelector('#tabQuery').value='example';tabFilter();document.querySelectorAll('[data-tabid]:not([hidden])').length>0")=="true","tab search");
  Panel("");state.prefs["layout"]="original";Draw();await Task.Delay(280);
  while(tabs.Count<10)New("");
  await Task.Delay(350);
  Check(await ui.ExecuteScriptAsync("document.querySelector('#strip').classList.contains('crowded')&&getComputedStyle(document.querySelector('.tab .siteBadge')).display!=='none'")=="true","Gothic crowded icons");
  KeysDown(ui,new KeyEventArgs(Keys.Control|Keys.D1));await Task.Delay(200);Check(tabs[0]==active,"Ctrl+1");
  KeysDown(ui,new KeyEventArgs(Keys.Control|Keys.D9));await Task.Delay(200);Check(tabs.Last()==active,"Ctrl+9");
  while(tabs.Count>2)CloseTab(tabs.Last());
  await Task.Delay(350);
  Check(await ui.ExecuteScriptAsync("getComputedStyle(document.querySelector('.tab .siteBadge')).display==='none'")=="true","Gothic sparse titles");
  state.prefs["layout"]="original";Draw();await FeatureTests();
 }
}
