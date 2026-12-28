using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
partial class Browser{
 async void QuickTests(){try{await FeatureTests();Log("PASS");}catch(Exception e){Log(e.ToString());}finally{Close();}}
 async Task FeatureTests(){
  if(!test)return;
  state.prefs["game"]="off";state.prefs["motion"]="on";
  Panel("");New("https://example.com/");
  for(int j=0;j<90&&(active.loading||active.api==null);j++)await Task.Delay(130);
  var left=active;await Task.Delay(850);
  var bytes=await Shot(false);var whole=await Shot(true);
  Check(bytes.Length>1200&&whole.Length>1200&&bytes[0]==137&&whole[0]==137,"visible and full PNGs");
  New("https://example.org/");
  for(int j=0;j<90&&(active.loading||active.api==null);j++)await Task.Delay(130);
  var right=active;await Task.Delay(300);
  Log("Preview cache "+thumbnails.Count);
  Check(thumbnails.ContainsKey(left.id),"last viewed preview");
  left.inactive=DateTime.UtcNow.AddSeconds(-10);TrimBackground();Check(left.low&&!right.low,"hidden tab reduced memory target");
  Split(left);await Task.Delay(300);
  Check(!left.low,"split view restores memory target");
  Check(partner==left&&left.view.Visible&&right.view.Visible&&left.view.Left>right.view.Width&&Protected(left),"split, protected and visible");
  SelectTab(left);await Task.Delay(220);Check(partner==right&&right.view.Visible&&left.view.Visible,"swap split sides");EndSplit();
  Group(left,"Study","#567bda");Group(right,"Study","#567bda");await Task.Delay(300);
  await ui.ExecuteScriptAsync("document.querySelector('.band').click()");await Task.Delay(250);
  Check(folded.Contains("Study")&&await ui.ExecuteScriptAsync("!!document.querySelector('.tab[hidden]')")=="true","group folding");
  folded.Clear();Draw();await Task.Delay(220);
  await ui.ExecuteScriptAsync("document.querySelector('#address').value='example';suggest()");
  await Task.Delay(150);
  Check(!occluded.IsEmpty&&await ui.ExecuteScriptAsync("results.some(r=>r.kind==='Open tab')")=="true","address suggestions");
  await ui.ExecuteScriptAsync("clearFloat()");
  Panel("preferences");await Task.Delay(300);
  Check(!viewport.Visible&&await ui.ExecuteScriptAsync("document.querySelectorAll('.prefPage [data-a=page]').length")=="8","full settings");
  using(var f=File.Create(Path.Combine(app,"test-prefs.jpg")))await ui.CoreWebView2.CapturePreviewAsync(Microsoft.Web.WebView2.Core.CoreWebView2CapturePreviewImageFormat.Jpeg,f);
  await ui.ExecuteScriptAsync("action('page','7');action('visibility','translate');arrange('translate','star')");
  await Task.Delay(350);
  Check(state.Get("tool_translate","")=="on"&&state.Get("toolOrder","").StartsWith("translate,"),"toolbar changes");
  foreach(string key in new[]{"split","groups","translate","capture"}){Panel(key);await Task.Delay(140);Check(await ui.ExecuteScriptAsync("document.querySelector('#drawer').innerText.length>12")=="true",key+" tools");}
  Panel("");state.prefs["ram"]="384";Budget();Check(residentMiB>0,"budget sample "+residentMiB);
  if(File.Exists(Path.Combine(app,"light.txt"))){
   hosts=ParseHosts(File.ReadAllText(Path.Combine(app,"light.txt")));
   state.prefs["advanced"]="on";state.prefs["shield"]="on";
   Filters(active);Check(active.allRequests&&Filtered("test."+hosts.First())&&!Filtered("example.org"),"HaGeZi "+hosts.Count+" domains");
   state.prefs["advanced"]="off";Filters(active);
  }
  Check(active.allRequests,"threat blocking remains active independently");
  if(File.Exists(Path.Combine(app,"translate-check"))){
   New("https://translate.google.com/translate?sl=auto&tl=ru&u=https%3A%2F%2Fexample.com%2F");
   for(int j=0;j<90&&(active.loading||active.api==null);j++)await Task.Delay(130);
   await Task.Delay(1800);
   Log("Translation "+active.title+" "+await active.api.ExecuteScriptAsync("document.body.innerText.slice(0,160)"));
  }
 }
}
