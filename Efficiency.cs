using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Net;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
partial class Browser{
 bool overBudget;
 long residentMiB;
 void Budget(){
  int limit;
  if(!int.TryParse(state.Get("ram","off"),out limit)||limit<256){overBudget=false;residentMiB=0;return;}
  long bytes=0;
  try{
   foreach(var id in env.GetProcessInfos().Select(p=>p.ProcessId).Concat(new[]{Process.GetCurrentProcess().Id}).Distinct())
    try{using(var p=Process.GetProcessById(id)){long m=Footprint.PrivateResident(p);bytes+=m>=0?m:p.WorkingSet64;}}catch{}
   residentMiB=bytes/1048576;
   overBudget=residentMiB>(overBudget?limit*.9:limit);
  }catch{overBudget=false;}
 }
 const string ListUrl="https://raw.githubusercontent.com/hagezi/dns-blocklists/main/wildcard/light.txt";
 static HashSet<string> hosts=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 static bool fetching;
 static string filterStatus="Not downloaded";
 static DateTime nextFetch;
 bool Enhanced {get{return state.On("shield")&&state.Get("advanced","off")=="on";}}
 static HashSet<string> ParseHosts(string data){
  var h=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  using(var reader=new StringReader(data)){
   string v;while((v=reader.ReadLine())!=null){
    if(!v.StartsWith("*."))continue;
    var name=v.Substring(2).Trim();
    if(name.Contains(".")&&name.Length<=253&&Uri.CheckHostName(name)==UriHostNameType.Dns)h.Add(name);
   }
  }
  if(h.Count<1000||h.Count>300000)throw new InvalidDataException("Invalid filter list.");
  return h;
 }
 static bool Filtered(string host){
  while(host.Contains(".")){if(hosts.Contains(host))return true;host=host.Substring(host.IndexOf('.')+1);}
  return false;
 }
 static string DownloadHosts(string url=ListUrl){
  var request=(HttpWebRequest)WebRequest.Create(url);request.Timeout=15000;request.ReadWriteTimeout=15000;request.AllowAutoRedirect=false;
  using(var response=(HttpWebResponse)request.GetResponse())
  using(var stream=response.GetResponseStream())using(var bytes=new MemoryStream()){
   byte[] buffer=new byte[32768];int n;
   while((n=stream.Read(buffer,0,buffer.Length))>0){if(bytes.Length+n>8000000)throw new InvalidDataException();bytes.Write(buffer,0,n);}
   return System.Text.Encoding.UTF8.GetString(bytes.ToArray());
  }
 }
 async Task RefreshRules(bool force){
  if(fetching||priv||(!force&&(!Enhanced||test||DateTime.UtcNow<nextFetch)))return;
  fetching=true;filterStatus="Checking…";Draw();
  try{
   string filePath=Path.Combine(root,"MultiLight.txt");
   if(hosts.Count==0&&File.Exists(filePath))try{hosts=await Task.Run(()=>ParseHosts(File.ReadAllText(filePath)));}catch{}
   if(force||hosts.Count==0||File.GetLastWriteTimeUtc(filePath)<DateTime.UtcNow.AddHours(-8)){
    hosts=await Task.Run(()=>{
     string body=DownloadHosts();var set=ParseHosts(body);
     File.WriteAllText(filePath+".new",body);
     if(File.Exists(filePath))File.Replace(filePath+".new",filePath,null);else File.Move(filePath+".new",filePath);return set;
    });
   }
   filterStatus=hosts.Count.ToString("N0")+" domains · "+File.GetLastWriteTime(filePath).ToString("g");
   nextFetch=File.GetLastWriteTimeUtc(filePath).AddHours(8);
  }catch{nextFetch=DateTime.UtcNow.AddHours(1);filterStatus="Update unavailable · "+hosts.Count+" cached domains";}
  finally{fetching=false;foreach(var w in windows.ToArray())w.Draw();}
 }
 void Filters(Tab t){
  t.shield=Rule(t,"shield");var c=t.api;if(c==null||t.allRequests)return;
  // Threat checks also apply when a site opts out of ad blocking.
  c.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All,CoreWebView2WebResourceRequestSourceKinds.All);
  t.allRequests=true;
 }
 void Translate(string lang){
  if(!new[]{"en","ru","el","de","fr","es","it","zh-CN","ja","tr","uk","pl","pt","ar"}.Contains(lang)||!Web(active.url))return;
  var u=new Uri(active.url);System.Net.IPAddress ip;
  if(priv||u.IsLoopback||u.IsFile||u.IsUnc||!u.Host.Contains(".")||u.Host.EndsWith(".local")||IPAddress.TryParse(u.Host,out ip)){Notify("Translation needs a public website in a normal window.");return;}
  string link=u.GetLeftPart(UriPartial.Path);
  if(MessageBox.Show(this,"Send this address to Google Translate? Only use public pages. Query parameters and fragments are removed.\n\n"+link,"Translate website",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
  New("https://translate.google.com/translate?sl=auto&tl="+lang+"&u="+Uri.EscapeDataString(link));
 }
}
