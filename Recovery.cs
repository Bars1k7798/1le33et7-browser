using System;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Security.Principal;
using System.Security.AccessControl;

class WindowSave {
 public List<Link> pages=new List<Link>();
 public int selected,left,top,width,height;
 public bool maximized;
}
partial class Browser {
 static string ExternalUrl(string[] args){
  if(args.Length!=2||args[0]!="--open"||args[1].Length>8192||args[1].Any(Char.IsControl)||!Web(args[1]))return null;
  return new Uri(args[1]).AbsoluteUri;
 }
 static string Pipe {get{return "1le33et7.v10."+WindowsIdentity.GetCurrent().User.Value+(test?".test":"");}}
 static bool Forward(string link){
  try{
   using(var p=new NamedPipeClientStream(".",Pipe,PipeDirection.Out,PipeOptions.None,TokenImpersonationLevel.Identification)){
    p.Connect(1800);var buf=Encoding.UTF8.GetBytes(link+"\n");p.Write(buf,0,buf.Length);p.Flush();
   }return true;
  }catch{return false;}
 }
 static void Listen(Browser mainWindow){
  var context=System.Threading.SynchronizationContext.Current;
  Task.Run(delegate{
   var acl=new PipeSecurity();
   acl.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User,PipeAccessRights.FullControl,AccessControlType.Allow));
   while(true)try{
    using(var p=new NamedPipeServerStream(Pipe,PipeDirection.In,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,4096,4096,acl)){
     p.WaitForConnection();var buf=new byte[32770];int len=0;
     while(len<buf.Length){
      var r=p.ReadAsync(buf,len,buf.Length-len);
      if(!r.Wait(2000)||r.Result==0)break;
      len+=r.Result;if(buf[len-1]==10)break;
     }
     if(len==0||buf[len-1]!=10)continue;
     string raw=Encoding.UTF8.GetString(buf,0,len-1);
     var link=ExternalUrl(new[]{"--open",raw});
     if(link==null&&raw!="")continue;
     context.Post(_=>{
      var w=windows.FirstOrDefault(b=>!b.priv&&!b.ending&&b.ContainsFocus)??windows.FirstOrDefault(b=>!b.priv&&!b.ending);
      if(w==null){new Browser(false){launchLink=link}.Show();return;}
      if(!w.ready){w.incoming.Enqueue(link??"");return;}
      w.BringLink(link??"");
     },null);
    }
   }catch(IOException){System.Threading.Thread.Sleep(100);}catch{return;}
  });
 }
 readonly Queue<string> incoming=new Queue<string>();
 void BringLink(string link){
  if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
  Activate();New(link);
 }
 static List<WindowSave> pending=new List<WindowSave>();
 static bool crashed;
 bool initial;
 int scrollTick;
 string launchLink;
 WindowSave opening;
 static void PrepareSession(){
  pending=shared.layouts.Where(w=>w!=null&&w.pages!=null&&w.pages.Any(l=>l!=null&&Web(l.url))).ToList();
  if(pending.Count==0&&shared.session.Count!=0)pending.Add(new WindowSave{pages=shared.session.Where(l=>Web(l.url)).ToList()});
  crashed=shared.unclean&&pending.Count>0;
  foreach(var d in shared.transfers)if(d.status=="Downloading"||d.status=="Paused"||d.status=="Scanning")d.status="Interrupted";
 }
 void Startup(){
  if(initial&&!priv&&backupNotice!="")notice=backupNotice;
  if(safe){New("");Panel("emergency");return;}
  if(initial&&!test)try{File.Delete(BootMarker);}catch{}
  if(opening!=null){var snapshot=opening;opening=null;LoadWindow(snapshot);}
  else {
   New(launchLink??"");
   if(initial&&!priv&&!test&&crashed)Panel("recovery");
  }
  while(incoming.Count!=0)BringLink(incoming.Dequeue());
  Save();
 }
 WindowSave Snapshot(){
  var bounds=full?oldBounds:WindowState==FormWindowState.Normal?Bounds:RestoreBounds;
  var pages=tabs.Where(t=>Web(t.url)).ToList();
  return new WindowSave{left=bounds.Left,top=bounds.Top,width=bounds.Width,height=bounds.Height,
   maximized=(full?oldState:WindowState)==FormWindowState.Maximized,selected=Math.Max(0,pages.IndexOf(active)),pages=pages.Select(t=>t.Link()).ToList()};
 }
 void Checkpoint(bool closingWindow){
  var open=windows.Where(w=>!w.priv&&!w.ending).ToList();
  var last=closingWindow&&open.Count==0;
  if(last)open.Add(this);
  var current=open.Where(w=>w.ready||w.opening!=null).Select(w=>w.opening??w.Snapshot()).Where(w=>w.pages.Count>0).ToList();
  // A crash snapshot survives additional starts until the user makes a choice.
  if(crashed&&pending.Count>0){state.layouts=pending.Concat(current).ToList();}
  else state.layouts=current.Count>0?current:pending.ToList();
  state.session=state.layouts.SelectMany(w=>w.pages).ToList();
  state.unclean=!last||crashed;
 }
 void DismissRecovery(){
  if(priv)return;
  pending.Clear();crashed=false;
  foreach(var w in windows.Where(w=>!w.priv)){w.restore.Clear();w.Draw();}
 }
 void Recover(){
  if(priv)return;
  var list=pending.ToList();
  if(list.Count==0&&restore.Count>0)list.Add(new WindowSave{pages=restore.ToList()});
  DismissRecovery();Panel("");
  bool reuse=tabs.Count==1&&active.url=="";
  foreach(var w in list){
   if(reuse||test&&list.Count==1){LoadWindow(w);reuse=false;}
   else new Browser(false){opening=w}.Show();
  }
  Save();
 }
 void LoadWindow(WindowSave w){
  if(w.width>=850&&w.height>=580){
   var r=new Rectangle(w.left,w.top,w.width,w.height);
   var area=Screen.FromRectangle(r).WorkingArea;
   r.Width=Math.Min(r.Width,area.Width);r.Height=Math.Min(r.Height,area.Height);
   r.X=Math.Max(area.Left,Math.Min(r.X,area.Right-r.Width));r.Y=Math.Max(area.Top,Math.Min(r.Y,area.Bottom-r.Height));
   Bounds=r;if(w.maximized)WindowState=FormWindowState.Maximized;
  }
  if(tabs.Count==1&&active.url==""){tabs.Clear();active=null;}
  var pages=new List<Tab>();
  foreach(var l in w.pages.Where(l=>l!=null&&Web(l.url))){
   var z=new Tab{url=l.url,title=l.name,pinned=l.pin,band=l.band,tint=l.tint,muted=l.muted,scrollX=l.x,scrollY=l.y,restoreAt=l.url};
   pages.Add(z);tabs.Insert(z.pinned?tabs.Count(t=>t.pinned):tabs.Count,z);
  }
  if(pages.Count==0)New("");else SelectTab(pages[Math.Max(0,Math.Min(w.selected,pages.Count-1))]);
 }
 async void CapturePosition(Tab t){
  if(t==null||priv||t.loading||t.sleeping||t==floating||ending||t.restoreAt!=""||t.api==null||!Web(t.url))return;
  try{
   var url=t.url;var c=t.api;
   var xy=json.Deserialize<int[]>(await c.ExecuteScriptAsync("[Math.round(scrollX),Math.round(scrollY)]"));
   if(xy!=null&&xy.Length==2&&t.api==c&&url==t.url&&(xy[0]!=t.scrollX||xy[1]!=t.scrollY)){
    t.scrollX=xy[0];t.scrollY=xy[1];Save();
   }
  }catch{}
 }
 async void RestorePosition(Tab t){
  if(t.restoreAt=="")return;
  var url=t.restoreAt;t.restoreAt="";
  if(url!=t.url||(t.scrollX==0&&t.scrollY==0))return;
  try{await t.api.ExecuteScriptAsync(@"(([x,y])=>{
   const stop=new AbortController(),signal=stop.signal;
   for(const name of ['wheel','touchstart','pointerdown','keydown'])addEventListener(name,()=>stop.abort(),{signal,once:true});
   let n=0;function move(){if(signal.aborted)return;
    scrollTo({left:x,top:y,behavior:'instant'});
    if(++n>12||Math.abs(scrollY-y)<2)stop.abort();else setTimeout(move,180);
   }move();
  })("+json.Serialize(new[]{t.scrollX,t.scrollY})+")");}catch{}
 }
}
