using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Text;
partial class Browser{
 static bool safe;
 static string BootMarker {get{return Path.Combine(root,"startup.pending");}}
 static State SafeDefaults(){
  var clean=new State();
  clean.prefs["layout"]="classic";
  foreach(string key in new[]{"night","previews","motion","autoUpdates","alerts","advanced","adaptive"})clean.prefs[key]="off";
  return clean;
 }
 void ReadSavedPages(){
  if(!safe||!File.Exists(file)){Notify("No saved session found.");return;}
  var saved=json.Deserialize<State>(File.ReadAllText(file));
  var urls=saved.session.Where(x=>x!=null&&Web(x.url)).Select(x=>x.url).Distinct().Take(100).ToList();
  foreach(string url in urls)if(!tabs.Any(t=>t.url==url))tabs.Add(new Tab{url=url,title=Domain(url),owner=this});
  Panel("tabs");Notify("Saved links are unloaded. Select one to visit it privately.");
 }
 object Diagnostics(){
  var t=active;var host=Domain(t.url);
  return new{host,issue=t.failed?t.error:t.lastError,compat=host!=""&&t.compatibilityHost==host,
   shield=Rule(t,"shield"),night=Rule(t,"night"),runtime=env.BrowserVersionString,
   online=NetworkInterface.GetIsNetworkAvailable(),threat=Threat(host),t.blocked};
 }
 void Compatibility(Tab t){
  if(t==null||t.api==null||!Web(t.url)){Notify("Open a website first.");return;}
  if(!test&&MessageBox.Show(this,"Reload this tab? Unsaved edits may be lost. The temporary test changes only ad filtering and dark mode for this tab.","Site troubleshooting",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
  t.compatibilityHost=t.compatibilityHost==""?Domain(t.url):"";
  Filters(t);SetNight(t);t.api.Reload();Draw();
 }

 string dnsInfo="Checking active Windows resolvers…";
 static string DnsShell {get{return Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe");}}
 static string DnsArgs(string script){
  return "-NoLogo -NoProfile -NonInteractive -Command \""+script+"\"";
 }
 // Report resolver configuration, never infer encryption of an individual request.
 const string QueryDns=@"$ErrorActionPreference='Stop'
$registered=Get-DnsClientDohServerAddress
$active=@(Get-NetAdapter | Where-Object Status -eq Up | ForEach-Object { $_.InterfaceIndex })
$addresses=Get-DnsClientServerAddress | Where-Object { $active -contains $_.InterfaceIndex } | ForEach-Object { $_.ServerAddresses } | Sort-Object -Unique
foreach($ip in $addresses){
 $item=$registered | Where-Object ServerAddress -eq $ip | Select-Object -First 1
 $mode=if(!$item){'No registered DoH template'}elseif(!$item.AutoUpgrade){'DoH template available'}elseif($item.AllowFallbackToUdp){'Auto-upgrade with plaintext fallback'}else{'Auto-upgrade without plaintext fallback'}
 Write-Output ($ip+' - '+$mode)
}";
 async Task InspectDns(){
  dnsInfo="Checking Windows DNS…";Draw();
  try{
   dnsInfo=await Task.Run(()=>{
    using(var p=Process.Start(new ProcessStartInfo(DnsShell,DnsArgs(QueryDns)){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true})){
     var output=p.StandardOutput.ReadToEndAsync();
     if(!p.WaitForExit(15000)){p.Kill();throw new TimeoutException();}
     if(p.ExitCode!=0||!output.Wait(2000)||output.Result.Trim()=="")throw new IOException();
     return output.Result.Trim();
    }
   });
  }catch{dnsInfo="Resolver details unavailable. Check Windows network settings.";}
  Draw();
 }
 // Keep the existing DNS addresses and templates. Only registered, active resolvers qualify.
 async Task EnableDoh(){
  if(test||priv||safe)return;
  if(MessageBox.Show(this,"Enable DNS over HTTPS for the current Windows resolvers with registered HTTPS templates? This affects other apps and may interrupt connectivity. Addresses stay unchanged. Unsupported resolvers stay unchanged. Requires Windows administrator approval.","Windows DNS encryption",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
  var script=QueryDns.Substring(0,QueryDns.IndexOf("foreach($ip",StringComparison.Ordinal))+@"
$changed=0
foreach($ip in $addresses){
 $entry=$registered | Where-Object ServerAddress -eq $ip | Select-Object -First 1
 if($entry -and $entry.DohTemplate -like 'https://*' -and (!$entry.AutoUpgrade -or $entry.AllowFallbackToUdp)){
  Set-DnsClientDohServerAddress -ServerAddress $ip -DohTemplate $entry.DohTemplate -AutoUpgrade $true -AllowFallbackToUdp $false -ErrorAction Stop
  $changed++
 }
}
if(!$changed){exit 2}";
  using(var p=Process.Start(new ProcessStartInfo(DnsShell,DnsArgs(script)){UseShellExecute=true,Verb="runas"})){
   await Task.Run(()=>p.WaitForExit());
   if(ending)return;
   Notify(p.ExitCode==0?"Windows DNS settings updated":p.ExitCode==2?"No eligible change. See Windows settings.":"DNS update incomplete. Verify settings.");
  }
  await InspectDns();
 }

 static Browser sourceWindow;
 static Tab movingTab;
 static DateTime dragStart;
 void BeginTabDrag(string id){
  movingTab=tabs.FirstOrDefault(x=>x.id==id);sourceWindow=this;dragStart=DateTime.UtcNow;
 }
 async void EndTabDrag(string id){
  var when=dragStart;
  await Task.Delay(250);
  if(sourceWindow==this&&movingTab!=null&&movingTab.id==id&&dragStart==when){sourceWindow=null;movingTab=null;}
 }
 void ReceiveTab(string id,string before){
  var src=sourceWindow;var t=movingTab;
  if(t==null||src==null||src==this||id!=t.id||DateTime.UtcNow-dragStart>TimeSpan.FromSeconds(45))return;
  sourceWindow=null;movingTab=null;
  src.TransferTab(t,this,before);
 }
 async void DetachTab(Tab t){
  var target=new Browser(priv);target.Show();
  for(int n=0;n<150&&!target.ending&&(!target.ready||target.active==null);n++)await Task.Delay(80);
  if(!ending&&!target.ending&&target.ready&&tabs.Contains(t))try{TransferTab(t,target,"");}catch(Exception e){Notify(e.Message);}
 }
 void TransferTab(Tab t,Browser target,string before){
  if(target==this||target.ending||ending||!target.ready||!tabs.Contains(t))return;
  if(priv!=target.priv||env!=target.env){Notify("Tabs stay within the same privacy mode.");return;}
  if(t==floating||t.capture||t.downloads!=0||t.suspending||t.loading||t.transitioning||full||target.full){Notify("Finish loading, capture, downloads or PiP before moving this tab.");return;}
  int slot=target.tabs.FindIndex(x=>x.id==before);if(slot<0)slot=target.tabs.Count;
  int pinned=target.tabs.Count(x=>x.pinned);slot=t.pinned?Math.Min(slot,pinned):Math.Max(slot,pinned);
  if(t==partner||t==active)EndSplit();
  if(t.view!=null){
   try{t.view.Visible=false;target.viewport.Controls.Add(t.view);}
   catch{viewport.Controls.Add(t.view);t.view.Visible=t==active;throw;}
   t.view.KeyDown-=KeysDown;t.view.KeyDown+=target.KeysDown;
  }
  t.owner=target;int old=tabs.IndexOf(t);tabs.Remove(t);thumbnails.Remove(t.id);
  if(t==active){active=null;if(tabs.Count==0)New("");else SelectTab(tabs[Math.Min(old,tabs.Count-1)]);}
  target.tabs.Insert(slot,t);
  var blank=target.active;
  target.SelectTab(t);
  if(blank!=null&&target.tabs.Count==2&&blank.view==null&&blank.url==""&&!blank.pinned)target.tabs.Remove(blank);
  if(t.api!=null){target.lastProfile=t.api.Profile;target.Filters(t);target.UpdateMeter(t);target.PrepareThumb(t);}
  target.Activate();target.Draw();target.Save();Draw();Save();
 }
}
