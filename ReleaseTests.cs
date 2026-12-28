using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
partial class Browser{
 async Task Test17(){
  var original=root;
  try{
   root=Path.Combine(original,"Corruption-"+Guid.NewGuid().ToString("N"));
   var sample=new State();sample.bookmarks.Add(new Link{url="https://example.org/",name="Example"});
   sample.session.Add(new Link{url="https://example.org/"});sample.history.Add(new Link{url="https://history.invalid/"});
   for(int i=0;i<7;i++){sample.prefs["sample"]=i.ToString();StoreCopy(sample);await Task.Delay(20);}
   var files=Copies();Check(files.Length==5,"five snapshots retained");
   File.WriteAllText(files[0],"corrupt snapshot");File.WriteAllText(file,"{");
   var recovered=LoadProfile();
   Check(recovered.prefs["sample"]=="5"&&recovered.bookmarks.Count==1&&recovered.session.Count==1&&recovered.history.Count==0,"corruption fallback and history exclusion");
   Check(Directory.GetFiles(root,"*.broken").Length==1,"original damaged profile preserved");
  }finally{root=original;backupNotice="";}
  New("");await Task.Delay(300);
  foreach(string layout in new[]{"classic","original"}){
   state.prefs["layout"]=layout;state.prefs["large"]=state.prefs["contrast"]="on";Panel("access");await Task.Delay(350);
   Check(await ui.ExecuteScriptAsync("document.querySelectorAll('#strip [role=tab][aria-selected=true]').length===1 && document.querySelectorAll('#drawer [role=switch]').length===3 && document.body.classList.contains('large') && document.querySelector('#toast').role==='status'")== "true","accessibility "+layout);
  }
  var last=active;
  await ui.ExecuteScriptAsync("document.querySelector('.current [role=tab]').dispatchEvent(new KeyboardEvent('keydown',{key:'Home',bubbles:true}))");
  await Task.Delay(350);Check(active==tabs[0]&&active!=last,"keyboard tab selection");
  Panel("backups");await Task.Delay(300);Check(await ui.ExecuteScriptAsync("!!document.querySelector('[data-a=backup]')")=="true","backup controls");
  state.prefs.Remove("large");state.prefs.Remove("contrast");Panel("");
  var port=ushort.Parse(File.ReadAllText(Path.Combine(app,"compat.flag")));
  New("http://127.0.0.1:"+port+"/");
  string result="";for(int i=0;i<80;i++){
   await Task.Delay(150);
   if(active.api==null||active.loading)continue;
   result=await active.api.ExecuteScriptAsync("window.upload==='upload-ok'&&window.session==='session-ok'&&document.querySelector('video')?.currentTime>0.1");
   if(result=="true")break;
  }
  Check(result=="true","multipart upload, local session cookie redirect and WebM playback");
  foreach(string site in new[]{"https://www.barclays.co.uk/","https://www.google.com/","https://accounts.google.com/","https://www.youtube.com/","https://open.spotify.com/"}){
   New(site);var page=active;
   for(int i=0;i<80&&(page.api==null||page.loading);i++)await Task.Delay(150);
   await Task.Delay(750);
   if(page.api==null){Log("Unavailable "+Domain(site));continue;}
   string summary=await page.api.ExecuteScriptAsync("[location.hostname,document.readyState,document.body?.innerText.length,document.querySelectorAll('input,button,a').length,document.title.slice(0,55)]");
   Log("Public "+Domain(site)+" "+page.lastError+" "+summary);
  }
 }
}
