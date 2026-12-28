using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
partial class Browser {
 static readonly string[] remappable={"new","close","focus","undo","window","private","bookmarks","history","downloads","commands","find","star","reload"};
 static readonly string[] defaults={"T","W","L","Shift+T","N","Shift+N","B","H","J","K","F","D","R"};
 string Binding(string key){
  int i=Array.IndexOf(remappable,key);
  return state.Get("key"+key,defaults[i]);
 }
 void Rebind(string key,string chord){
  if(!remappable.Contains(key)||!System.Text.RegularExpressions.Regex.IsMatch(chord,"^(Shift[+])?[A-Z]$"))throw new Exception("Choose a letter with optional Shift");
  if(new[]{"C","X","V","A","Z","Y"}.Contains(chord))throw new Exception("Reserved editing shortcut");
  foreach(string other in remappable)if(other!=key&&Binding(other)==chord)state.prefs["key"+other]=Binding(key);
  state.prefs["key"+key]=chord;
  notice="Shortcut saved";
 }
 string WallpaperPath {get{return Path.Combine(root,test?"TestAppearance":"Appearance");}}
 void Wallpaper(){
  Directory.CreateDirectory(WallpaperPath);
  using(var pick=new OpenFileDialog{Filter="Wallpaper|*.png;*.jpg;*.jpeg;*.webp"}){
   if(pick.ShowDialog(this)!=DialogResult.OK)return;
   if(new FileInfo(pick.FileName).Length>16000000)throw new Exception("Choose an image under 16 MB");
   string name="wall"+Path.GetExtension(pick.FileName).ToLowerInvariant();
   if(!new[]{"wall.png","wall.jpg","wall.jpeg","wall.webp"}.Contains(name))return;
   File.Copy(pick.FileName,Path.Combine(WallpaperPath,name),true);
   state.prefs["wall"]=name+"?"+DateTime.UtcNow.Ticks;state.prefs["roses"]="on";
  }
 }
 bool privacyClosing;
 async void ClosingData(object sender,FormClosingEventArgs e){
  if(!test&&!e.Cancel&&windows.Count(w=>w.state==state)==1&&state.transfers.Any(x=>x.scanning)&&MessageBox.Show(this,"Scanning is still in progress. Closing may leave unfinished .partial files. Close anyway?","Downloads",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes){e.Cancel=true;return;}
  if(e.Cancel||privacyClosing||priv||test||state.Get("cookies","keep")!="clear on exit"||windows.Count(w=>!w.priv)>1)return;
  var site=tabs.FirstOrDefault(t=>t.api!=null);
  if(site==null&&lastProfile==null)return;
  e.Cancel=true;privacyClosing=true;
  try{
   var profile=site!=null?site.api.Profile:lastProfile;
   await profile.ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.Cookies);
  }catch(Exception ex){Report(ex);}
  BeginInvoke(new Action(Close));
 }
 CoreWebView2Profile lastProfile;
 // Windows exposes per-process engine counters. Sum workloads per physical engine, then report busiest.
 Dictionary<string,PerformanceCounter> counters=new Dictionary<string,PerformanceCounter>();
 bool sampling;
 string gpu="Sampling";
 async void SampleGpu(int[] ids){
  if(sampling)return;sampling=true;
  try{
   gpu=await Task.Run(()=>{
    var cat=new PerformanceCounterCategory("GPU Engine");
    var names=cat.GetInstanceNames().Where(n=>ids.Any(id=>n.StartsWith("pid_"+id+"_"))).ToArray();
    var sums=new Dictionary<string,double>();
    foreach(string n in names){
     if(!counters.ContainsKey(n)){var pc=new PerformanceCounter("GPU Engine","Utilization Percentage",n,true);pc.NextValue();counters[n]=pc;continue;}
     string key=n.Substring(n.IndexOf("_luid_",StringComparison.Ordinal)+1);
     if(!sums.ContainsKey(key))sums[key]=0;
     sums[key]+=counters[n].NextValue();
    }
    foreach(string n in counters.Keys.Except(names).ToArray()){counters[n].Dispose();counters.Remove(n);}
    return names.Length==0?"Unavailable":sums.Count==0?"Sampling":Math.Min(100,sums.Values.Max()).ToString("F1")+"%";
   });
  }catch{gpu="Unavailable";}finally{sampling=false;if(ending||panel!="performance")DisposeCounters();}
 }
 void DisposeCounters(){if(sampling)return;foreach(var pc in counters.Values)pc.Dispose();counters.Clear();}
}
