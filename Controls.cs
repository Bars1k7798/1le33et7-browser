using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

// A native button stays outside site scripts. No page-to-host message bridge is enabled.
sealed class PopButton:Button{
 public PopButton(){
  Size=new Size(38,32);AccessibleName="Picture in picture";Cursor=Cursors.Hand;TabStop=false;
  FlatStyle=FlatStyle.Flat;BackColor=Color.FromArgb(26,21,26);
 }
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;bool hover=ClientRectangle.Contains(PointToClient(Cursor.Position));
  g.Clear(hover?Color.FromArgb(65,40,52):BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var pen=new Pen(Color.White,1.5f))g.DrawRectangle(pen,8,8,21,15);
  using(var fill=new SolidBrush(Color.FromArgb(221,230,241)))g.FillRectangle(fill,18,15,9,6);
 }
}
partial class Browser{
 readonly PopButton pop=new PopButton();
 readonly Timer hoverTimer=new Timer{Interval=175};
 Tab overTab;int overIndex=-1,chosen=-1;
 bool probing;Point lastPointer;DateTime lastProbe;
 void WirePop(){
  viewport.Controls.Add(pop);pop.Hide();
  var hint=new ToolTip();hint.SetToolTip(pop,"Picture in picture  ·  Ctrl+Shift+P");
  pop.Click+=(s,e)=>{if(overTab!=active||moving||floating!=null)return;chosen=overIndex;pop.Hide();TogglePlayer();};
  hoverTimer.Tick+=async(s,e)=>{
   if(ending||probing)return;hoverTimer.Interval=ContainsFocus&&viewport.Visible&&floating==null?175:700;
   if(moving||floating!=null||!ContainsFocus||!viewport.Visible||!viewport.ClientRectangle.Contains(viewport.PointToClient(Cursor.Position))){pop.Hide();return;}
   if(pop.Visible&&pop.ClientRectangle.Contains(pop.PointToClient(Cursor.Position)))return;
   var t=active;if(t==null||t.api==null||t.loading){pop.Hide();return;}
   var p=t.view.PointToClient(Cursor.Position);
   if(t==overTab&&p==lastPointer&&(DateTime.UtcNow-lastProbe).TotalMilliseconds<(pop.Visible?850:9000))return;
   lastProbe=DateTime.UtcNow;lastPointer=p;overTab=t;
   probing=true;
   try{await FindPlayer(t,p);}
   catch{pop.Hide();}finally{probing=false;}
  };
  hoverTimer.Start();FormClosed+=(s,e)=>{hoverTimer.Dispose();hint.Dispose();};
 }
 async Task FindPlayer(Tab t,Point p){
  var c=t.api;
  double x=p.X/(double)Math.Max(1,t.view.Width),y=p.Y/(double)Math.Max(1,t.view.Height);
  var raw=await c.ExecuteScriptAsync(@"(([px,py])=>{
   const x=px*innerWidth,y=py*innerHeight;
   const items=Array.from(document.querySelectorAll('video')).map((v,i)=>({v,i,r:v.getBoundingClientRect()}))
   .filter(({v,r})=>v.videoWidth&&v.readyState>=1&&!v.disablePictureInPicture&&!v.matches('[popover]')&&r.width>110&&r.height>70&&x>=r.left&&x<=r.right&&y>=r.top&&y<=r.bottom&&getComputedStyle(v).visibility!=='hidden')
   .sort((a,b)=>a.r.width*a.r.height-b.r.width*b.r.height);
   if(!items.length)return null;
   let {i,r}=items[0];return [i,Math.min(innerWidth,r.right)/innerWidth,Math.max(0,r.top)/innerHeight];
  })("+json.Serialize(new[]{x,y})+")");
  if(ending||t!=active||t.api!=c||floating!=null||moving)return;
  var a=json.Deserialize<double[]>(raw);
  if(a==null||a.Length!=3||a[1]<=0||a[1]>1||a[2]<0||a[2]>=1){pop.Hide();return;}
  overIndex=(int)a[0];overTab=t;
  pop.Location=new Point(Math.Max(0,Math.Min(viewport.Width,t.view.Left+(int)(a[1]*t.view.Width))-pop.Width-14),Math.Max(0,t.view.Top+(int)(a[2]*t.view.Height))+12);
  pop.Show();pop.BringToFront();
 }
 PlayerOverlay overlay;
 async Task<int[]> MediaStatus(){
  var t=floating;if(t==null||t.api==null)return null;
  var c=t.api;
  var raw=await c.ExecuteScriptAsync("(()=>{const v=window.__leetFloat?.v;return v?[+v.paused,Math.round(v.volume*100),+v.muted]:null})()");
  var data=json.Deserialize<int[]>(raw);
  if(data==null||data.Length!=3||t!=floating||t.api!=c)return null;
  if(c.IsMuted)data[2]=1;
  return data;
 }
 async Task MediaAction(int index){
  if(moving||floating==null||floating.api==null)return;
  if(index==3){await FloatVideo();return;}
  var t=floating;
  if(index==4||(index>=100&&index<=200)){
   var c=t.api;
   var unmute=c.IsMuted;
   await c.ExecuteScriptAsync(@"(i=>{
    const v=window.__leetFloat?.v;if(!v)return;
    if(i===4){
     if(v.muted||v.volume===0||"+(unmute?"true":"false")+@"){
      if(v.volume===0)v.volume=window.__leetFloat.audible||.5;
      v.muted=false;
     }else v.muted=true;
    }else{
     if(v.volume>0)window.__leetFloat.audible=v.volume;
     v.volume=(i-100)/100;v.muted=i===100;
    }
   })("+index+")");
   if(t!=floating||t.api!=c)return;
   if(unmute&&index!=100){c.IsMuted=false;t.muted=false;Draw();}
   return;
  }
  string result=await t.api.ExecuteScriptAsync(@"(i=>{
   const v=window.__leetFloat?.v;if(!v)return null;
   if(i===1){window.__leetFloat.userPaused=!v.paused;if(v.paused)v.play().catch(()=>{});else v.pause()}
   else if(v.seekable.length){
    const ranges=v.seekable;
    const target=v.currentTime+(i===0?-10:10);
    v.currentTime=Math.max(ranges.start(0),Math.min(ranges.end(ranges.length-1),target));
   }
   return v.paused;
  })("+index+")");
  if(t==floating&&overlay!=null)overlay.SetPaused(result=="true");
 }
}
sealed class PlayerOverlay:Form{
 LayerSurface surface;
 [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hwnd,int message,IntPtr wp,IntPtr lp);
 [DllImport("user32.dll")] static extern bool ReleaseCapture();
 protected override bool ShowWithoutActivation {get{return true;}}
 protected override CreateParams CreateParams {get{var p=base.CreateParams;p.ExStyle|=0x80000|0x8000000|0x80;return p;}}
 readonly Form host;readonly Timer tick=new Timer{Interval=24};readonly Func<int,Task> click;
 readonly Func<Task<int[]>> status;
 DateTime last=DateTime.UtcNow,checkedAt;bool paused,polling;int hover=-1;float alpha=1;
 public PlayerOverlay(Form owner,Func<int,Task> action,Func<Task<int[]>> query){
  host=owner;click=action;status=query;
  FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;StartPosition=FormStartPosition.Manual;Bounds=host.Bounds;
  host.LocationChanged+=Sync;host.SizeChanged+=Sync;
  Show(host);PaintLayer();
  tick.Tick+=async(s,e)=>{
   var now=DateTime.UtcNow;
   float next=sliding?1:(float)Math.Max(0,Math.Min(1,1-((now-last).TotalMilliseconds-1750)/270));
   if(next!=alpha){alpha=next;PaintLayer();}
   if(alpha==0){tick.Stop();return;}
   int period=next<1?16:100;
   if(tick.Interval!=period)tick.Interval=period;
   if(!polling&&alpha>0&&(now-checkedAt).TotalMilliseconds>450){
    checkedAt=now;polling=true;
    try{var state=await status();if(!IsDisposed)UpdateState(state);}catch{}finally{polling=false;}
   }
  };tick.Start();
 }
 void Sync(object s,EventArgs e){if(IsDisposed)return;bool resize=Size!=host.Size;Bounds=host.Bounds;if(resize)PaintLayer();}
 public void SetPaused(bool value){if(paused!=value){paused=value;PaintLayer();}}
 int level=100,pending=-1;bool muted,sliding,sending;
 int bottom {get{return Height-70;}}
 int span {get{return Math.Min(84,Height-92);}}
 bool expanded {get{return sliding||hover==4||hover==5;}}
 void UpdateState(int[] data){
  if(data==null||data.Length!=3)return;
  bool p=data[0]!=0,m=data[2]!=0;
  if(!sliding&&!sending&&(level!=data[1]||muted!=m||paused!=p)){
   level=Math.Max(0,Math.Min(100,data[1]));muted=m;paused=p;PaintLayer();
  }
 }
 async void VolumeAt(int y){
  last=DateTime.UtcNow;
  int value=(int)Math.Round(100.0*Math.Min(1,Math.Max(0,(bottom-y)/(double)span)));
  if(value==level&&!muted)return;
  level=value;muted=value==0;pending=value;PaintLayer();
  if(sending)return;
  sending=true;
  try{
   while(pending>=0&&!IsDisposed){int n=pending;pending=-1;await click(100+n);}
  }catch(Exception err){System.Diagnostics.Debug.WriteLine(err);}
  finally{sending=false;checkedAt=DateTime.MinValue;}
 }
 public Point Center(int i){return i==4?new Point(29,Height-40):i==3?new Point(Width-23,23):new Point(Width/2+(i-1)*(Width<310?50:60),Height-40);}
 int Hit(Point pt){
  if(Math.Abs(pt.X-29)<=19){
   if(Math.Abs(pt.Y-(Height-40))<=19)return 4;
   if(expanded&&pt.Y>=bottom-span-13&&pt.Y<Height-40)return 5;
  }
  for(int i=0;i<4;i++){var c=Center(i);if(Math.Abs(pt.X-c.X)<23&&Math.Abs(pt.Y-c.Y)<23)return i;}return -1;}
 protected override void OnMouseMove(MouseEventArgs e){
  if(!tick.Enabled)tick.Start();
  if(sliding){VolumeAt(e.Y);return;}
  if(corner!=0){ResizeTo(PointToScreen(e.Location));return;}
  last=DateTime.UtcNow;var h=Hit(e.Location);
  int k=Corner(e.Location);
  if(k!=0)h=-k-1;
  if(h!=hover||alpha<1){hover=h;alpha=1;Cursor=k!=0?(k==1||k==4?Cursors.SizeNWSE:Cursors.SizeNESW):h<0?Cursors.SizeAll:Cursors.Hand;PaintLayer();}
 }
 protected override void OnMouseWheel(MouseEventArgs e){ }
 int corner;
 Point startDrag;
 Rectangle original;
 int Corner(Point p){
  bool left=p.X<13,right=p.X>=Width-13;
  if(!left&&!right)return 0;
  if(p.Y<13)return left?1:2;
  if(p.Y>=Height-13)return left?3:4;
  return 0;
 }
 void ResizeTo(Point p){
  bool left=corner==1||corner==3,top=corner<=2;
  int dx=(p.X-startDrag.X)*(left?-1:1),dy=(p.Y-startDrag.Y)*(top?-1:1);
  double ratio=original.Width/(double)original.Height;
  var area=Screen.FromRectangle(original).WorkingArea;
  int maxW=left?original.Right-area.Left:area.Right-original.Left;
  int maxH=top?original.Bottom-area.Top:area.Bottom-original.Top;
  double delta=(dx*ratio+dy)/(ratio+1/ratio);
  double desired=original.Width+delta;
  int w=(int)Math.Round(Math.Max(Math.Max(260,140*ratio),Math.Min(Math.Min(maxW,maxH*ratio),desired)));
  int h=(int)Math.Round(w/ratio);
  host.Bounds=new Rectangle(left?original.Right-w:original.Left,top?original.Bottom-h:original.Top,w,h);
 }
 protected override void OnMouseUp(MouseEventArgs e){if(sliding)VolumeAt(e.Y);sliding=false;corner=0;Capture=false;base.OnMouseUp(e);}
 protected override void OnMouseCaptureChanged(EventArgs e){if(!Capture){sliding=false;corner=0;}base.OnMouseCaptureChanged(e);}
 public void TestSizing(){
  var init=host.Bounds;
  SendMessage(Handle,0x20A,(IntPtr)(120<<16),IntPtr.Zero);
  if(host.Bounds!=init)throw new Exception("Unexpected wheel resize");
  for(int n=1;n<=4;n++){
   bool left=n==1||n==3,top=n<=2;
   int x=left?4:Width-4,y=top?4:Height-4;
   SendMessage(Handle,0x201,(IntPtr)1,(IntPtr)((y<<16)|x));
   int drag=((y+(top?24:-24))<<16)|(x+(left?42:-42));
   SendMessage(Handle,0x200,(IntPtr)1,(IntPtr)drag);
   SendMessage(Handle,0x202,IntPtr.Zero,(IntPtr)drag);
   var r=host.Bounds;
   if(r.Width>=init.Width||(left?r.Right!=init.Right:r.Left!=init.Left)||(top?r.Bottom!=init.Bottom:r.Top!=init.Top)||Math.Abs(r.Height-r.Width*init.Height/(double)init.Width)>1)throw new Exception("Corner test failed "+n);
   host.Bounds=init;
  }
 }
 protected override void OnMouseDown(MouseEventArgs e){
  if(e.Button!=MouseButtons.Left)return;
  corner=Corner(e.Location);
  if(corner!=0){original=host.Bounds;startDrag=PointToScreen(e.Location);Capture=true;return;}
  if(!tick.Enabled)tick.Start();
  last=DateTime.UtcNow;int hit=Hit(e.Location);if(alpha==0){alpha=1;PaintLayer();return;}
  if(hit==5){sliding=true;Capture=true;VolumeAt(e.Y);return;}
  if(hit>=0){Press(hit);return;}
  ReleaseCapture();SendMessage(host.Handle,0xA1,(IntPtr)2,IntPtr.Zero);
 }
 public bool HiddenButtons {get{return alpha==0;}}
 public void TestClick(int index){
  Point center=Center(index);
  int packed=(center.Y<<16)|center.X;
  SendMessage(Handle,0x200,IntPtr.Zero,(IntPtr)packed);
  SendMessage(Handle,0x201,(IntPtr)1,(IntPtr)packed);
  SendMessage(Handle,0x202,IntPtr.Zero,(IntPtr)packed);
 }
 public void TestVolume(){
  SendMessage(Handle,0x200,IntPtr.Zero,(IntPtr)(((Height-40)<<16)|29));
  int a=((bottom-span/4)<<16)|29,b=((bottom-span/2)<<16)|29;
  SendMessage(Handle,0x200,IntPtr.Zero,(IntPtr)a);
  SendMessage(Handle,0x201,(IntPtr)1,(IntPtr)a);
  SendMessage(Handle,0x200,(IntPtr)1,(IntPtr)b);
  SendMessage(Handle,0x202,IntPtr.Zero,(IntPtr)b);
 }
 public async void Press(int i){try{await click(i);if(i==4&&!IsDisposed){var data=await status();if(!IsDisposed)UpdateState(data);}}catch(Exception e){System.Diagnostics.Debug.WriteLine(e);}}
 protected override void Dispose(bool disposing){
  if(disposing){tick.Dispose();if(surface!=null){surface.Dispose();surface=null;}if(host!=null){host.LocationChanged-=Sync;host.SizeChanged-=Sync;}}
  base.Dispose(disposing);
 }
 void PaintLayer(){
  if(IsDisposed||Width<1||Height<1)return;
  if(surface==null||surface.Image.Size!=Size){
   if(surface!=null){surface.Dispose();surface=null;}
   surface=new LayerSurface(Size);
  }
  using(var g=Graphics.FromImage(surface.Image)){
    g.Clear(Color.FromArgb(1,0,0,0));g.SmoothingMode=SmoothingMode.AntiAlias;
    g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
    if(alpha>0){
     using(var shadow=new LinearGradientBrush(new Rectangle(0,Height-91,Width,92),Color.Transparent,Color.FromArgb((int)(135*alpha),0,0,0),90f))g.FillRectangle(shadow,0,Height-90,Width,90);
     if(expanded){
      int top=bottom-span;
      using(var back=new Pen(Color.FromArgb((int)(186*alpha),15,12,16),26))
      using(var track=new Pen(Color.FromArgb((int)(92*alpha),255,255,255),3))
      using(var rose=new Pen(Color.FromArgb((int)(255*alpha),205,216,231),3))
      using(var knob=new SolidBrush(Color.FromArgb((int)(255*alpha),251,253,255))){
       back.StartCap=back.EndCap=track.StartCap=track.EndCap=rose.StartCap=rose.EndCap=LineCap.Round;
       int amount=muted?0:level;float y=bottom-span*amount/100f;
       g.DrawLine(back,29,top,29,bottom);g.DrawLine(track,29,top,29,bottom);
       g.DrawLine(rose,29,bottom,29,y);g.FillEllipse(knob,24,y-5,10,10);
      }
     }
     for(int i=0;i<5;i++){
      var saved=g.Save();Point c=Center(i);g.TranslateTransform(c.X,c.Y);
      int r=i==4?17:i==3?16:i==1?23:20;
      using(var bg=new SolidBrush(Color.FromArgb((int)(alpha*(hover==i?216:150)),18,14,18)))g.FillEllipse(bg,-r,-r,r*2,r*2);
      Color color=Color.FromArgb((int)(255*alpha),hover==i?Color.FromArgb(191,207,230):Color.White);
      using(var pen=new Pen(color,1.8f))using(var ink=new SolidBrush(color)){
       pen.StartCap=pen.EndCap=LineCap.Round;
       if(i==4){
        g.FillPolygon(ink,new[]{new Point(-9,-3),new Point(-6,-3),new Point(-1,-7),new Point(-1,7),new Point(-6,3),new Point(-9,3)});
        if(muted||level==0){g.DrawLine(pen,3,-3,9,3);g.DrawLine(pen,3,3,9,-3);}
        else{g.DrawArc(pen,-3,-5,9,10,-49,98);if(level>50)g.DrawArc(pen,-5,-9,15,18,-46,92);}
       }else if(i==3){g.DrawLine(pen,-5,-5,5,5);g.DrawLine(pen,-5,5,5,-5);}
       else if(i==1){
        if(paused)g.FillPolygon(ink,new[]{new Point(-5,-9),new Point(9,0),new Point(-5,9)});
        else{g.FillRectangle(ink,-6,-8,4,16);g.FillRectangle(ink,2,-8,4,16);}
       }else{
        using(var font=new Font("Segoe UI",8,FontStyle.Bold))using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
         g.DrawString("10",font,ink,new PointF(0,1),fmt);
        if(i==0)g.ScaleTransform(-1,1);
        g.DrawArc(pen,-11,-10,22,22,-40,318);
        g.DrawLines(pen,new[]{new Point(0,-14),new Point(3,-10),new Point(-1,-6)});
       }
      }g.Restore(saved);
     }
    }
   }
  surface.Show(Handle,Location,255);
 }
}
