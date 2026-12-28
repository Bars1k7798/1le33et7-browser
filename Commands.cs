using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Text.RegularExpressions;
using Microsoft.Web.WebView2.Core;
partial class Browser {
 void Fullscreen(bool yes){
  if(full==yes)return;if(yes)EndSplit();full=yes;
  if(full){oldState=WindowState;oldBounds=Bounds;WindowState=FormWindowState.Normal;FormBorderStyle=FormBorderStyle.None;Bounds=Screen.FromControl(this).Bounds;}
  else{FormBorderStyle=FormBorderStyle.None;Bounds=oldBounds;WindowState=oldState;}
  Draw();
 }
 void KeysDown(object s,KeyEventArgs e){
  if(!ready)return;
  if(e.KeyCode==Keys.F6){e.Handled=e.SuppressKeyPress=true;
   if(ui.ContainsFocus&&active.view!=null&&panel=="")active.view.Focus();
   else{ui.Focus();ui.ExecuteScriptAsync("document.getElementById('address').select()");}
   return;
  }
  string action="",value="";
  if(e.Control){
   if(!e.Shift&&e.KeyCode>=Keys.D1&&e.KeyCode<=Keys.D9){int pos=e.KeyCode==Keys.D9?tabs.Count-1:(int)e.KeyCode-(int)Keys.D1;if(pos<tabs.Count){action="select";value=pos.ToString();}}
   if(e.Shift&&e.KeyCode==Keys.A){action="panel";value="tabs";}
   switch(e.KeyCode){
    case Keys.Tab:action="select";value=((tabs.IndexOf(active)+(e.Shift?-1:1)+tabs.Count)%tabs.Count).ToString();break;
    case Keys.Oemplus:case Keys.Add:action="zoom";value="1";break;
    case Keys.OemMinus:case Keys.Subtract:action="zoom";value="-1";break;
    case Keys.D0:action="zoom";value="0";break;
   }
   string chord=(e.Shift?"Shift+":"")+e.KeyCode;
   foreach(var command in remappable)if(Binding(command)==chord){
    if(new[]{"bookmarks","history","downloads","commands","find"}.Contains(command)){action="panel";value=command;}else action=command;
    break;
   }
  }else if(e.KeyCode==Keys.F11)action="full";
  else if(e.KeyCode==Keys.F12)action="dev";
  else if(e.KeyCode==Keys.F5)action="reload";
  else if(e.KeyCode==Keys.Escape&&(panel!=""||full))action=full?"full":"dismiss";
  else if(e.Alt&&e.KeyCode==Keys.Left)action="back";
  else if(e.Alt&&e.KeyCode==Keys.Right)action="forward";
  if(e.Control&&e.Shift&&e.KeyCode==Keys.P){action="pip";value="";}
  if(e.Control&&e.Shift&&e.KeyCode==Keys.G){action="pref";value="game";}
  if(e.Control&&e.Shift&&e.KeyCode==Keys.S){action="panel";value="capture";}
  if(e.Control&&e.KeyCode==Keys.Oemcomma){action="panel";value="preferences";}
  if(action=="")return;
  e.Handled=true;e.SuppressKeyPress=true;
  BeginInvoke(new Action(async()=>{try{await Command(new Dictionary<string,string>{{"a",action},{"v",value},{"b",state.Get("game","off")=="on"?"off":"on"}});}catch(Exception x){Notify(x.Message);}}));
 }
 void Panel(string name){
  if(full)Fullscreen(false);
  if(panel=="find"&&active.api!=null)active.api.Find.Stop();
  if(name!="performance")DisposeCounters();
  if(name!="extensions")CloseManager();panel=name;UpdateMeters();panelWidth=panel==""||panel=="preferences"?0:state.Get("panel","slim")=="wide"?448:366;Slide(panelWidth);
  if(panel=="performance")priorTime=0;
  if(panel=="passkeys")RefreshHello();
  if(panel!="")ui.Focus();else if(active.view!=null)active.view.Focus();Draw();
 }
 async Task Command(Dictionary<string,string> m){
  string a=m["a"],v=m.ContainsKey("v")?m["v"]:"",b=m.ContainsKey("b")?m["b"]:"";
  if(a=="ready"){
   if(ready)return;ready=true;Startup();await Fade(true);Log("Ready");if(test&&safe&&initial){await TestEmergency();return;}if(test&&!priv&&initial){
#if SCREENSHOTS
    await Screenshots();
#elif BENCH
    VisitBatch();
#else
    SelfTest();
#endif
   }else if(initial&&!priv&&state.On("autoUpdates")&&(state.Get("releaseUrl","")!=""||File.Exists(Path.Combine(Release.inbox,"next.leet"))))await Updates("auto");return;
  }
  if(a=="error"){Log("JS "+v);return;}
  if(!ready)return;
  int i;if(!int.TryParse(v,out i))i=tabs.IndexOf(active);
  var t=active;var c=t.api;
  switch(a){
   case "qrImage":SaveQr(v,b=="copy");return;
   case "siteRule":SiteRule(v,b);return;
   case "reader":await Reader();return;
   case "dragTab":BeginTabDrag(v);return;
   case "receiveTab":ReceiveTab(v,b);return;
   case "endTabDrag":EndTabDrag(v);return;
   case "emergency":if(!safe)System.Diagnostics.Process.Start(Application.ExecutablePath,"--safe");return;
   case "savedPages":if(safe)ReadSavedPages();return;
   case "dns":Panel("dns");await InspectDns();return;
   case "enableDoh":await EnableDoh();return;
   case "networkSettings":System.Diagnostics.Process.Start("ms-settings:network-advancedsettings");return;
   case "compat":Compatibility(t);return;
   case "freshSite":if(Web(t.url))new Browser(true){launchLink=t.url}.Show();return;
   case "backup":BackupAction(v);return;
   case "pdf":await Pdf(v=="export");return;
   case "clearAlerts":alerts.Clear();Draw();return;
   case "clip":ClipOverlay(v);return;
   case "preview":ShowPreview(v);return;
   case "split":if(v=="")EndSplit();else Split(tabs.FirstOrDefault(z=>z.id==v));return;
   case "swap":if(partner!=null)SelectTab(partner);return;
   case "screenshot":await CapturePage(v);return;
   case "translate":Translate(v);return;
   case "refreshSecurity":RefreshSecurity(true);Draw();return;
   case "refreshFilters":await RefreshRules(true);return;
   case "updates":await Updates(v);return;
   case "band":var target=tabs.FirstOrDefault(z=>z.id==v);var spec=json.Deserialize<string[]>(b);Group(target,spec[0],spec[1]);Panel("");return;
   case "fold":if(!folded.Remove(v))folded.Add(v);Draw();return;
   case "go":if(v=="1le33et7://abyss"){state.prefs["accent"]="";state.prefs["theme"]="abyss";Home();break;}var url=Target(v);Panel("");Navigate(url);break;
   case "link":New(Target(v));break;
   case "home":var home=state.Get("home","");if(Web(home))Navigate(home);else Home();break;
   case "new":New("");break;
   case "window":new Browser(safe).Show();break;
   case "private":new Browser(true).Show();break;
   case "select":SelectTab(tabs[i]);if(b=="keyboard")ui.Focus();return;
   case "close":CloseTab(tabs[i]);break;
   case "tabMenu":ShowTabMenu(tabs.FirstOrDefault(z=>z.id==v));return;
   case "tabId":var desired=tabs.FirstOrDefault(z=>z.id==v);if(desired!=null)SelectTab(desired);return;
   case "pin":var pin=tabs[i];pin.pinned=!pin.pinned;tabs.Remove(pin);tabs.Insert(tabs.Count(item=>item.pinned),pin);break;
   case "duplicate":New(tabs[i].url);break;
   case "move":var x=tabs[i];int dst=Core.destination(tabs.Count,tabs.Count(z=>z.pinned),i,int.Parse(b),x.pinned?1:0);tabs.RemoveAt(i);tabs.Insert(dst,x);break;
   case "mute":if(tabs[i].api!=null)tabs[i].api.IsMuted=tabs[i].muted=!tabs[i].muted;break;
   case "sleep":await Suspend(tabs[i],true);break;
   case "undo":if(state.closed.Count>0){int k=v==""?0:i;var l=state.closed[k];state.closed.RemoveAt(k);New(l.url,l.pin);}break;
   case "restore":Recover();return;
   case "discardRecovery":DismissRecovery();Panel("");Save();return;
   case "focus":Panel("");ui.Focus();ui.CoreWebView2.PostWebMessageAsJson("{\"kind\":\"focus\"}");return;
   case "stop":if(c!=null)c.Stop();break;
   case "reload":if(c!=null)c.Reload();else if(Web(t.url))Navigate(t.url);break;
   case "back":if(c!=null&&c.CanGoBack)c.GoBack();break;
   case "forward":if(c!=null&&c.CanGoForward)c.GoForward();break;
   case "panel":Panel(v);await ProfilePanel();return;
   case "hello":HelloAction(v);return;
   case "defaults":System.Diagnostics.Process.Start("ms-settings:defaultapps");return;
   case "migrate":ImportProfile(v);break;
   case "dismiss":Panel("");return;
   case "full":Fullscreen(!full);break;
   case "print":if(c!=null)c.ShowPrintUI();break;
   case "save":if(c!=null)await c.ShowSaveAsUIAsync();break;
   case "dev":if(c!=null)c.OpenDevToolsWindow();break;
   case "zoom":if(t.view!=null)t.view.ZoomFactor=i==0?1:Math.Min(5,Math.Max(.25,t.view.ZoomFactor+.1*i));break;
   case "star":if(Web(t.url)&&state.bookmarks.RemoveAll(l=>l.url==t.url)==0)state.bookmarks.Insert(0,t.Link());break;
   case "folder":state.bookmarks[i].folder=b;break;
   case "remove":state.bookmarks.RemoveAt(i);break;
   case "import":ImportHtml();break;
   case "key":Rebind(v,b);break;
   case "wall":if(!priv)Wallpaper();break;
   case "pref":if(v=="releaseUrl"&&b!=""&&!ValidFeed(b))throw new Exception("Use an HTTPS release URL.");if(v=="home"&&b!=""&&!Web(b))throw new Exception("Enter a full HTTP or HTTPS address.");state.prefs[v]=b;
    if(v=="advanced"||v=="shield"||v=="night"){RefreshSites();nextFetch=DateTime.MinValue;}
    if(v=="trim")foreach(var w in windows.Where(w=>w.state==state))w.TrimBackground();
    if(v=="ram")Budget();if(v=="smooth")notice="Restart for site scrolling changes";
    if(v=="previews"&&b=="off"){thumbnails.Clear();recentShots.Clear();}
    if(v=="ghost"||v=="game")notice=(v=="ghost"?"Ghost Mode":"Gaming Mode")+" "+b;if(v=="theme")state.prefs.Remove("accent");if(v=="shield"){
     foreach(var w in windows.Where(wnd=>wnd.state==state)){
      var firstSite=w.tabs.FirstOrDefault(item=>item.api!=null);
      if(firstSite!=null)w.Apply(firstSite.api);
     }
    }
    Panel(panel);break;
   case "clearhistory":state.history.Clear();state.closed.Clear();DismissRecovery();state.session.Clear();break;
   case "clear":if(c!=null&&MessageBox.Show(this,"Delete cookies, site storage and cache? This signs you out.","Clear browsing data",MessageBoxButtons.OKCancel)==DialogResult.OK){
    await c.Profile.ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.AllSite|CoreWebView2BrowsingDataKinds.DiskCache|CoreWebView2BrowsingDataKinds.BrowsingHistory);notice="Site data cleared";
   }break;
   case "cookies":if(c!=null){var cookies=await c.CookieManager.GetCookiesAsync(t.url);foreach(var cookie in cookies)c.CookieManager.DeleteCookie(cookie);notice=cookies.Count+" matching cookies removed";}break;
   case "resetpermission":var perm=permissions[i];await c.Profile.SetPermissionStateAsync(perm.PermissionKind,perm.PermissionOrigin,CoreWebView2PermissionState.Default);await ProfilePanel();return;
   case "ext":case "zip":case "toggleext":case "removeext":case "popup":
    if(!priv)await ExtensionCommand(a,v);return;
   case "find":if(c!=null&&v!=""){var opts=env.CreateFindOptions();opts.FindTerm=v;opts.SuppressDefaultFindDialog=true;opts.ShouldHighlightAllMatches=true;await c.Find.StartAsync(opts);notice=c.Find.MatchCount+" matches";}break;
   case "next":if(c!=null)c.Find.FindNext();break;
   case "prev":if(c!=null)c.Find.FindPrevious();break;
   case "pause":case "resume":case "cancel":case "showfile":case "pauseAll":case "resumeAll":case "forgetFile":case "clearTransfers":TransferAction(a,v);return;
   case "selection":if(c!=null){string text=json.Deserialize<string>(await c.ExecuteScriptAsync("String(window.getSelection()).slice(0,4000)"));ui.CoreWebView2.PostWebMessageAsJson(json.Serialize(new{kind="selection",text}));}return;
   case "pip":await FloatVideo();return;
   case "frame":WindowAction(v);return;
   case "protect":
    if(Web(tabs[i].url)){
     string h=new Uri(tabs[i].url).Host;
     var hosts=state.Get("exclude","").Split(',').Select(aHost=>aHost.Trim().ToLowerInvariant()).Where(aHost=>aHost!="").Distinct().ToList();
     if(!hosts.Remove(h)){hosts.Add(h);notice="Always awake · "+h;}else notice="Sleep allowed · "+h;
     state.prefs["exclude"]=string.Join(",",hosts);
    }
    break;
   case "sleepAll":
    foreach(var tab in tabs.ToArray())if(tab!=active)await Suspend(tab,true);
    notice=tabs.Count(z=>z.sleeping)+" sleeping · protected tabs stay awake";break;
   case "wakeAll":
    foreach(var tab in tabs.Where(z=>z.released).ToArray()){
     tab.inactive=DateTime.UtcNow;tab.keepUntil=DateTime.MaxValue;NavigateTab(tab,tab.url);
    }
    foreach(var tab in tabs.Where(z=>z.sleeping&&z.api!=null)){tab.api.Resume();tab.sleeping=false;TargetMemory(tab,false);SetNight(tab);tab.policy="";tab.inactive=DateTime.UtcNow;}break;
   case "group":
    if(v.Trim()==""||v.Length>40||state.groups.ContainsKey(v))throw new Exception("Choose a unique name up to 40 characters");
    var links=tabs.Where(z=>Web(z.url)).Select(z=>z.Link()).ToList();
    if(links.Count==0)throw new Exception("Open a website first");
    state.groups[v]=links;notice="Saved "+links.Count+" tabs";break;
   case "removeGroup":state.groups.Remove(v);break;
   case "openGroup":
    Tab firstTab=null;
    foreach(var l in state.groups[v].Where(y=>Web(y.url))){
     var z=new Tab{url=l.url,title=l.name,pinned=l.pin,band=l.band,tint=l.tint};
     tabs.Insert(l.pin?tabs.Count(y=>y.pinned):tabs.Count,z);
     if(firstTab==null)firstTab=z;
    }
    if(firstTab!=null)SelectTab(firstTab);break;
   case "chat":if(v.Length>0)Clipboard.SetText(v);New("https://chatgpt.com/");break;
  }
  if(a=="star"||a=="folder"||a=="remove"||a=="import")state.bookmarkVersion++;
  if(a=="clearhistory")state.historyVersion++;
  if(a=="star"||a=="folder"||a=="remove"||a=="import"||a=="clearhistory"||a=="pref"||a=="key"||a=="protect"||a=="group"||a=="removeGroup"||a=="wall"){
   foreach(var w in windows.Where(x=>x.state==state&&x!=this))w.Draw();
  }
  Draw();
  if(a=="pin"||a=="move"||a=="restore"||a=="openGroup"||a=="star"||a=="folder"||a=="remove"||a=="import"||a=="clearhistory"||a=="pref"||a=="key"||a=="protect"||a=="group"||a=="removeGroup"||a=="wall")Save();
 }
 async void SelfTest(){
  try{
   if(File.Exists(Path.Combine(app,"compat.flag"))){await Test17();Log("PASS");Close();return;}
   if(File.Exists(Path.Combine(app,"guard.flag"))){await GuardTests();await StabilityChecks();await Test16();Log("PASS");Close();return;}
   await Task.Delay(750);
   using(var f=File.Create(Path.Combine(app,"test-home.jpg")))await ui.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Jpeg,f);
   if(!Target("two words").StartsWith("https://www.google.com/search?q=two%20words"))throw new Exception("Search provider");
   if(Target("example.com")!="https://example.com/")throw new Exception("Address routing");
   Log("Google default and URL routing confirmed");
   WindowAction("max");await Task.Delay(600);
   Log("Homepage and viewport "+await ui.ExecuteScriptAsync("[innerWidth,innerHeight,document.querySelector('#crest')===null,document.getElementById('search').getBoundingClientRect().top]"));
   using(var f=File.Create(Path.Combine(app,"test-wide.jpg")))await ui.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Jpeg,f);
   WindowAction("max");await Task.Delay(350);
   var start=active;
   await ui.ExecuteScriptAsync("document.getElementById('query').value='https://example.com/';document.getElementById('search').requestSubmit()");
   for(int j=0;j<20&&active.url=="";j++)await Task.Delay(100);
   for(int j=0;j<80&&active.loading;j++)await Task.Delay(250);
   Log("navigation "+active.title+" "+active.url);
   var page=active;
   if(page.api==null)throw new Exception("No page");
   if(page.title!="Example Domain")throw new Exception("Test page not loaded");
   if(page.api.Profile.IsInPrivateModeEnabled||!ui.CoreWebView2.Profile.IsInPrivateModeEnabled||page.api.Profile.ProfileName==ui.CoreWebView2.Profile.ProfileName||page.api.Settings.IsWebMessageEnabled)throw new Exception("Profile separation");
   Log("Separate shell and site profiles confirmed");
   await SiteTests();await Acceptance();if(File.Exists(Path.Combine(app,"soak.flag")))await Soak();else await Fixture();
   await TestPlayer(page);
   await TabMeters();Log("renderer "+page.meter);
   await Command(new Dictionary<string,string>{{"a","find"},{"v","example"}});
   Log("find "+page.api.Find.MatchCount);
   page.api.Find.Stop();
   await Command(new Dictionary<string,string>{{"a","zoom"},{"v","1"}});Log("zoom "+page.view.ZoomFactor);
   await ui.ExecuteScriptAsync("document.querySelector('[data-a=new]').click()");
   await Task.Delay(350);
   if(active==page)throw new Exception("New tab button");
   start=active;
   page.pinned=true;await Suspend(page,true);
   if(page.sleeping)throw new Exception("Pinned tab slept");page.pinned=false;
   await page.api.ExecuteScriptAsync("window.testForm=document.createElement('textarea');document.body.appendChild(testForm);testForm.value='keep';void 0");
   await Suspend(page,true);
   if(page.sleeping)throw new Exception("Form slept");
   await page.api.ExecuteScriptAsync("testForm.remove();delete window.testForm");
   Log("Pinned and edited tabs stayed awake");
   for(int attempt=0;attempt<8&&!page.sleeping;attempt++){
    await Suspend(page,true);
    if(!page.sleeping){Log("Sleep deferred · "+page.policy+" audio="+page.media+" visible="+page.view.Visible+" busy="+Protected(page)+" notice="+notice);await Task.Delay(350);}
   }
   if(!page.sleeping||!page.api.IsSuspended)throw new Exception("Manual suspension failed");
   Log("suspended "+page.sleeping);
   SelectTab(page);if(page.api.IsSuspended)throw new Exception("Resume failed");Log("resumed "+!page.api.IsSuspended);
   await Command(new Dictionary<string,string>{{"a","star"}});
   await ui.ExecuteScriptAsync("document.querySelector('#rail [data-panel=performance]').click()");
   await Task.Delay(400);if(panel!="performance"||active!=page)throw new Exception("Sidebar click");
   await TickTabs();await Task.Delay(500);
   Log("panel "+await ui.ExecuteScriptAsync("document.body.innerText.slice(-250)"));
   if(await ui.ExecuteScriptAsync("document.querySelector('#stats').innerText.toLowerCase().includes('private ram')||document.querySelector('#stats').innerText.toLowerCase().includes('working sets')")!="true")throw new Exception("Memory label");
   var parked=new Tab{released=true,url=FeedHome,title="YouTube",policy="Reload on selection"};
   tabs.Add(parked);Panel("tabs");await Task.Delay(280);
   if(await ui.ExecuteScriptAsync("document.querySelectorAll('.tab.released').length===1 && document.querySelector('#drawer').innerText.includes('Reload on selection')")!="true")throw new Exception("Missing release indicator");
   tabs.Remove(parked);Panel("modes");await Task.Delay(230);
   await ui.ExecuteScriptAsync("document.querySelector('#drawer [data-v=copies]').click()");
   await Task.Delay(230);
   if(state.On("copies"))throw new Exception("Cannot disable duplicate release");
   await ui.ExecuteScriptAsync("document.querySelector('#drawer [data-v=copies]').click()");
   await Task.Delay(230);
   if(!state.On("copies"))throw new Exception("Cannot enable duplicate release");
   Log("RAM label, reload indicator and duplicate release switch confirmed");
   Panel("");
   CloseTab(page);Log("closed "+state.closed.Count+" bookmarks "+state.bookmarks.Count);
   await Command(new Dictionary<string,string>{{"a","undo"}});
   await Task.Delay(1000);Log("reopen "+active.title);
   var other=new Browser(true);other.Show();
   for(int j=0;j<40&&!other.ready;j++)await Task.Delay(200);
   other.New("https://example.com/");
   for(int j=0;j<60&&other.active.loading;j++)await Task.Delay(200);
   if(other.active.api==null||!other.active.api.Profile.IsInPrivateModeEnabled||other.state.history.Count!=0)throw new Exception("Private test failed");
   Log("private profile confirmed");other.Close();
   FlushProfile();var snapshot=json.Deserialize<State>(File.ReadAllText(file));
   if(!snapshot.session.Any(z=>z.url=="https://example.com/"))throw new Exception("session save failed");
   Log("session persisted");
   var count=tabs.Count;
   KeysDown(ui,new KeyEventArgs(Keys.Control|Keys.T));await Task.Delay(200);
   if(tabs.Count!=count+1)throw new Exception("shortcut failed");
   Log("Ctrl+T dispatch passed");
   foreach(var key in new[]{"settings","links","privacy","chat","commands","tabs","downloads","bookmarks","history","music","menu","performance"}){
    Panel(key);await Task.Delay(95);
    if(await ui.ExecuteScriptAsync("document.querySelector('aside h2').innerText.toLowerCase()")!="\""+(key=="settings"?"terminal":key=="chat"?"chatgpt":key)+"\"")throw new Exception("panel failed "+key);
   }
   Log("12 panels rendered");
   restore=new List<Link>(snapshot.session);
   await Command(new Dictionary<string,string>{{"a","restore"}});
   for(int j=0;j<60&&active.loading;j++)await Task.Delay(200);
   if(active.title!="Example Domain")throw new Exception("Restore failed");
   Log("restored "+active.title);
   Panel("privacy");await ProfilePanel();
   Panel("extensions");await ProfilePanel();
   Log("permission and extension lists loaded");
   Panel("settings");await Task.Delay(200);
   await ui.ExecuteScriptAsync("let input=document.querySelector('#terminal');input.value='set theme crimson';input.dispatchEvent(new KeyboardEvent('keydown',{key:'Enter',bubbles:true}))");
   await Task.Delay(200);if(state.Get("theme","rose")!="crimson")throw new Exception("Terminal");
   Log("terminal confirmed");
   await ui.ExecuteScriptAsync("document.querySelector('#terminal').blur()");
   await Task.Delay(350);
   using(var f=File.Create(Path.Combine(app,"test-settings.jpg")))await ui.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Jpeg,f);
   if(await ui.ExecuteScriptAsync("document.querySelectorAll('.entrypoint').length")!="6")throw new Exception("Settings categories");
   await ui.ExecuteScriptAsync("document.querySelector('.entrypoint').click()");
   if(await ui.ExecuteScriptAsync("!!document.querySelector('[data-key=font]')")!="true")throw new Exception("Appearance");
   await ui.ExecuteScriptAsync("document.querySelector('#mode [data-v=ghost]').click()");
   await Task.Delay(250);
   if(state.On("ghost"))throw new Exception("Ghost toggle");
   await ui.ExecuteScriptAsync("document.querySelector('#mode [data-v=game]').click()");
   await Task.Delay(250);
   if(!state.On("game"))throw new Exception("Gaming toggle");
   Log("Six sections, appearance, Ghost and Gaming confirmed");
   Panel("workspaces");await Task.Delay(180);
   await ui.ExecuteScriptAsync("document.querySelector('#groupName').value='Examples';document.querySelector('[data-a=groupName]').click()");
   await Task.Delay(250);
   if(!state.groups.ContainsKey("Examples"))throw new Exception("Workspace save");
   int before=tabs.Count;
   await ui.ExecuteScriptAsync("document.querySelector('[data-a=openGroup]').click()");
   await Task.Delay(500);
   if(tabs.Count!=before+state.groups["Examples"].Count)throw new Exception("Workspace open");
   Log("Workspace save and reopen confirmed");
   await Command(new Dictionary<string,string>{{"a","protect"}});
   if(state.Get("exclude","")!="example.com")throw new Exception("Protection");
   await Command(new Dictionary<string,string>{{"a","protect"}});
   Log("Site protection toggle confirmed");
   Panel("performance");await Task.Delay(340);
   if(viewport.Width>=ClientSize.Width-250||active.view.Width<=viewport.Width)throw new Exception("Overlay layout");
   Panel("");await Task.Delay(340);
   if(inset!=0)throw new Exception("Closing animation");
   Log("Panel motion and overlay confirmed");
   before=tabs.Count;
   await ui.ExecuteScriptAsync("document.querySelector('#ai').click()");
   await Task.Delay(400);
   if(tabs.Count!=before+1||!active.url.StartsWith("https://chatgpt.com/")||panel!="")throw new Exception("Direct ChatGPT");
   Log("Direct ChatGPT tab confirmed");
   WindowAction("max");await Task.Delay(240);
   if(WindowState!=FormWindowState.Maximized)throw new Exception("Maximize");
   WindowAction("max");await Task.Delay(240);
   if(WindowState!=FormWindowState.Normal)throw new Exception("Restore size");
   Log("Maximize and restore confirmed");
   Panel("");Home();
   await ConsumerTests();Log("PASS");Close();
  }catch(Exception e){Log(e.ToString());Close();}
 }
}
