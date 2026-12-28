using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;
partial class Browser{
 Tab partner;
 readonly Label paneOrigin=new Label{AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft,Visible=false,UseMnemonic=false,Cursor=Cursors.Hand};
 readonly Button exitPane=new Button{Text="×",Visible=false,FlatStyle=FlatStyle.Flat,TabStop=false,AccessibleName="Exit split view"};
 readonly Panel divider=new Panel{BackColor=Color.FromArgb(118,126,143),Cursor=Cursors.VSplit,Visible=false};
 double ratio=.5;
 bool draggingSplit;
 readonly Dictionary<string,string> thumbnails=new Dictionary<string,string>();
 readonly Queue<string> recentShots=new Queue<string>();
 readonly HashSet<string> folded=new HashSet<string>();
 Rectangle occluded;
 void PrepareViews(){
  viewport.Controls.AddRange(new Control[]{divider,paneOrigin,exitPane});
  exitPane.FlatAppearance.BorderSize=0;exitPane.Click+=(s,e)=>EndSplit();
  paneOrigin.Click+=(s,e)=>{if(partner!=null)SelectTab(partner);};
  divider.MouseDown+=(s,e)=>{draggingSplit=true;divider.Capture=true;};
  divider.MouseMove+=(s,e)=>{if(draggingSplit&&divider.Capture){ratio=Math.Max(.23,Math.Min(.77,viewport.PointToClient(Cursor.Position).X/(double)Math.Max(1,viewport.Width)));LayoutPage();}};
  divider.MouseUp+=(s,e)=>{draggingSplit=divider.Capture=false;};
  divider.DoubleClick+=(s,e)=>{ratio=.5;LayoutPage();};
 }
 void ClipOverlay(string v){
  var box=json.Deserialize<int[]>(v);
  occluded=box!=null&&box.Length==4?new Rectangle(box[0],box[1],box[2],box[3]):Rectangle.Empty;
  ApplyClip();
 }
 void ApplyClip(){
  if(occluded.IsEmpty){if(viewport.Region!=null)viewport.Region=null;return;}
  float f=ui.DeviceDpi/96f;
  var r=Rectangle.Ceiling(new RectangleF(occluded.X*f-viewport.Left,occluded.Y*f-viewport.Top,occluded.Width*f,occluded.Height*f));r.Inflate(2,2);
  var region=new Region(viewport.ClientRectangle);region.Exclude(r);viewport.Region=region;
 }
 void EndSplit(){
  if(partner==null)return;
  if(partner!=active&&partner.view!=null)partner.view.Visible=false;
  partner=null;divider.Visible=paneOrigin.Visible=exitPane.Visible=false;Draw();
 }
 void Split(Tab other){
  if(other==null||other==active||other==floating||active==floating||active.view==null||!Web(other.url)){Notify("Choose two separate website tabs.");return;}
  EndSplit();Panel("");partner=other;
  if(other.view==null)NavigateTab(other,other.url);
  if(other.api!=null&&other.api.IsSuspended)other.api.Resume();
  other.sleeping=false;TargetMemory(other,false);SetNight(other);LayoutPage();Draw();
 }
 void PaneLayout(Rectangle page){
  bool both=partner!=null&&partner!=active&&partner.view!=null&&!partner.view.IsDisposed&&!full;
  divider.Visible=paneOrigin.Visible=exitPane.Visible=both;
  if(both){
   int x=(int)(viewport.Width*ratio);
   int h=(int)Math.Round(28*ui.DeviceDpi/96.0);
   var right=new Rectangle(x+3,h,Math.Max(1,viewport.Width-x-3),Math.Max(1,page.Height-h));
   bool light=state.Get("layout","original")=="classic";
   paneOrigin.BackColor=exitPane.BackColor=light?Color.FromArgb(238,242,248):Color.FromArgb(30,28,33);
   paneOrigin.ForeColor=exitPane.ForeColor=light?Color.FromArgb(36,48,64):Color.Gainsboro;
   paneOrigin.SetBounds(right.Left,0,Math.Max(1,right.Width-h),h);exitPane.SetBounds(viewport.Width-h,0,h,h);
   var u=Web(partner.url)?new Uri(partner.url):null;
   paneOrigin.Text="   ⇄    "+(u==null?"Loading":u.Scheme+"://"+u.IdnHost+(u.IsDefaultPort?"":":"+u.Port));
   if(partner.view.Bounds!=right)partner.view.Bounds=right;
   partner.view.Visible=true;divider.SetBounds(x-3,0,6,page.Height);
   page.Width=Math.Max(1,x-3-page.X);
  }
  if(active.view.Bounds!=page)active.view.Bounds=page;
 }
 bool previewPending;
 async void PrepareThumb(Tab t){
  if(priv||!state.On("previews")||active!=t)return;
  var generation=t.navigationId;var sourceView=t.view;
  await Task.Delay(650);
  if(!ending&&active==t&& t.view==sourceView&&generation==t.navigationId&&!thumbnails.ContainsKey(t.id))Preview(t);
 }
 async void Preview(Tab t){
  if(previewPending||priv||!state.On("previews")||t==null||!tabs.Contains(t)||t.previewTaking||t.api==null||t.loading||t.sleeping||t==floating||!t.view.Visible||!Web(t.url))return;
  if(thumbnails.ContainsKey(t.id)&&(DateTime.UtcNow-t.previewAt).TotalSeconds<6)return;
  if((DateTime.UtcNow-t.visit).TotalMilliseconds<450)return;
  previewPending=t.previewTaking=true;
  try{
   var url=t.url;var generation=t.navigationId;var sourceView=t.view;
   using(var buf=new MemoryStream()){
    await t.api.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Jpeg,buf);
    if(ending||!state.On("previews")||!tabs.Contains(t)||url!=t.url||t.view!=sourceView||generation!=t.navigationId||buf.Length==0)return;
    buf.Position=0;
    using(var image=Image.FromStream(buf))
    using(var tile=new Bitmap(image,280,Math.Max(1,Math.Min(210,(int)(280.0*image.Height/image.Width)))))
    using(var target=new MemoryStream()){
     tile.Save(target,System.Drawing.Imaging.ImageFormat.Jpeg);
     if(!thumbnails.ContainsKey(t.id))recentShots.Enqueue(t.id);
     t.previewAt=DateTime.UtcNow;thumbnails[t.id]=Convert.ToBase64String(target.ToArray());
     while(recentShots.Count>18)thumbnails.Remove(recentShots.Dequeue());
    }
   }
  }catch(Exception e){Log("Preview "+e.Message);}finally{previewPending=t.previewTaking=false;}
 }
 void ShowPreview(string id){
  string data;
  if(priv||!state.On("previews")||!thumbnails.TryGetValue(id,out data))return;
  ui.CoreWebView2.PostWebMessageAsJson(json.Serialize(new{kind="thumb",id,data}));
 }
 void Group(Tab t,string name,string colour){
  if(t==null)return;
  name=name.Trim();if(name.Length>32||name.Any(Char.IsControl))throw new Exception("Choose a shorter group name.");
  t.band=name;
  if(name!=""){
   foreach(var x in tabs.Where(x=>x.band==name))x.tint=colour;
   folded.Remove(name);
   var last=tabs.LastOrDefault(x=>x!=t&&x.band==name&&x.pinned==t.pinned);
   if(last!=null){tabs.Remove(t);tabs.Insert(tabs.IndexOf(last)+1,t);}
  }
  Draw();Save();
 }
 void Collect(Tab t){
  Panel("groups");
  ui.CoreWebView2.PostWebMessageAsJson(json.Serialize(new{kind="groupTarget",id=t.id}));
 }
 async Task<byte[]> Shot(bool entire){
  var c=active.api;if(c==null||active==floating)throw new Exception("Select a loaded page.");
  if(!entire)using(var s=new MemoryStream()){await c.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,s);return s.ToArray();}
  var metrics=json.Deserialize<Dictionary<string,object>>(await c.CallDevToolsProtocolMethodAsync("Page.getLayoutMetrics","{}"));
  var size=(Dictionary<string,object>)metrics["cssContentSize"];
  int width=(int)Math.Ceiling(Convert.ToDouble(size["width"])),height=(int)Math.Ceiling(Convert.ToDouble(size["height"]));
  if(width>16000||height>30000||width*(long)height>36000000)throw new Exception("Page too large. Capture a region instead.");
  string result=await c.CallDevToolsProtocolMethodAsync("Page.captureScreenshot",json.Serialize(new{format="png",captureBeyondViewport=true,clip=new{x=0,y=0,width,height,scale=1}}));
  var parser=new System.Web.Script.Serialization.JavaScriptSerializer{MaxJsonLength=180000000};
  return Convert.FromBase64String(parser.Deserialize<Dictionary<string,string>>(result)["data"]);
 }
 async Task CapturePage(string mode){
  Panel("");await Task.Delay(300);if(ending)return;
  byte[] png=await Shot(mode=="full");
  using(var input=new MemoryStream(png))
  using(var img=new Bitmap(input))
  using(var select=new AreaPicker(img))
  using(var save=new SaveFileDialog{Title="Save page capture",FileName="leet-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".png",Filter="PNG image|*.png",DefaultExt="png",RestoreDirectory=true}){
   if(mode=="region"&&select.ShowDialog(this)!=DialogResult.OK)return;
   if(save.ShowDialog(this)!=DialogResult.OK)return;
   if(mode=="region")using(var crop=img.Clone(select.Selected,img.PixelFormat))crop.Save(save.FileName,System.Drawing.Imaging.ImageFormat.Png);
   else File.WriteAllBytes(save.FileName,png);
   Notify("Screenshot saved");
  }
 }
}
sealed class AreaPicker:Form{
 public Rectangle Selected;
 Point start;bool selecting;
 public AreaPicker(Bitmap source){
  Text="Drag to capture a region   ·   Esc to cancel";StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;
  var desk=Screen.FromPoint(Cursor.Position).WorkingArea;double scale=Math.Min(1,Math.Min(.88*desk.Width/source.Width,.80*desk.Height/source.Height));
  ClientSize=new Size((int)(source.Width*scale),(int)(source.Height*scale));DoubleBuffered=true;Cursor=Cursors.Cross;
  KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)Close();};
  MouseDown+=(s,e)=>{start=e.Location;selecting=true;};
  MouseMove+=(s,e)=>{if(selecting){Selected=Rectangle.Intersect(ClientRectangle,Rectangle.FromLTRB(Math.Min(start.X,e.X),Math.Min(start.Y,e.Y),Math.Max(start.X,e.X),Math.Max(start.Y,e.Y)));Invalidate();}};
  Paint+=(s,e)=>{e.Graphics.DrawImage(source,ClientRectangle);if(Selected.Width>0){e.Graphics.ExcludeClip(Selected);using(var b=new SolidBrush(Color.FromArgb(140,0,0,0)))e.Graphics.FillRectangle(b,ClientRectangle);e.Graphics.ResetClip();e.Graphics.DrawRectangle(Pens.White,Selected);}};
  MouseUp+=(s,e)=>{selecting=false;if(Selected.Width<3||Selected.Height<3)return;
   Selected=Rectangle.Intersect(new Rectangle(Point.Empty,source.Size),Rectangle.Round(new RectangleF(Selected.X*source.Width/(float)ClientSize.Width,Selected.Y*source.Height/(float)ClientSize.Height,Selected.Width*source.Width/(float)ClientSize.Width,Selected.Height*source.Height/(float)ClientSize.Height)));DialogResult=DialogResult.OK;};
 }
}
