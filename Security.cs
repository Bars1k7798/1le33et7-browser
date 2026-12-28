using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Web.WebView2.Core;
partial class Browser{
 static string SecurityDir{get{return Path.Combine(root,"Security");}}
 static string ScannerDir{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"1le33et7Desktop","Security","ClamAV");}}
 static string TifPath{get{return Path.Combine(SecurityDir,"tif.txt");}}
 const string ThreatUrl="https://raw.githubusercontent.com/hagezi/dns-blocklists/main/wildcard/tif.mini.txt";
 static ThreatIndex threats=new ThreatIndex(0,0);
 static string threatStatus="No threat list loaded",scanStatus="Checking scanner";
 static DateTime nextThreat,nextVirus;
 static bool brave,securityChecking;
 [DllImport("LeetGuard.dll",ExactSpelling=true,CharSet=CharSet.Unicode,CallingConvention=CallingConvention.Cdecl)]
 [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory|DllImportSearchPath.System32)]
 static extern int leet_check(string u,int n,string s,int m,string k,int l,string a,int b);
 static int BraveCheck(string url,string source,string type,string method){
  try{return leet_check(url,url.Length,source,source.Length,type,type.Length,method,method.Length);}
  catch{brave=false;return -1;}
 }
 static bool Threat(string host){return threats.Matches(host);}
 static ThreatIndex ParseThreats(string text){
  using(var reader=new StringReader(text))return ThreatIndex.Read(reader,text.Length);
 }
 static void InitSecurity(){
  brave=BraveCheck("https://guard-test.invalid/track.js","https://example.org/","script","GET")==1;
  try{
   if(new FileInfo(TifPath).Length<=8000000){
    using(var stream=File.OpenText(TifPath))threats=ThreatIndex.Read(stream,checked((int)stream.BaseStream.Length));
    nextThreat=File.GetLastWriteTimeUtc(TifPath).AddHours(8);
    threatStatus=threats.Count.ToString("N0")+" domains · "+File.GetLastWriteTime(TifPath).ToString("g");
   }
  }catch{}
  scanStatus=HasScanner()?"Local scanner installed":"Unavailable · install ClamAV";
 }
 static bool HasScanner(){
  string db=Path.Combine(ScannerDir,"db");
  return File.Exists(Path.Combine(ScannerDir,"clamscan.exe"))&&new[]{"daily","main","bytecode"}.All(x=>File.Exists(Path.Combine(db,x+".cvd"))||File.Exists(Path.Combine(db,x+".cld")));
 }
 static readonly SemaphoreSlim scannerLock=new SemaphoreSlim(1);
 static async Task<int> RunScanner(string exe,string args){
  await scannerLock.WaitAsync();
  try{return await Task.Run(()=>{
   using(var p=Process.Start(new ProcessStartInfo(Path.Combine(ScannerDir,exe),args){WorkingDirectory=ScannerDir,UseShellExecute=false,CreateNoWindow=true})){
    if(!p.WaitForExit(240000)){p.Kill();return -1;}return p.ExitCode;
   }
  });}catch{return -1;}finally{scannerLock.Release();}
 }
 async void RefreshSecurity(bool force){
  if(test||priv||securityChecking)return;
  securityChecking=true;
  try{
   if(force||DateTime.UtcNow>=nextThreat){
    nextThreat=DateTime.UtcNow.AddHours(1);
    try{
     threats=await Task.Run(()=>{
      string data=DownloadHosts(ThreatUrl);var parsed=ParseThreats(data);
      Directory.CreateDirectory(SecurityDir);string tmp=TifPath+"."+Guid.NewGuid().ToString("N");
      File.WriteAllText(tmp,data);
      if(File.Exists(TifPath))File.Replace(tmp,TifPath,null);else File.Move(tmp,TifPath);
      return parsed;
     });
     nextThreat=DateTime.UtcNow.AddHours(8);threatStatus=threats.Count.ToString("N0")+" domains · "+DateTime.Now.ToString("g");
    }catch{threatStatus="Update unavailable · "+threats.Count+" cached domains";}
   }
   if(force||DateTime.UtcNow>=nextVirus){
    nextVirus=DateTime.UtcNow.AddHours(12);
    if(File.Exists(Path.Combine(ScannerDir,"freshclam.exe"))){
     string stamp=Path.Combine(ScannerDir,"last-check");
     if(force||!HasScanner()||File.GetLastWriteTimeUtc(stamp)<DateTime.UtcNow.AddHours(-12)){
      int code=await RunScanner("freshclam.exe","--config-file=freshclam.conf --quiet");
      if(code!=0||!HasScanner()){scanStatus=HasScanner()?"Update failed · using cached signatures":"Unavailable · signature update failed";return;}
      File.WriteAllText(stamp,"OK");
     }
     scanStatus="Local scanning · signatures checked "+File.GetLastWriteTime(stamp).ToString("g");
    }else scanStatus="Unavailable · install ClamAV";
   }
  }catch{scanStatus="Could not verify scanner status";}
  finally{securityChecking=false;foreach(var w in windows.ToArray())w.Draw();}
 }
 static async Task<string> ScanAndRelease(string staged,string target,bool replace){
  try{
   if(!HasScanner()||!File.Exists(staged))return "Scan unavailable";
   using(var locked=new FileStream(staged,FileMode.Open,FileAccess.Read,FileShare.Read)){
    if(locked.Length>256L*1024*1024)return "Over 256 MiB scan limit";
    int code=await RunScanner("clamscan.exe","--database=db --alert-exceeds-max=yes --alert-encrypted=yes --max-filesize=256M --max-scansize=512M --no-summary \""+staged+"\"");
    if(code==1)return "Threat or scan limit detected";
    if(code!=0)return "Scan unavailable";
   }
   if(replace&&File.Exists(target))File.Replace(staged,target,null);else File.Move(staged,target);
   return "Completed";
  }catch{return "Scan or save failed";}
 }
 async void FinishScan(Transfer item,string staged,bool replace){
  item.status="Scanning";item.scanning=true;
  item.status=await ScanAndRelease(staged,item.path,replace);
  item.scanning=false;
  item.verdict=item.status=="Completed"?"ClamAV · no threats detected":"Not released · "+Path.GetFileName(staged);
  foreach(var w in windows.Where(w=>!w.ending&&w.state==state).ToArray()){
   if(item.status!="Completed")w.Notify(item.status+" · file held as .partial");
   w.Save();w.Draw();
  }
 }
}
