using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Collections.Generic;
using Microsoft.Web.WebView2.Core;

partial class Browser {
 [StructLayout(LayoutKind.Sequential)]
 struct MemoryStatus {
  public uint length,load;
  public ulong total,available,pageFile,freePage,virtualSize,freeVirtual,extended;
 }
 [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);
 bool pressure;
 // Frequency decays. A repeatedly visited reference can outlive a just-opened one-off.
 static double Heat(Tab t,DateTime now){
  return t.heat*Math.Pow(.5,Math.Max(0,(now-t.visit).TotalSeconds)/90);
 }
 static double Priority(Tab t,DateTime now){
  return Heat(t,now)+1.5*Math.Pow(.5,Math.Max(0,(now-t.inactive).TotalSeconds)/35);
 }
 bool Protected(Tab t){
  if(t==active||t==partner||t==floating||t.view==null||t.loading||t.pinned||t.media||t.capture||t.downloads>0||t.sleeping||t.failed)return true;
  string list=state.Get("exclude","");
  if(list.Length==0)return false;
  Uri url;
  return Uri.TryCreate(t.url,UriKind.Absolute,out url)&&list.Split(',').Any(x=>string.Equals(x.Trim(),url.Host,StringComparison.OrdinalIgnoreCase));
 }
 async Task ManageIdle(){
  if(tabs.Count<2)return;
  await ReleaseCopies(DateTime.UtcNow);if(ending)return;
  bool automatic=state.On("ghost");
  bool adaptive=automatic&&state.On("adaptive");
  var now=DateTime.UtcNow;
  int loaded=tabs.Count(t=>t.view!=null);
  if(adaptive){
   var m=new MemoryStatus{length=(uint)Marshal.SizeOf(typeof(MemoryStatus))};
   if(GlobalMemoryStatusEx(ref m)){
    // Hysteresis prevents rapid policy changes when a game starts or exits.
    if(m.load>=85||m.available<1500UL*1048576)pressure=true;
    else if(m.load<=77&&m.available>2300UL*1048576)pressure=false;
   }
  }
  bool crowded=adaptive&&(pressure||loaded>=6);
  int warm=pressure?1:2;
  int grace=pressure?8:loaded>=20?10:loaded>=10?14:22;
  var candidates=tabs.Where(t=>!Protected(t)).OrderByDescending(t=>Priority(t,now)).ToList();
  int jobs=0;
  bool changed=false;
  // Bound how many renderers are probed on one tick. Oldest cold tabs go first.
  for(int i=candidates.Count-1;i>=0&&!ending;i--){
   Tab t=candidates[i];
   if(Protected(t)||t.suspending||!tabs.Contains(t))continue;
   bool cold=overBudget||crowded&&i>=warm;
   if(now<t.checkedAt)continue;
   string label=crowded?(cold?"Idle":"Warm"):"";
   if(label!=t.policy){t.policy=label;changed=true;}
   if(jobs<(crowded&&loaded>=20?4:2)&&await TrySleep(t,false,overBudget?5:cold?grace:0))jobs++;
  }
  if(changed&&(panel=="performance"||panel=="tabs"||panel=="modes"))Draw();
 }
 async Task Suspend(Tab t,bool manual){await TrySleep(t,manual,0);}
 async Task<bool> TrySleep(Tab t,bool manual,int grace){
  if(Protected(t)||t.suspending||t.api==null){if(manual)Notify("Protected or already asleep");return false;}
  uint minutes;
  if(!uint.TryParse(state.Get("minutes","10"),out minutes))minutes=10;
  if(!state.On("ghost"))minutes=0;
  uint age=(uint)Math.Max(0,(DateTime.UtcNow-t.inactive).TotalSeconds);
  bool early=grace>0&&age>=grace;
  if(Core.should_sleep(0,age,minutes,state.Get("game","off")=="on"?1:0,manual||early?1:0)==0)return false;
  CoreWebView2 c=t.api;
  var inactive=t.inactive;var generation=t.navigationId;
  t.suspending=true;
  try{
   // A page may be muted, editing text, or have a selected file. If uncertain, keep it live.
   string busy=await c.ExecuteScriptAsync(@"(()=>{
    function inspect(doc){
     if(doc.querySelector('input:focus,textarea:focus,[contenteditable=true]:focus,[contenteditable=true]:not(:empty)'))return true;
     for(const m of doc.querySelectorAll('audio,video'))if(!m.paused||m.srcObject)return true;
     for(const field of doc.querySelectorAll('input,textarea,select')){
      if(field.tagName==='SELECT'){if(Array.from(field.options).some(o=>o.selected!==o.defaultSelected&&(o.defaultSelected||field.multiple||field.selectedIndex>0)))return true}
      else if(field.type!=='hidden'&&(field.value!==field.defaultValue||field.checked!==field.defaultChecked||field.files?.length))return true;
     }
     for(const frame of doc.querySelectorAll('iframe,frame')){
      if(frame.contentDocument){if(inspect(frame.contentDocument))return true}
      else if(/(microphone|camera|display-capture|autoplay)/i.test(frame.allow||''))return true;
     }
     return false;
    }
    return inspect(document);
   })()");
   if(ending||t.api!=c||t.inactive!=inactive||generation!=t.navigationId||Protected(t)||c.IsDocumentPlayingAudio||(!manual&&(DateTime.UtcNow-t.inactive).TotalSeconds<age))return true;
   if(busy!="false"){
    t.policy="Busy";t.checkedAt=DateTime.UtcNow.AddSeconds(35);
    if(manual)Notify("Page is busy");
    return true;
   }
   bool slept=await c.TrySuspendAsync();
   if(ending||t.api!=c)return true;
   if(t.inactive!=inactive||generation!=t.navigationId||Protected(t)||c.IsDocumentPlayingAudio){
    if(slept)c.Resume();
   }else if(slept){t.sleeping=true;t.policy="Asleep";Draw();}
   else t.checkedAt=DateTime.UtcNow.AddSeconds(30);
  }catch(Exception e){t.checkedAt=DateTime.UtcNow.AddSeconds(30);Log(e.Message);}
  finally{t.suspending=false;}
  return true;
 }
}
