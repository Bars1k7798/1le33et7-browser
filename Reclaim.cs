using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;

partial class Browser {
 // A reload can change recommendations. Only allow untouched copies of the
 // exact landing page. Never match by page title, URL prefix or host alone.
 const string FeedHome="https://www.youtube.com/";
 const string WatchCopy=@"(()=>{
  if(window!==window.top||location.href!=='FEED_HOME')return;
  let untouched=true;
  const events=['pointerdown','keydown','touchstart','input','change','paste','drop','submit','wheel','contextmenu','pagehide','popstate','hashchange'];
  function mark(e){
   if(!e.isTrusted)return;
   untouched=false;
   for(const name of events)removeEventListener(name,mark,true);
   removeEventListener('scroll',scrolled,true);
  }
  function scrolled(e){if(e.target===document&&(scrollX||scrollY))mark(e)}
  for(const name of events)addEventListener(name,mark,{capture:true,passive:true});
  addEventListener('scroll',scrolled,{capture:true,passive:true});
  Object.defineProperty(window,'__leetCleanHome',{get:()=>untouched});
 })()";
 const string CheckCopy=@"(()=>{
  if(window.__leetCleanHome!==true||location.href!=='FEED_HOME'||document.readyState!=='complete'||!document.hidden||!navigator.onLine)return 'state';
  if(scrollX||scrollY||document.fullscreenElement||document.pictureInPictureElement||window.getSelection()?.toString().length)return 'position';
  if(document.activeElement?.matches('input,textarea,select,iframe,[contenteditable=true]'))return 'focus';
  if(document.querySelector('[contenteditable=true]:not(:empty),iframe[allow*=camera],iframe[allow*=microphone],iframe[allow*=display-capture]'))return 'editor';
  for(const media of document.querySelectorAll('audio,video'))
   if(!media.paused||media.srcObject||media.mediaKeys||media.currentTime>0)return 'media';
  for(const field of document.querySelectorAll('input,textarea,select')){
   if(field.files?.length)return 'file';
   if(['hidden','button','reset','submit','image','range','color'].includes(field.type))continue;
   if(['checkbox','radio'].includes(field.type)){
    if(field.checked!==field.defaultChecked)return 'check';
   }else if(field.tagName==='SELECT'){
    if(Array.from(field.options).some(o=>o.selected!==o.defaultSelected&&(o.defaultSelected||field.multiple||field.selectedIndex>0)))return 'selection';
   }else if(field.value!==field.defaultValue||
    (field.value&&['text','email','search','password','url','tel','textarea'].includes(field.type)))return 'field-'+field.type;
  }
  return 'clean';
 })()";
 static readonly string WatchHome=WatchCopy.Replace("FEED_HOME",FeedHome);
 static readonly string CheckHome=CheckCopy.Replace("FEED_HOME",FeedHome);
 bool ReleaseOn {get{return state.On("ghost")&&state.On("adaptive")&&state.On("copies");}}
 bool CanRelease(Tab t,CoreWebView2 api,DateTime inactive){
  return !ending&&ReleaseOn&&tabs.Contains(t)&&t.inactive==inactive&&t.api==api&&api!=null&&
   t.url==FeedHome&&t.cleanCandidate&&!Protected(t)&&!t.muted&&!t.view.Visible&&
   !api.CanGoBack&&!api.CanGoForward&&!api.IsDocumentPlayingAudio&&!api.IsSuspended&&
   !api.ContainsFullScreenElement&&api.Source==FeedHome&&Math.Abs(t.view.ZoomFactor-1)<.001;
 }
 async Task ReleaseCopies(DateTime now){
  if(!ReleaseOn||tabs.Count<3)return;
  var copies=tabs.Where(t=>t.url==FeedHome&&t.view!=null)
   .OrderByDescending(t=>t==active).ThenByDescending(t=>t.inactive).ToList();
  if(copies.Count<=2)return;
  int probes=0;
  foreach(Tab t in copies.Skip(2).Reverse()){
   if(ending||probes>=2)return;
   if(t.suspending||t.inactive.AddSeconds(10)>now||t.keepUntil>now||!t.cleanCandidate||Protected(t))continue;
   DateTime inactive=t.inactive;
   var c=t.api;
   if(!CanRelease(t,c,inactive))continue;
   t.suspending=true;probes++;
   try{
    string result=await c.ExecuteScriptAsync(CheckHome);
    if(!CanRelease(t,c,inactive))continue;
    if(result!="\"clean\""){
     t.keepUntil=now.AddSeconds(45);
     if(test)Log("Retained copy "+result);
     continue;
    }
    // A selection, close, navigation or preference change can race the JS check.
    if(tabs.Count(x=>x!=t&&x.url==FeedHome&&x.view!=null&&!x.failed)<2)continue;
    var view=t.view;
    t.view=null;t.released=true;t.cleanCandidate=false;t.meter="";
    ResetSignals(t);t.policy="Reload on selection";
    if(overTab==t){overTab=null;pop.Hide();}
    view.Dispose();Draw();
   }catch(Exception e){t.keepUntil=now.AddSeconds(45);Log(e.Message);}
   finally{t.suspending=false;}
  }
 }
}
