using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Linq;
using System.Threading.Tasks;
partial class Browser {
 readonly Panel viewport=new Panel{BackColor=Color.Black,Visible=false};
 readonly Timer motion=new Timer{Interval=15};
 double inset,startInset,targetInset;
 readonly System.Diagnostics.Stopwatch slideClock=new System.Diagnostics.Stopwatch();
 bool closing,allowClose;
 [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hwnd,int message,IntPtr wp,IntPtr lp);
 [DllImport("user32.dll")] static extern bool ReleaseCapture();
 protected override CreateParams CreateParams{
  get{var p=base.CreateParams;p.Style|=0x20000|0x10000|0x80000;return p;}
 }
 void Frame(){
  FormBorderStyle=FormBorderStyle.None;
  MaximizedBounds=Screen.FromControl(this).WorkingArea;
  LocationChanged+=(s,e)=>{if(!full&&WindowState==FormWindowState.Normal){var sc=Screen.FromControl(this);var r=sc.WorkingArea;r.Offset(-sc.Bounds.X,-sc.Bounds.Y);if(MaximizedBounds!=r)MaximizedBounds=r;}};
  Controls.Add(viewport);
  motion.Tick+=(s,e)=>{
   double progress=MotionEnabled?Math.Min(1,slideClock.Elapsed.TotalMilliseconds/260.0):1;
   inset=startInset+(targetInset-startInset)*(1-Math.Pow(1-progress,3.2));
   if(progress>=1)motion.Stop();
   LayoutPage();
  };
  if(MotionEnabled)Opacity=0.01;
  FormClosing+=FadeOut;
 }
 async void FadeOut(object sender,FormClosingEventArgs e){
  if(e.Cancel||allowClose||!ready||!MotionEnabled||e.CloseReason!=CloseReason.UserClosing)return;
  e.Cancel=true;if(closing)return;closing=true;
  await Fade(false);allowClose=true;
  if(!IsDisposed){if(test)Log("Window fade complete");BeginInvoke(new Action(Close));}
 }
 async Task Fade(bool opening){
  if(!MotionEnabled){Opacity=1;return;}
  double initial=Opacity,end=opening?1:0;
  var watch=System.Diagnostics.Stopwatch.StartNew();
  while(!IsDisposed){
   if(opening&&closing)return;
   double x=Math.Min(1,watch.Elapsed.TotalMilliseconds/(opening?325:225));
   Opacity=initial+(end-initial)*(x*x*(3-2*x));
   if(x>=1)return;
   await Task.Delay(10);
  }
 }
 void Slide(int desired){
  if(desired==targetInset){if(!MotionEnabled){inset=desired;motion.Stop();}return;}
  startInset=inset;targetInset=desired;slideClock.Restart();
  if(!MotionEnabled||active==null||active.view==null){inset=desired;motion.Stop();}else motion.Start();
 }
 void LayoutPage(){
  if(panel=="preferences"){viewport.Visible=false;return;}
  if(!ready||WindowState==FormWindowState.Minimized)return;
  if((active==floating&&player!=null&&active!=null&&active.view!=null&&active.view.Parent==player)||active==null||active.view==null||active.view.IsDisposed){viewport.Visible=false;return;}
  bool classic=state.Get("layout","original")=="classic";string side=classic?"right":state.Get("side","left");
  double scale=ui.DeviceDpi/96.0;
  int rail=(int)Math.Round((classic||side=="hidden"?0:state.Get("rail","compact")=="wide"?116:50)*scale);
  int vertical=state.Get("vertical","off")=="on"?(int)Math.Round(194*scale):0;
  int top=(int)Math.Round((classic?86:96)*scale);
  int edge=WindowState==FormWindowState.Normal?4:0;
  int drawer=(int)Math.Round(inset*scale);
  bool right=side=="right";
  // Clip during the transition. A docked site reflows once at the final width.
  int cut=state.Get("presentation","overlay")=="dock"&&!motion.Enabled?drawer:0;
  int content=Math.Max(1,ClientSize.Width-vertical-rail-edge-cut);
  var box=full?ClientRectangle:new Rectangle(vertical+(right?edge:rail+drawer),top,Math.Max(1,ClientSize.Width-vertical-rail-drawer-edge),Math.Max(1,ClientSize.Height-top-edge));
  if(viewport.Bounds!=box)viewport.Bounds=box;
  var page=full?viewport.ClientRectangle:new Rectangle(right?0:cut-drawer,0,content,viewport.ClientSize.Height);
  PaneLayout(page);if(!occluded.IsEmpty)ApplyClip();
  if(!viewport.Visible)viewport.Visible=true;
  if(Controls.GetChildIndex(viewport)!=0)viewport.BringToFront();
  if(active.view.Parent==viewport&&viewport.Controls.GetChildIndex(active.view)!=(pop.Visible?1:0)){
   active.view.BringToFront();if(pop.Visible)pop.BringToFront();
  }
 }
 void WindowAction(string key){
  if(key=="min"){WindowState=FormWindowState.Minimized;return;}
  if(key=="max"){WindowState=WindowState==FormWindowState.Maximized?FormWindowState.Normal:FormWindowState.Maximized;Draw();return;}
  if(key=="exit"){BeginInvoke(new Action(Close));return;}
  if(key.Length==2&&key[0]=='r'&&key[1]>='1'&&key[1]<='8'&&WindowState==FormWindowState.Normal&&!full){
   ReleaseCapture();SendMessage(Handle,0x112,(IntPtr)(0xF000+key[1]-'0'),IntPtr.Zero);
  }
 }
}
