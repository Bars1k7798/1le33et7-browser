using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

// A small premultiplied-alpha surface follows the particle rather than repainting the desktop.
sealed class Orb : Form {
 const int W=480;
 protected override bool ShowWithoutActivation {get{return true;}}
 protected override CreateParams CreateParams {get{var p=base.CreateParams;p.ExStyle|=0x80000|0x20|0x8000000|0x80;return p;}}
 public Orb(){FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;StartPosition=FormStartPosition.Manual;Bounds=new Rectangle(-5000,-5000,W,W);}
 static PointF PathAt(Point a,Point b,double x){
  x=Math.Max(0,Math.Min(1,x));double t=x*x*(3-2*x);
  double lift=Math.Min(205,Math.Max(42,Math.Abs(b.X-a.X)*.19));
  return new PointF((float)(a.X+(b.X-a.X)*t+Math.Sin(t*Math.PI)*42),(float)(a.Y+(b.Y-a.Y)*t-lift*4*t*(1-t)));
 }
 static void Glow(Graphics g,float x,float y,float r,Color color){
  using(var path=new GraphicsPath()){
   path.AddEllipse(x-r,y-r,2*r,2*r);
   using(var brush=new PathGradientBrush(path)){
    brush.CenterColor=color;brush.SurroundColors=new[]{Color.FromArgb(0,color)};
    g.FillPath(brush,path);
   }
  }
 }
 // Pre-rasterize the radial gradients once per flight. Only positions,
 // opacity and sprite sizes change as the particle moves.
 sealed class Sprites:IDisposable {
  readonly Bitmap[] images=new Bitmap[42];
  public Sprites(){
   try{
    for(int i=1;i<=38;i++)Bake(i,40,Color.FromArgb((int)(135*(1-i/38.0)),182,195,211));
    Bake(39,180,Color.FromArgb(107,163,177,200));
    Bake(40,88,Color.FromArgb(245,225,231,242));
    Bake(41,40,Color.White);
   }catch{Dispose();throw;}
  }
  void Bake(int index,int side,Color color){
   var image=images[index]=new Bitmap(side,side,PixelFormat.Format32bppPArgb);
   using(var g=Graphics.FromImage(image))Glow(g,side/2,side/2,side/2-1,color);
  }
  public void Draw(Graphics g,int index,float x,float y,float r){
   g.DrawImage(images[index],x-r,y-r,2*r,2*r);
  }
  public void Dispose(){foreach(var image in images)if(image!=null)image.Dispose();}
 }
 public async Task Fly(Point source,Point target,bool reverse,Func<bool> valid){
  Point a=reverse?target:source,b=reverse?source:target;
  var clock=Stopwatch.StartNew();int frames=0;Show();
  try{
   using(var glow=new Sprites())
   using(var surface=new LayerSurface(new Size(W,W)))
   using(var g=Graphics.FromImage(surface.Image)){
    g.SmoothingMode=SmoothingMode.AntiAlias;
    g.InterpolationMode=InterpolationMode.Bilinear;
    clock.Restart();
    while(valid()&&!IsDisposed){
     double u=Math.Min(1,clock.Elapsed.TotalMilliseconds/830.0);
     double t=reverse?1-u:u;
     PointF center=PathAt(a,b,t);
     g.ResetTransform();g.Clear(Color.Transparent);g.TranslateTransform(W/2,W/2);
     double fade=Math.Min(1,Math.Min(u*7,(1-u)*7));
     float r=(float)(13+6*Math.Sin(Math.PI*u)+2*Math.Sin(u*21));
     for(int i=38;i>0;i--){
      double f=i/38.0;
      PointF at=PathAt(a,b,t+(reverse?1:-1)*.153*f);
      float x=at.X-center.X,y=at.Y-center.Y;
      double theta=7*u+f*10;
      float jitter=(float)(Math.Sin(theta)*f*16);
      glow.Draw(g,i,x+jitter,y-jitter,r*(1-(float)f*.76f));
      if(i%2==0)using(var pin=new SolidBrush(Color.FromArgb((int)(200*(1-f)),241,246,255)))g.FillEllipse(pin,x-jitter*2,y+jitter*2,2,2);
     }
     glow.Draw(g,39,0,0,r*4.6f);
     glow.Draw(g,40,0,0,r*2.15f);
     for(int j=0;j<3;j++){
      var save=g.Save();g.RotateTransform((float)(t*390+j*60));
      using(var pen=new Pen(Color.FromArgb(170,224,232,245),1.25f))g.DrawArc(pen,-r*1.7f,-r*.74f,r*3.4f,r*1.48f,25+j*100,237);
      g.Restore(save);
     }
     using(var core=new SolidBrush(Color.FromArgb(252,255,255,255)))g.FillEllipse(core,-r*.58f,-r*.58f,r*1.16f,r*1.16f);
     glow.Draw(g,41,-2,-2,r*.92f);
     double scatter=u<.5?Math.Max(0,1-u*3.5):Math.Max(0,(u-.72)*3.57);
     for(int i=0;i<32;i++){
      double angle=i*2.39996+t*4,dist=r+9+7*Math.Sin(i+u*12)+scatter*(39+i%9*7);
      float x=(float)(Math.Cos(angle)*dist),y=(float)(Math.Sin(angle)*dist);
      using(var pen=new Pen(Color.FromArgb(130+i%6*20,226,234,248),.9f+i%3*.45f))g.DrawLine(pen,x,y,x*1.12f,y*1.12f);
     }
     if(scatter>0)using(var pen=new Pen(Color.FromArgb(149,218,228,244),1.4f)){
      float ring=(float)(26+92*scatter);g.DrawEllipse(pen,-ring,-ring,2*ring,2*ring);
     }
     g.Flush();
     var pos=new Point((int)center.X-W/2,(int)center.Y-W/2);
     surface.Show(Handle,pos,(byte)(255*fade));
     frames++;
     if(u>=1)break;
     await Task.Delay(9);
    }
   }
  }finally{if(!IsDisposed)Hide();}
  Frames=frames;
 }
 public int Frames;
}
