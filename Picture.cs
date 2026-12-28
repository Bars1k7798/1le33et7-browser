using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Collections.Generic;
partial class Browser {
 Tab floating;
 Form player;
 bool moving,dismissing;
 Point homePoint;
 int flightNumber;
 bool MotionEnabled {get{return state.On("motion")&&state.Get("game","off")!="on"&&SystemInformation.IsMenuAnimationEnabled;}}
 const string Probe=@"(()=>{
 const list=Array.from(document.querySelectorAll('video')).filter(v=>v.readyState>=1&&v.videoWidth&&v.isConnected&&!v.disablePictureInPicture&&!v.matches('[popover]'));
 function score(v){let r=v.getBoundingClientRect();return Math.max(0,Math.min(innerWidth,r.right)-Math.max(0,r.left))*Math.max(0,Math.min(innerHeight,r.bottom)-Math.max(0,r.top))*(v.paused?1:10)}
 const selected=document.querySelectorAll('video')[INDEX];
 const v=list.includes(selected)?selected:list.sort((a,b)=>score(b)-score(a))[0];
 if(!v||!score(v)||!v.showPopover)return null;
 const r=v.getBoundingClientRect();
 const x=(Math.min(innerWidth,r.right)+Math.max(0,r.left))/2/innerWidth;
 const y=(Math.min(innerHeight,r.bottom)+Math.max(0,r.top))/2/innerHeight;
 if(v.mediaKeys)return null;
 const root=document.documentElement;
 const screen=document.createElement('canvas');
 screen.setAttribute('popover','manual');
 const ctx=screen.getContext('2d',{alpha:false});
 if(!ctx)return null;
 const before=new Map();
 function change(el,key,val){
   if(!before.has(el))before.set(el,new Map());
   const store=before.get(el);
   if(!store.has(key))store.set(key,[el.style.getPropertyValue(key),el.style.getPropertyPriority(key)]);
   if(el.style.getPropertyValue(key)!==val||el.style.getPropertyPriority(key)!=='important')el.style.setProperty(key,val,'important');
 }
 let live=false,observer,frame,clock,lastTime=-1,lastV=v,tracked,token,painted=0;
 const events=['wheel','contextmenu','click','pointerdown','mousedown','touchstart','keydown','keyup','dblclick'];
 function block(e){e.stopImmediatePropagation();if(e.cancelable)e.preventDefault()}
 function isolate(){
   change(root,'overflow','hidden');change(root,'background-color','black');
   if(document.body){change(document.body,'opacity','0');change(document.body,'pointer-events','none');change(document.body,'overflow','hidden')}
   for(const [key,value] of Object.entries({position:'fixed',inset:'0px',margin:'0px',padding:'0px',border:'none',width:'100vw',height:'100vh','max-width':'none','max-height':'none',background:'black',opacity:'1',transform:'none',display:'block',visibility:'visible','pointer-events':'auto','box-sizing':'border-box','z-index':'2147483647'}))screen.style.setProperty(key,value,'important');
 }
 const restore=()=>{
   live=false;detach();window.removeEventListener('resize',repaint);clearInterval(clock);observer?.disconnect();
   window.__leetFloat?.fold?.cancel();
   for(const e of events)window.removeEventListener(e,block,true);
   screen.remove();
   for(const [el,store] of before)for(const [k,[val,priority]] of store)if(val)el.style.setProperty(k,val,priority);else el.style.removeProperty(k);
   delete window.__leetFloat;
 };
 function detach(){
   cancelAnimationFrame(frame);
   if(!tracked)return;
   if(token!=null)tracked.cancelVideoFrameCallback?.(token);
   for(const name of ['seeked','loadeddata','resize','pause'])tracked.removeEventListener(name,repaint);
   tracked=null;token=null;
 }
 function repaint(){render(true)}
 function attach(video){
   detach();tracked=video;
   for(const name of ['seeked','loadeddata','resize','pause'])video.addEventListener(name,repaint);
   repaint();
   function step(){
    if(!live||video!==tracked)return;
    if(video.requestVideoFrameCallback)token=video.requestVideoFrameCallback(step);
    else frame=requestAnimationFrame(step);
    render(!!video.requestVideoFrameCallback);
   }
   if(video.requestVideoFrameCallback)token=video.requestVideoFrameCallback(step);
   else frame=requestAnimationFrame(step);
 }
 function render(force){
   if(!live)return;
   const video=window.__leetFloat?.v;
   if(!video||video.mediaKeys||!video.isConnected||video.readyState<2||!video.videoWidth)return;
   const w=Math.max(1,Math.round(innerWidth*devicePixelRatio)),h=Math.max(1,Math.round(innerHeight*devicePixelRatio));
   if(!force&&screen.width===w&&screen.height===h&&video===lastV&&video.currentTime===lastTime)return;
   if(screen.width!==w||screen.height!==h){screen.width=w;screen.height=h}
   const s=Math.min(w/video.videoWidth,h/video.videoHeight),dw=s*video.videoWidth,dh=s*video.videoHeight;
   if(dw<w-.5||dh<h-.5){ctx.fillStyle='black';ctx.fillRect(0,0,w,h)}
   ctx.drawImage(video,(w-dw)/2,(h-dh)/2,dw,dh);
   painted=performance.now();lastTime=video.currentTime;lastV=video;window.__leetFloat.frames++;
 }
 window.__leetFloat={v,screen,restore,frames:0,wasPlaying:!v.paused&&!v.ended,show:()=>{
   try{
    window.__leetFloat.fold?.cancel();
    root.appendChild(screen);isolate();screen.showPopover();
    for(const e of events)window.addEventListener(e,block,{capture:true,passive:false});
    observer=new MutationObserver(()=>{
     if(live){change(root,'overflow','hidden');change(document.body,'opacity','0');change(document.body,'pointer-events','none');change(document.body,'overflow','hidden')}
    });
    for(const el of [root,document.body])observer.observe(el,{attributes:true,attributeFilter:['style']});
    clock=setInterval(()=>{
     const f=window.__leetFloat;if(!live||!f)return;
     if(!screen.isConnected)root.appendChild(screen);
     if(!screen.matches(':popover-open'))screen.showPopover();
     if(!f.v.isConnected||f.v.ended||f.v.readyState===0||(f.v.paused&&!f.userPaused)){
      const other=Array.from(document.querySelectorAll('video')).find(z=>z!==f.v&&!z.paused&&z.videoWidth&&!z.mediaKeys&&!z.disablePictureInPicture);
      if(other){f.v=other;attach(other)}
     }
     // A hidden source on some sites stops issuing compositor callbacks.
     if(!f.v.paused&&performance.now()-painted>650)render(false);
    },350);
    live=true;window.addEventListener('resize',repaint);attach(v);return true;
   }catch(e){restore();return false}
 }};
 return [x,y,v.videoWidth/v.videoHeight];
 })()";
 const string ResetVideo="window.__leetFloat?.restore()";
 Form PlayerForm(Tab t,int width,int height){
  var f=new Form{Icon=this.Icon,Text="1le33et7  /  "+new Uri(t.url).Host,FormBorderStyle=FormBorderStyle.None,TopMost=true,ShowInTaskbar=true,StartPosition=FormStartPosition.Manual,BackColor=Color.FromArgb(16,14,17),ClientSize=new Size(width,height),MinimumSize=new Size(260,140)};
  var area=Screen.FromControl(this).WorkingArea;
  f.Location=new Point(area.Right-width-28,area.Bottom-f.Height-28);
  f.Resize+=(s,e)=>{if(t.view!=null&&t.view.Parent==f)t.view.Bounds=f.ClientRectangle;};
  f.FormClosing+=(s,e)=>{if(!dismissing&&!ending&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;BeginInvoke(new Action(TogglePlayer));}};
  return f;
 }
 void ClearOverlay(){if(overlay!=null){overlay.Dispose();overlay=null;}}
 void DockVideo(){
  ClearOverlay();
  var t=floating;var f=player;
  floating=null;player=null;flightNumber++;
  if(t!=null&&t.view!=null&&!t.view.IsDisposed){
   t.view.Enabled=true;t.view.Visible=false;
   viewport.Controls.Add(t.view);
   t.view.Visible=t==active;
  }
  if(f!=null&&!f.IsDisposed){dismissing=true;f.Dispose();dismissing=false;}
  if(!ending)Draw();
 }
 void DropPlayer(Tab t){
  if(t==null||t!=floating)return;
  try{if(t.api!=null)t.api.ExecuteScriptAsync(ResetVideo);}catch{}
  DockVideo();
 }
 async Task Travel(Point from,Point to,bool back,int number){
  if(!MotionEnabled)return;
  try{using(var orb=new Orb()){
   await orb.Fly(from,to,back,()=>!ending&&flightNumber==number);
   Log((back?"Return":"Outbound")+" orb frames "+orb.Frames);
  }}catch(Exception ex){Log(ex.Message);}
 }
 async void TogglePlayer(){
  try{await FloatVideo();}catch(Exception e){if(!ending)Notify(e.Message);Log(e.ToString());}
 }
 async Task FloatVideo(){
  EndSplit();
  if(moving||ending)return;
  moving=true;int pick=chosen;chosen=-1;pop.Hide();
  Tab t=floating??active;
  int number=++flightNumber;
  try{
   if(floating!=null){
    if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
    Activate();SelectTab(t);
    Point source=player.PointToScreen(new Point(player.Width/2,player.Height/2));
    var api=t.api;
    if(MotionEnabled&&api!=null){
     await api.ExecuteScriptAsync("(()=>{const f=window.__leetFloat;if(f)f.fold=f.screen.animate([{opacity:1,transform:'scale(1)'},{filter:'brightness(1.7)',offset:.52},{opacity:0,transform:'scale(.025)',filter:'brightness(2)'}],{duration:245,easing:'ease-in',fill:'forwards'})})()");
     await Task.Delay(215);
    }
    if(number!=flightNumber||ending)return;
    ClearOverlay();player.Hide();
    DockVideo();number=flightNumber;
    if(api==null||api!=t.api)return;
    if(!MotionEnabled){await api.ExecuteScriptAsync(ResetVideo);}
    else{
     try{
      string raw=await api.ExecuteScriptAsync(@"(()=>{
       const f=window.__leetFloat;if(!f)return null;
       f.restore();const v=f.v;
       window.__leetLanding=v.animate([{opacity:0},{opacity:0}],{duration:1700});
       const box=v.getBoundingClientRect();
       return [(box.left+box.width/2)/innerWidth,(box.top+box.height/2)/innerHeight];
      })()");
      var pos=json.Deserialize<double[]>(raw);
      Point dest=t.view.PointToScreen(homePoint);
      if(pos!=null&&pos.Length==2&&pos.All(n=>n>=0&&n<=1))dest=t.view.PointToScreen(new Point((int)(pos[0]*t.view.Width),(int)(pos[1]*t.view.Height)));
      if(!RectangleToScreen(ClientRectangle).Contains(dest))dest=PointToScreen(new Point(Width/2,Height/2));
      await Travel(source,dest,true,number);
     }catch(Exception landingError){Log(landingError.Message);}
     {
      if(!ending&&t.api==api)await api.ExecuteScriptAsync("(()=>{const hide=window.__leetLanding;if(!hide)return;const v=hide.effect.target;hide.cancel();delete window.__leetLanding;v.animate([{opacity:.1,transform:'scale(.12)',filter:'brightness(1.8)'},{opacity:1,transform:'scale(1)',filter:'brightness(1)'}],{duration:300,easing:'cubic-bezier(.15,.83,.3,1)'})})()");
     }
    }
    if(active==t&&t.view!=null)t.view.Focus();return;
   }
   if(t.api==null){Notify("Open a video first");return;}
   if(full)Fullscreen(false);
   if(panel!=""){Panel("");await Task.Delay(310);}
   if(t!=active||t.api==null)return;
   var c=t.api;
   var v=json.Deserialize<double[]>(await c.ExecuteScriptAsync(Probe.Replace("INDEX",pick.ToString())));
   if(v==null||v.Length!=3||v.Any(n=>Double.IsNaN(n)||Double.IsInfinity(n))||v[0]<0||v[0]>1||v[1]<0||v[1]>1||v[2]<=0){
    Notify("No supported video in view. Start a video on the main page.");return;
   }
   if(t!=active||c!=t.api)return;
   int width=Math.Min(500,Math.Max(310,Screen.FromControl(this).WorkingArea.Width/4));
   int height=(int)Math.Min(Screen.FromControl(this).WorkingArea.Height*.65,width/v[2]);
   width=Math.Max(260,Math.Min(width,(int)Math.Round(height*v[2])));height=Math.Max(140,height);
   homePoint=new Point((int)(t.view.Width*v[0]),(int)(t.view.Height*v[1]));
   Point from=t.view.PointToScreen(homePoint);
   player=PlayerForm(t,width,height);floating=t;
   var to=new Point(player.Left+width/2,player.Top+height/2);
   if(MotionEnabled)await c.ExecuteScriptAsync("window.__leetFloat.fold=window.__leetFloat.v.animate([{filter:'brightness(1)'},{filter:'brightness(1.7) saturate(.6)',offset:.28},{opacity:0,transform:'scale(.03)',filter:'brightness(2)'}],{duration:280,easing:'ease-in',fill:'forwards'})");
   await Travel(from,to,false,number);
   if(number!=flightNumber||ending)return;
   if(await c.ExecuteScriptAsync("window.__leetFloat?.show()")!="true")throw new Exception("This player cannot float.");
   if(number!=flightNumber||ending)return;
   player.Controls.Add(t.view);t.view.Enabled=false;t.view.Bounds=player.ClientRectangle;t.view.Visible=true;
   player.Show();Draw();
   await c.ExecuteScriptAsync(@"(()=>{const f=window.__leetFloat;
     if(!f||!f.wasPlaying)return;
     const resume=()=>{if(window.__leetFloat===f&&f.v.paused&&!f.userPaused&&!f.v.ended&&f.v.isConnected)f.v.play().catch(()=>{});};
     resume();setTimeout(resume,450);
   })()");
   if(number!=flightNumber||ending)return;
   overlay=new PlayerOverlay(player,MediaAction,MediaStatus);
   if(MotionEnabled)await c.ExecuteScriptAsync("window.__leetFloat?.screen.animate([{opacity:.05,transform:'scale(.22)'},{opacity:1,transform:'scale(1)'}],{duration:260,easing:'ease-out'}) && true");
  }catch{if(t==floating)DropPlayer(t);throw;}
  finally{moving=false;}
 }

 async Task TestPlayer(Tab page){
  var c=page.api;
  await c.ExecuteScriptAsync(@"(()=>{
    const v=document.createElement('video');v.id='leetTest';v.muted=true;v.autoplay=true;v.controls=true;v.style.cssText='position:fixed;left:12%;top:16%;width:60%;z-index:5';
    document.body.append(v);
    v.src='data:video/webm;base64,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';v.play();return true;
  })()");
  await Task.Delay(750);
  hoverTimer.Stop();
  await FindPlayer(page,new Point(page.view.Width/3,page.view.Height/3));
  if(!pop.Visible||overIndex!=0)throw new Exception("In-video button missing");
  Log("In-video button visible");pop.PerformClick();
  for(int j=0;j<60&&(player==null||moving);j++)await Task.Delay(100);
  if(player==null||!player.Visible||!player.TopMost||page.view.Parent!=player)throw new Exception("PiP launch failed");
  Log("Player opened "+await c.ExecuteScriptAsync("[leetTest.videoWidth,leetTest.currentTime,window.__leetFloat.screen.matches(':popover-open')]"));
  await Task.Delay(340);
  Log("Floating dimensions "+await c.ExecuteScriptAsync("[innerWidth,innerHeight,window.__leetFloat.screen.getBoundingClientRect().width,window.__leetFloat.screen.getBoundingClientRect().height]"));
  if(await c.ExecuteScriptAsync("Math.abs(window.__leetFloat.screen.getBoundingClientRect().width-innerWidth)<2 && Math.abs(window.__leetFloat.screen.getBoundingClientRect().height-innerHeight)<2")!="true")throw new Exception("PiP size mismatch");
  if(overlay==null||!overlay.Visible||overlay.Bounds!=player.Bounds||player.ClientSize!=page.view.Size)throw new Exception("Player overlay size");
  if(page.view.Enabled||await c.ExecuteScriptAsync("getComputedStyle(document.body).opacity==='0'&&getComputedStyle(document.documentElement).overflow==='hidden'&&document.elementFromPoint(10,10)===window.__leetFloat.screen")!="true")throw new Exception("Page not isolated");
  await c.ExecuteScriptAsync("document.body.style.setProperty('opacity','1','important');leetTest.style.width='140px';document.body.style.overflow='scroll';document.documentElement.style.overflow='auto';");
  await Task.Delay(320);
  if(await c.ExecuteScriptAsync("getComputedStyle(document.body).opacity==='0'&&document.elementFromPoint(innerWidth-4,10)===window.__leetFloat.screen")!="true")throw new Exception("Site controls escaped");
  Log("Page isolated despite simulated site style changes");
  using(var f=System.IO.File.Create(System.IO.Path.Combine(app,"test-pip.jpg")))await c.CapturePreviewAsync(Microsoft.Web.WebView2.Core.CoreWebView2CapturePreviewImageFormat.Jpeg,f);
  overlay.TestSizing();Log("Four corners, fixed opposite anchors and ignored wheel passed");
  await Task.Delay(2150);
  Log("Idle controls hidden "+overlay.HiddenButtons);
  if(!overlay.HiddenButtons)throw new Exception("PiP idle fade");
  Log("Video frame callbacks "+await c.ExecuteScriptAsync("[window.__leetFloat.frames,leetTest.getVideoPlaybackQuality().totalVideoFrames]"));
  if(await c.ExecuteScriptAsync("window.__leetFloat.frames>1")!="true")throw new Exception("PiP frozen");
  overlay.TestVolume();await Task.Delay(320);
  if(await c.ExecuteScriptAsync("leetTest.volume===.5&&!leetTest.muted")!="true")throw new Exception("PiP slider failed");
  overlay.TestClick(4);await Task.Delay(150);
  if(await c.ExecuteScriptAsync("leetTest.muted")!="true")throw new Exception("PiP mute failed");
  overlay.TestClick(4);await Task.Delay(150);
  if(await c.ExecuteScriptAsync("!leetTest.muted&&leetTest.volume===.5")!="true")throw new Exception("PiP unmute failed");
  Log("Volume drag to 50%, mute and unmute passed");
  overlay.TestClick(1);await Task.Delay(180);
  if(await c.ExecuteScriptAsync("leetTest.paused")!="true")throw new Exception("Pause failed");
  string pausedDraws=await c.ExecuteScriptAsync("window.__leetFloat.frames");
  await Task.Delay(250);
  if(await c.ExecuteScriptAsync("window.__leetFloat.frames")!=pausedDraws)throw new Exception("Paused video still redrawing");
  Log("Zero redraws while paused");
  double start=json.Deserialize<double>(await c.ExecuteScriptAsync("leetTest.currentTime"));
  overlay.TestClick(2);await Task.Delay(300);
  double forward=json.Deserialize<double>(await c.ExecuteScriptAsync("leetTest.currentTime"));
  overlay.TestClick(0);await Task.Delay(300);
  double back=json.Deserialize<double>(await c.ExecuteScriptAsync("leetTest.currentTime"));
  Log("Seek times "+start+" / "+forward+" / "+back);
  if(Math.Abs(forward-start-10)>.05||Math.Abs(back-start)>.05)throw new Exception("Ten-second seek failed");
  overlay.TestClick(1);await Task.Delay(150);
  New("");await Task.Delay(500);
  if(!page.view.Visible||!player.Visible)throw new Exception("PiP hidden on tab switch");
  if(await c.ExecuteScriptAsync("window.__leetFloat.screen.matches(':popover-open') && !leetTest.paused")!="true")throw new Exception("PiP media interrupted");
  var temp=active;overlay.TestClick(3);
  for(int j=0;j<60&&moving;j++)await Task.Delay(100);
  await Task.Delay(350);
  if(player!=null||page.view.Parent!=viewport||active!=page||!page.view.Visible)throw new Exception("Return failed");
  if(await c.ExecuteScriptAsync("!window.__leetFloat && !leetTest.paused && leetTest.controls && getComputedStyle(document.body).opacity==='1'")!="true")throw new Exception("Video was not restored");
  Log("Player restored "+await c.ExecuteScriptAsync("[leetTest.currentTime,leetTest.getBoundingClientRect().width]"));
  await c.ExecuteScriptAsync("leetTest.pause();leetTest.remove()");
  CloseTab(temp);hoverTimer.Start();
  await FloatVideo();
  if(player!=null||floating!=null)throw new Exception("Missing video handling");
  Log("No-video check passed");
  if(Environment.GetEnvironmentVariable("LEET_VIDEO_TEST")=="1")await CheckPublicVideo();
 }

 async Task CheckPublicVideo(){
  New("https://www.youtube.com/watch?v=aqz-KE-bpKQ");
  var sample=active;
  try{
   for(int i=0;i<36;i++){
    await Task.Delay(500);if(sample.api==null)continue;
    if(await sample.api.ExecuteScriptAsync("Array.from(document.querySelectorAll('video')).some(v=>v.videoWidth>0&&!v.paused&&!v.disablePictureInPicture)")=="true"){
     await Task.Delay(2100);
     Log("YouTube before "+await sample.api.ExecuteScriptAsync("Array.from(document.querySelectorAll('video'),v=>[v.paused,v.currentTime,v.readyState])"));
     await FloatVideo();await Task.Delay(650);
     if(floating==sample){
      Log("YouTube PiP "+await sample.api.ExecuteScriptAsync("[innerWidth,innerHeight,document.elementFromPoint(2,2)===window.__leetFloat.screen,getComputedStyle(document.body).opacity,window.__leetFloat.v.currentTime]"));
      if(await sample.api.ExecuteScriptAsync("window.__leetFloat.v.paused")=="true"){Log("Testing Play from paused state");await MediaAction(1);}
      for(int j=0;j<4;j++){
       await Task.Delay(1000);
       Log("YouTube sample "+await sample.api.ExecuteScriptAsync("[window.__leetFloat?.frames,document.visibilityState,Array.from(document.querySelectorAll('video'),v=>[v===window.__leetFloat?.v,v.paused,v.currentTime,v.readyState,v.videoWidth,v.videoHeight]),document.elementFromPoint(innerWidth-4,10)===window.__leetFloat?.screen]"));
      }
      await FloatVideo();return;
     }
    }
   }
   Log("YouTube playback unavailable, no interaction with consent or login prompts");
  }finally{if(tabs.Contains(sample))CloseTab(sample);}
 }
}
