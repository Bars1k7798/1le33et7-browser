using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using Microsoft.Web.WebView2.Core;
class Transfer {
 public string id=Guid.NewGuid().ToString("N"),path="",status="Downloading",site="",stamp=DateTime.UtcNow.ToString("o");
 public long bytes,total;
 public string verdict="";
 [ScriptIgnore] public bool scanning;
 [ScriptIgnore] public CoreWebView2DownloadOperation live;
 [ScriptIgnore] public DateTime last=DateTime.UtcNow;
 [ScriptIgnore] public double rate;
 [ScriptIgnore] public bool counted;
 public object View(){
  return new{finished=live==null&&!scanning,verdict,id,name=Path.GetFileName(path),status,site,stamp,bytes,total,speed=status=="Downloading"?(long)rate:0,
   eta=rate>0&&total>bytes?(int)Math.Min(864000,Math.Ceiling((total-bytes)/rate)):-1,resume=live!=null&&(status=="Paused"||live.CanResume)};
 }
}
partial class Browser {
 static readonly HashSet<string> dangerous=new HashSet<string>(StringComparer.OrdinalIgnoreCase){
  ".exe",".com",".bat",".cmd",".ps1",".psm1",".scr",".msi",".msp",".msix",".msixbundle",".appx",".appinstaller",".jar",".reg",".lnk",".url",".hta",".vbs",".vbe",".vb",".js",".jse",".wsf",".wsh",".dll",".sys",".iso",".img",".vhd",".cpl",".pif",".scf",".chm",".sct",".docm",".xlsm",".pptm",".xll",".gadget",".application",".msc",".inf",".desktop",".py",".sh",".psd1",".diagcab",".svg",".html",".htm",".zip",".7z",".rar"};
 static bool Risky(string name){
  name=name.TrimEnd(' ','.');
  return dangerous.Contains(Path.GetExtension(name))||name.Any(c=>char.GetUnicodeCategory(c)==System.Globalization.UnicodeCategory.Format);
 }
 static string DisplayName(string s){return new string(s.Where(c=>!Char.IsControl(c)&&char.GetUnicodeCategory(c)!=System.Globalization.UnicodeCategory.Format).ToArray());}
 void Receive(Tab t,CoreWebView2DownloadStartingEventArgs e){
  var d=e.DownloadOperation;var defer=e.GetDeferral();
  BeginInvoke(new Action(()=>{
   try{
    e.Cancel=true;
    var name=Path.GetFileName(e.ResultFilePath);
    string domain=Web(d.Uri)?new Uri(d.Uri).IdnHost:Web(t.url)?new Uri(t.url).IdnHost:"Unknown source";
    using(var dialog=new SaveFileDialog{FileName=DisplayName(name),Title="Save download from "+domain,OverwritePrompt=true,RestoreDirectory=true}){
     string dir=state.Get("downloadDir","");
     if(LocalFolder(dir))dialog.InitialDirectory=dir;
     if(dialog.ShowDialog(this)!=DialogResult.OK)return;
     string save=dialog.FileName;
     if((Risky(name)||Risky(save))&&MessageBox.Show(this,domain+" is offering a file that can contain executable code.\n\n"+DisplayName(Path.GetFileName(save))+"\n\nSave only if you trust the source. Save this file?","Check this download",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
     bool scan=HasScanner();
     if(!scan&&MessageBox.Show(this,"ClamAV is unavailable. Save this file without a local scan?","Unscanned download",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
     string staged=scan?Path.Combine(Path.GetDirectoryName(save),"leet-"+Guid.NewGuid().ToString("N")+".partial"):null;
     e.ResultFilePath=staged??save;e.Handled=true;e.Cancel=false;
     Track(t,d,save,domain,staged,File.Exists(save));Panel("downloads");
    }
   }catch(Exception ex){e.Cancel=true;Notify(ex.Message);}finally{defer.Complete();}
  }));
 }
 void Track(Tab t,CoreWebView2DownloadOperation d,string save,string domain,string staged,bool replace){
  bool finished=false;
  var item=new Transfer{live=d,path=save,site=domain};
  state.transfers.Insert(0,item);
  while(state.transfers.Count>200){var old=state.transfers.LastOrDefault(x=>x.live==null&&!x.scanning);if(old==null)break;state.transfers.Remove(old);}
  Action<bool> refresh=force=>{
   if(finished)return;
   var elapsed=(DateTime.UtcNow-item.last).TotalSeconds;
   if(!force&&elapsed<0.45)return;
   long bytes=d.BytesReceived;
   if(elapsed>.1)item.rate=(Math.Max(0,bytes-item.bytes)/elapsed+(item.rate>0?item.rate*2:0))/(item.rate>0?3:1);
   item.last=DateTime.UtcNow;item.bytes=bytes;item.total=d.TotalBytesToReceive.HasValue?(long)d.TotalBytesToReceive.Value:-1;
   bool activeDownload=d.State==CoreWebView2DownloadState.InProgress;
   item.status=activeDownload?(d.InterruptReason==CoreWebView2DownloadInterruptReason.UserPaused?"Paused":"Downloading"):
    d.State==CoreWebView2DownloadState.Completed?"Completed":d.InterruptReason==CoreWebView2DownloadInterruptReason.UserCanceled?"Cancelled":"Interrupted";
   if(activeDownload!=item.counted){t.downloads+=activeDownload?1:-1;item.counted=activeDownload;}
   if(!activeDownload&&!d.CanResume)item.live=null;
   if(item.status=="Completed"){
    finished=true;
    if(staged!=null){item.verdict="Pending · "+Path.GetFileName(staged);FinishScan(item,staged,replace);}
    else item.verdict="Unscanned · ClamAV unavailable";
   }
   foreach(var w in windows.Where(w=>!w.ending&&w.state==state)){
    if(force)w.Save();if(w.panel=="downloads"||force)w.Draw();
   }
  };
  d.BytesReceivedChanged+=(s,e)=>refresh(false);
  d.StateChanged+=(s,e)=>refresh(true);
  refresh(true);
 }
 object TransferView(){return panel=="downloads"?state.transfers.Select(d=>d.View()).ToArray():null;}
 void TransferAction(string action,string id){
  if(action=="pauseAll"||action=="resumeAll"){foreach(var x in state.transfers.Where(y=>y.live!=null).ToArray()){try{if(action=="pauseAll"&&x.status=="Downloading"){x.live.Pause();x.status="Paused";}else if(action=="resumeAll"&&x.status=="Paused"){x.live.Resume();x.status="Downloading";x.last=DateTime.UtcNow;}}catch(Exception ex){Notify(ex.Message);}}Save();Draw();return;}
  if(action=="clearTransfers")state.transfers.RemoveAll(x=>x.live==null&&!x.scanning);
  else{
   var item=state.transfers.FirstOrDefault(x=>x.id==id);if(item==null||item.scanning)return;
   var d=item.live;
   if(action=="forgetFile"&&d==null)state.transfers.Remove(item);
   if(action=="showfile"){
    if(item.status!="Completed")return;
    string dir=Path.GetDirectoryName(item.path);
    if(!LocalFolder(dir)||!File.Exists(item.path)||item.path.Contains("\"")){Notify("File has moved or is unavailable.");return;}
    Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),"/select,\""+item.path+"\""){UseShellExecute=false});
   }else if(d!=null){
    if(action=="pause"&&item.status=="Downloading"){d.Pause();item.status="Paused";}
    if(action=="resume"&&(item.status=="Paused"||d.CanResume)){d.Resume();item.status="Downloading";item.last=DateTime.UtcNow;}
    if(action=="cancel")d.Cancel();
   }
  }
  Save();foreach(var w in windows.Where(w=>w.state==state))w.Draw();
 }
}
