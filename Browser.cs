using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

class Core {
 [DllImport("LeetCore.dll")] public static extern int destination(int n,int pins,int from,int to,int pin);
 [DllImport("LeetCore.dll")] public static extern int next_tab(int n,int active,int closed);
 [DllImport("LeetCore.dll")] public static extern int should_sleep(uint flags,uint seconds,uint minutes,int game,int manual);
 [DllImport("LeetCore.dll")] public static extern int blocked([MarshalAs(UnmanagedType.LPStr)]string h,UIntPtr n);
 [DllImport("LeetCore.dll")] public static extern double cpu_percent(long ticks,long elapsed,int cores);
 [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
}
class Link { public string band="",tint=""; public string name="",url="",folder=""; public bool pin; public int x,y; public bool muted; }
class State {
 public List<WindowSave> layouts=new List<WindowSave>();
 public List<Transfer> transfers=new List<Transfer>();
 public Dictionary<string,string> actions=new Dictionary<string,string>();
 public bool unclean;
 [ScriptIgnore] public int historyVersion,bookmarkVersion;
 public List<Link> bookmarks=new List<Link>(),history=new List<Link>(),session=new List<Link>(),closed=new List<Link>();
 public Dictionary<string,List<Link>> groups=new Dictionary<string,List<Link>>();
 public Dictionary<string,string> prefs=new Dictionary<string,string>();
 public string Get(string k,string fallback){return prefs.ContainsKey(k)?prefs[k]:fallback;}
 public bool On(string k){return Get(k,"on")=="on";}
}
class Tab {
 public Browser owner;public string compatibilityHost="",lastError="";
 public ulong navigationId;
 public bool night,low,shield; public string site="";public int pid;public long res;public double loadPct;
 public readonly string id=Guid.NewGuid().ToString("N"); public WebView2 view;
 public string url="",title="New tab",error="";
 public DateTime previewAt;public bool previewTaking; public bool allRequests; public string band="",tint=""; public int iconGeneration; public int scrollX,scrollY; public string restoreAt="";
 public bool pinned,loading,sleeping,media,muted,failed,suspending;
 public int blocked,downloads;
 public double heat;
 public DateTime checkedAt,visit=DateTime.UtcNow;
 public bool metering,transitioning,released,cleanCandidate;
 public DateTime keepUntil;
 public CoreWebView2DevToolsProtocolEventReceiver network;
 public string policy="";
 public long bytes; public string meter=""; public bool capture;
 public DateTime inactive=DateTime.UtcNow;
 public CoreWebView2 api {get{return view==null||view.IsDisposed?null:view.CoreWebView2;}}
 public Link Link(){return new Link{band=band,tint=tint,name=title,url=url,pin=pinned,x=scrollX,y=scrollY,muted=muted};}
}
partial class Browser:Form {
 static string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"1le33et7Desktop");
 static string app=AppDomain.CurrentDomain.BaseDirectory;
 static JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=16000000};
 static State shared;
 static List<Browser> windows=new List<Browser>();
 CoreWebView2Environment chrome;
 static Task<CoreWebView2Environment> normal,incognito;
 string SiteRoot {get{return test?Path.Combine(root,"Testing"):root;}}
 string ScrollFlag {get{return MotionEnabled&&state.On("smooth")?"--enable-smooth-scrolling":"--disable-smooth-scrolling";}}
 async Task EnsureSites(){
  if(env!=null)return;
  if(priv){
   if(incognito==null||incognito.IsFaulted)incognito=CoreWebView2Environment.CreateAsync(null,ephemeral,new CoreWebView2EnvironmentOptions{AdditionalBrowserArguments=ScrollFlag});
   env=await incognito;
  }else{
   if(normal==null||normal.IsFaulted)normal=CoreWebView2Environment.CreateAsync(null,Path.Combine(SiteRoot,"Sites"),new CoreWebView2EnvironmentOptions{AreBrowserExtensionsEnabled=true,AdditionalBrowserArguments=ScrollFlag});
   env=await normal;
  }
 }

 static string ephemeral=Path.Combine(root,"Private-"+Guid.NewGuid().ToString("N"));
 static bool test; static System.Threading.Mutex instance;
 static string file {get{return Path.Combine(root,test?"test-state.json":"profile.json");}}
 static void Log(string msg){if(test)File.AppendAllText(Path.Combine(app,"test.log"),msg+Environment.NewLine);}
 static void Report(Exception ex){if(test)Log(ex.ToString());else MessageBox.Show(ex.Message,"1le33et7");}
 [STAThread] static void Main(string[] args){
  safe=args.Length==1&&args[0]=="--safe"||args.Length==0&&(Control.ModifierKeys&Keys.Shift)!=0;
  test=args.Length==1&&(args[0]=="--self-test"||args[0]=="--test-safe");
  if(test&&args[0]=="--test-safe")safe=true;
  if(test){root=Path.Combine(app,"TestProfile");ephemeral=Path.Combine(root,"Private-"+Guid.NewGuid().ToString("N"));File.WriteAllText(Path.Combine(app,"test.log"),"");}
  string link=ExternalUrl(args);
  if(args.Length>0&&!test&&!safe&&link==null){MessageBox.Show("Only HTTP and HTTPS web links are supported.");return;}
  if(!test&&!safe&&args.Length==0&&File.Exists(BootMarker)&&!System.Threading.Mutex.TryOpenExisting(@"Local\1le33et7-Desktop",out instance)){
   safe=MessageBox.Show("The previous launch did not finish. Open an isolated safe window without extensions or saved settings?","Startup recovery",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)==DialogResult.Yes;
  }
  bool created;
  instance=new System.Threading.Mutex(true,test&&safe?@"Local\1le33et7-TestSafe":safe?@"Local\1le33et7-Safe":test?@"Local\1le33et7-Test":@"Local\1le33et7-Desktop",out created);
  if(!created){if(safe){MessageBox.Show("Safe mode is already open.");return;}if(!test&&!Forward(link??""))MessageBox.Show("Close the older browser version first, then retry the link.","1le33et7");return;}
  Core.SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  Application.ThreadException+=(s,e)=>Report(e.Exception);
  Directory.CreateDirectory(root);
  if(!test&&!safe)try{File.WriteAllText(BootMarker,"starting");}catch{}
  if(!safe&&!test)shared=LoadProfile();
  if(shared==null)shared=new State();
  System.Net.ServicePointManager.SecurityProtocol=System.Net.SecurityProtocolType.Tls12; // Legacy Framework compiler defaults to TLS 1.0.
  InitSecurity();
  if(safe){
   shared=SafeDefaults();
   ephemeral=Path.Combine(root,"Emergency-"+Guid.NewGuid().ToString("N"));
  }else PrepareSession();
  var mainWindow=new Browser(safe){launchLink=link,initial=true};
  mainWindow.Show();if(!safe)Listen(mainWindow);Application.Run();GC.KeepAlive(instance);
 }
 bool priv,full,ready,ending;
 State state;
 List<Tab> tabs=new List<Tab>();
 Tab active;
 WebView2 ui;
 CoreWebView2Environment env;
 Timer timer=new Timer{Interval=2000};
 readonly Timer persist=new Timer{Interval=380};
 List<Link> restore;
 string panel="",notice="";
 int panelWidth;
 Rectangle oldBounds;
 FormWindowState oldState;
 public Browser(bool privacy){
  priv=privacy||safe;state=priv?new State():shared;
  if(priv)state.prefs=new Dictionary<string,string>(shared.prefs);
  restore=new List<Link>(priv?state.session:pending.SelectMany(w=>w.pages));
  Text="1le33et7"+(safe?" • Safe mode":priv?" • Private":"");BackColor=Color.Black;MinimumSize=new Size(850,580);Size=new Size(1350,850);StartPosition=FormStartPosition.CenterScreen;
  Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);Frame();PrepareViews();WirePop();windows.Add(this);KeyPreview=false;
  persist.Tick+=(s,e)=>FlushProfile();
  Shown+=async (s,e)=>{try{await Init();}catch(Exception x){Opacity=1;Report(x);Close();}};
  Resize+=(s,e)=>{LayoutPage();Save();};ResizeEnd+=(s,e)=>Save();
  FormClosing+=ClosingData;FormClosing+=(s,e)=>{if(e.Cancel)return;DisposeCounters();ending=true;FlushProfile(true);DropPlayer(floating);timer.Dispose();motion.Dispose();persist.Dispose();windows.Remove(this);};
  FormClosed+=(s,e)=>{if(windows.Count==0)Application.ExitThread();};
 }
 async Task Init(){
  await EnsureSites();
  if(ending)return;
  // Share Chromium infrastructure, never the trusted shell's web data or controller.
  chrome=env;
  var shellOptions=chrome.CreateCoreWebView2ControllerOptions();
  shellOptions.ProfileName="LeetInterfaceV8";
  shellOptions.IsInPrivateModeEnabled=true;
  ui=new WebView2{Dock=DockStyle.Fill,DefaultBackgroundColor=Color.Black};Controls.Add(ui);
  await ui.EnsureCoreWebView2Async(chrome,shellOptions);
  ui.KeyDown+=KeysDown;ui.AllowExternalDrop=true;
  var c=ui.CoreWebView2;
  c.Profile.IsPasswordAutosaveEnabled=false;c.Profile.IsGeneralAutofillEnabled=false;
  if(c.Profile.ProfileName!="LeetInterfaceV8"||!c.Profile.IsInPrivateModeEnabled)throw new InvalidOperationException("Interface profile was not isolated.");
  c.Settings.IsReputationCheckingRequired=true;c.Settings.IsNonClientRegionSupportEnabled=true;c.Settings.AreDefaultContextMenusEnabled=false;c.Settings.AreDevToolsEnabled=false;c.Settings.IsZoomControlEnabled=false;
  c.Settings.AreHostObjectsAllowed=false;c.Settings.AreBrowserAcceleratorKeysEnabled=false;
  c.PermissionRequested+=(s,e)=>e.State=CoreWebView2PermissionState.Deny;
  c.NewWindowRequested+=(s,e)=>e.Handled=true;
  c.FrameNavigationStarting+=(s,e)=>e.Cancel=true;
  c.NavigationStarting+=(s,e)=>{if(e.Uri!="https://shell.invalid/shell.html")e.Cancel=true;};
  c.WebMessageReceived+=async(s,e)=>{try{if(e.Source=="https://shell.invalid/shell.html"&&!ending)await Command(json.Deserialize<Dictionary<string,string>>(e.WebMessageAsJson));}catch(Exception x){Notify(x.Message);Log(x.ToString());}};
  Directory.CreateDirectory(WallpaperPath);
  c.SetVirtualHostNameToFolderMapping("art.invalid",WallpaperPath,CoreWebView2HostResourceAccessKind.DenyCors);
  c.SetVirtualHostNameToFolderMapping("shell.invalid",Path.Combine(app,"ui"),CoreWebView2HostResourceAccessKind.Deny);
  c.Navigate("https://shell.invalid/shell.html");
  timer.Tick+=async(s,e)=>{try{await TickTabs();if(++scrollTick%4==0&&WindowState!=FormWindowState.Minimized)CapturePosition(active);}catch(Exception x){Log(x.Message);}};timer.Start();
 }
 // One atomic disk update per burst, with a bounded delay during long navigations.
 void Save(){
  if(!priv&&!ending&&ready&&!persist.Enabled)persist.Start();
 }
 void FlushProfile(bool closingWindow=false){
  persist.Stop();
  if(priv||(ending&&!closingWindow)||!ready)return;
  try{
   Checkpoint(closingWindow);
   File.WriteAllText(file+".new",json.Serialize(state));
   if(File.Exists(file))File.Replace(file+".new",file,null);else File.Move(file+".new",file);
   if(!test&&(closingWindow||DateTime.UtcNow-lastBackup>TimeSpan.FromMinutes(15)))try{StoreCopy(state);}catch(Exception ex){notice="Backup failed: "+ex.Message;}
  }catch(Exception e){Log(e.Message);notice="Could not save profile";}
 }
 static bool Web(string s){Uri u;return Uri.TryCreate(s,UriKind.Absolute,out u)&&(u.Scheme=="http"||u.Scheme=="https")&&u.UserInfo=="";}
 string Target(string s){
  s=s.Trim();if(s.Length==0||s=="1le33et7://home")return "";
  if(Web(s))return new Uri(s).AbsoluteUri;
  if(s.Contains("://"))throw new Exception("Only HTTP and HTTPS addresses are supported.");
  if(!s.Any(Char.IsWhiteSpace)&&(s.Split('/')[0].Contains(".")||s.StartsWith("localhost"))){
   string addr=(s.StartsWith("localhost")||s.StartsWith("127.")?"http://":"https://")+s;if(Web(addr))return new Uri(addr).AbsoluteUri;
  }
  var engine=state.Get("search","google");
  return (engine=="google"?"https://www.google.com/search?q=":engine=="bing"?"https://www.bing.com/search?q=":"https://duckduckgo.com/?q=")+Uri.EscapeDataString(s);
 }
 void New(string url,bool pin=false){
  var t=new Tab{pinned=pin};tabs.Insert(pin?tabs.Count(x=>x.pinned):tabs.Count,t);SelectTab(t);if(Web(url))Navigate(url);
 }
 void SelectTab(Tab t){
  if(full&&active!=null)Fullscreen(false);
  Tab previousTab=active;
  if(previousTab!=null&&previousTab!=t){
   CapturePosition(previousTab);Preview(previousTab);if(t==partner)partner=previousTab;else if(!Web(t.url)||t==floating)EndSplit();previousTab.inactive=DateTime.UtcNow;
   if(t.view==null&&previousTab!=partner&&previousTab!=floating&&previousTab.view!=null)previousTab.view.Visible=false;
  }
  if(active!=t){
   if(t.released||t.keepUntil==DateTime.MaxValue)t.keepUntil=DateTime.UtcNow.AddSeconds(60);
   t.heat=Math.Min(5,Heat(t,DateTime.UtcNow)+1);t.visit=DateTime.UtcNow;
  }
  if(t.band!="")folded.Remove(t.band);active=t;Save();t.policy="";t.checkedAt=DateTime.MinValue;
  if(panel!=""){CloseManager();DisposeCounters();panel="";panelWidth=0;Slide(0);UpdateMeters();}
  pop.Hide();overTab=null;
  if(t.view!=null){
   if(t.api!=null&&t.api.IsSuspended)t.api.Resume();t.sleeping=false;TargetMemory(t,false);SetNight(t);
   // Let Chromium render the strip while the native window switches focus.
   RenderState(false);
   LayoutPage();t.view.Visible=true;if(t!=floating)t.view.Focus();else ui.Focus();
  }else{
   if(Web(t.url)&&!t.failed)Navigate(t.url);else {viewport.Visible=false;ui.Focus();}
   Draw();
  }
  if(previousTab!=null&&previousTab!=t&&previousTab!=partner&&previousTab!=floating&&previousTab.view!=null)previousTab.view.Visible=false;
 }
 void CloseTab(Tab t){
  if(full)Fullscreen(false);
  if(t==partner||t==active)EndSplit();thumbnails.Remove(t.id);DropPlayer(t);int i=Core.next_tab(tabs.Count,tabs.IndexOf(active),tabs.IndexOf(t));
  if(Web(t.url)){state.closed.Insert(0,t.Link());state.closed=state.closed.Take(24).ToList();}
  tabs.Remove(t);t.iconGeneration++;if(t.view!=null){var old=t.view;t.view=null;old.Dispose();}
  if(t==active){active=null;if(i<0)New("");else SelectTab(tabs[i]);}
  Draw();Save();
 }
 void Home(){
  EndSplit();thumbnails.Remove(active.id);active.scrollX=active.scrollY=0;active.restoreAt="";DropPlayer(active);if(full)Fullscreen(false);if(active.view!=null)active.view.Dispose();active.meter="";active.released=active.cleanCandidate=false;active.keepUntil=DateTime.MinValue;ResetSignals(active);active.capture=false;active.sleeping=false;active.muted=false;active.view=null;active.url="";active.title="New tab";active.failed=false;active.loading=false;active.error="";active.media=false;active.bytes=0;active.blocked=0;
  SelectTab(active);Save();
 }
 void Navigate(string url){NavigateTab(active,url);}
 async void NavigateTab(Tab t,string url){
  Microsoft.Web.WebView2.WinForms.WebView2 initializing=t.view;
  try{
   DropPlayer(t);if(url==""){if(t==active)Home();return;}
   if(!Web(url))return;
   t.released=false;t.policy="";t.url=url;t.failed=false;t.loading=true;t.error="";t.title=new Uri(url).Host;
   if(t.view==null){
    t.owner=this;var v=new WebView2{DefaultBackgroundColor=Color.FromArgb(15,14,16)};initializing=t.view=v;v.Visible=t==active;
    viewport.Controls.Add(v);LayoutPage();v.KeyDown+=KeysDown;
    var opts=env.CreateCoreWebView2ControllerOptions();opts.IsInPrivateModeEnabled=priv;
    await v.EnsureCoreWebView2Async(env,opts);
    if(v.IsDisposed||ending||v!=t.view)return;
    Connect(t,v.CoreWebView2);if(t.muted)t.api.IsMuted=true;
    if(t.url==FeedHome){
     try{
      await v.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(WatchHome);
      if(v.IsDisposed||ending||v!=t.view)return;
      t.cleanCandidate=t.url==FeedHome;
     }catch(Exception e){Log(e.Message);t.cleanCandidate=false;}
    }
   }
   if(t.api!=null){t.api.Navigate(t.url);if(t==active)t.view.Focus();}
   Draw();Save();
  }catch(Exception e){if(tabs.Contains(t)&&!ending&&t.view==initializing&&t.view!=null)Failure(t,e.Message);}
 }
 void Failure(Tab t,string err){
  if(t==partner||t==active)EndSplit();DropPlayer(t);t.iconGeneration++;t.sleeping=t.media=t.capture=false;ResetSignals(t);t.failed=true;t.error=err;t.loading=false;
  if(t.view!=null){var old=t.view;t.view=null;old.Dispose();}if(full&&t==active)Fullscreen(false);Draw();Log(err);
 }
 void Notify(string msg){notice=msg;Draw();}
 bool drawQueued;
 int historySent=-1,bookmarksSent=-1;
 void Draw(){
  if(!ready||ending||active==null||drawQueued)return;
  drawQueued=true;
  BeginInvoke(new Action(()=>{if(drawQueued)RenderState();}));
 }
 void RenderState(bool layout=true){
  drawQueued=false;
  if(!ready||ending||active==null||IsDisposed)return;
  if(layout)LayoutPage();
  bool sendHistory=historySent!=state.historyVersion, sendBookmarks=bookmarksSent!=state.bookmarkVersion;
  var data=new{backups=BackupRows(),safe,dnsInfo,diagnostic=panel=="diagnose"?Diagnostics():null,sites=SiteRows(),helloStatus=panel=="passkeys"?helloStatus:null,alerts=panel=="alerts"?alerts.ToArray():null,split=partner==null?"":partner.id,folded=folded.ToArray(),residentMiB,overBudget,filterStatus,threatStatus,scanStatus,brave,checking=securityChecking,updateStatus,pip=floating==null?"":floating.id,maximized=WindowState==FormWindowState.Maximized,bindings=remappable.ToDictionary(k=>k,k=>Binding(k)),groups=state.groups.Select(pair=>new{name=pair.Key,count=pair.Value.Count}),kind="state",idx=tabs.IndexOf(active),priv,full,panel,notice,prefs=state.prefs,
   tabs=tabs.Select(t=>new{t.id,t.band,t.tint,t.url,t.title,t.loading,t.pinned,t.sleeping,t.media,t.muted,t.error,t.blocked,t.bytes,t.meter,t.capture,t.downloads,t.policy,t.released,zoom=t!=active||t.api==null?100:(int)Math.Round(t.view.ZoomFactor*100)}).ToArray(),
   history=sendHistory?state.history.Take(250):null,bookmarks=sendBookmarks?state.bookmarks:null,closed=state.closed,restore=restore.Count,recovery=pending.Select(w=>w.pages.Count).ToArray(),crashed=crashed&&!priv,
   downloads=TransferView()};
  ui.CoreWebView2.PostWebMessageAsJson(json.Serialize(data));notice="";
  historySent=state.historyVersion;bookmarksSent=state.bookmarkVersion;
 }
}
