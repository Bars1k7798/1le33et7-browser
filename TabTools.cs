using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using Microsoft.Web.WebView2.Core;

partial class Browser {
 async void SendIcon(Tab t,CoreWebView2 c){
  if(ending||!Web(t.url)||t.api!=c)return;
  var source=new Uri(t.url).GetLeftPart(UriPartial.Authority);
  int generation=++t.iconGeneration;
  try{
   await System.Threading.Tasks.Task.Delay(100);
   if(ending||t.api!=c||generation!=t.iconGeneration||string.IsNullOrEmpty(c.FaviconUri))return;
   using(var stream=await c.GetFaviconAsync(CoreWebView2FaviconImageFormat.Png)){
    if(stream==null||ending||t.api!=c||generation!=t.iconGeneration||!Web(t.url)||source!=new Uri(t.url).GetLeftPart(UriPartial.Authority))return;
    using(var buffer=new MemoryStream()){
    stream.CopyTo(buffer);buffer.Position=0;
    using(var image=Image.FromStream(buffer))
    using(var icon=new Bitmap(image,24,24))
    using(var data=new MemoryStream()){
     icon.Save(data,System.Drawing.Imaging.ImageFormat.Png);
     ui.CoreWebView2.PostWebMessageAsJson(json.Serialize(new{kind="siteIcon",source,id=t.id,png=Convert.ToBase64String(data.ToArray())}));
    }
   }}
  }catch(Exception e){Log("Icon unavailable "+e.ToString());}
 }
 void InsertNext(Tab t,string url){
  var tab=new Tab{url=url};tabs.Insert(Math.Max(tabs.IndexOf(t)+1,tabs.Count(x=>x.pinned)),tab);SelectTab(tab);Save();
 }
 void CloseRange(Tab keep,bool right){
  var closing=tabs.Where((x,i)=>x!=keep&&!x.pinned&&x!=floating&&x.downloads==0&&!x.capture&&(!right||i>tabs.IndexOf(keep))).ToList();
  if(closing.Count==0)return;
  if(MessageBox.Show(this,"Close "+closing.Count+" tabs? Unsaved changes may be lost.\nPinned tabs, downloads, capture and PiP stay open.","Close tabs",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
  if(closing.Contains(active))SelectTab(keep);
  closing.Reverse();foreach(var x in closing)if(tabs.Contains(x))CloseTab(x);
 }
 void ShowTabMenu(Tab t){
  if(t==null)return;
  var menu=new ContextMenuStrip{ShowImageMargin=false,Font=new Font("Segoe UI",10)};
  if(state.Get("layout","original")!="classic"){menu.BackColor=Color.FromArgb(32,29,33);menu.ForeColor=Color.White;menu.RenderMode=ToolStripRenderMode.System;}
  Action<string,Action,bool> add=(title,run,ok)=>{
   var item=menu.Items.Add(title);item.Enabled=ok;item.Padding=new Padding(8,4,10,4);
   item.Click+=(s,e)=>BeginInvoke(new Action(()=>{if(!ending&&tabs.Contains(t))try{run();}catch(Exception ex){Notify(ex.Message);}}));
  };
  Action<string> dispatch=async name=>{try{await Command(new Dictionary<string,string>{{"a",name},{"v",name=="undo"?"":tabs.IndexOf(t).ToString()}});}catch(Exception e){Notify(e.Message);}};
  add("New tab to the right",()=>InsertNext(t,""),true);
  add("Duplicate",()=>InsertNext(t,t.url),true);
  add("Move to new window",()=>DetachTab(t),t!=floating&&!t.loading&&!t.capture&&t.downloads==0);
  add("Tab group…",()=>Collect(t),true);
  add("Split with current tab",()=>Split(t),active!=t&&Web(t.url)&&active.api!=null);
  if(partner!=null)add("Exit split view",EndSplit,true);
  add("Reload",()=>{if(t.api!=null)t.api.Reload();else NavigateTab(t,t.url);},Web(t.url)&&!t.sleeping&&t!=floating);
  add("Copy link",()=>Clipboard.SetText(t.url),Web(t.url));
  menu.Items.Add(new ToolStripSeparator());
  add(t.pinned?"Unpin":"Pin",()=>dispatch("pin"),true);
  add(t.muted?"Unmute":"Mute",()=>dispatch("mute"),t.api!=null);
  add("Mute other tabs",()=>{foreach(var other in tabs.Where(z=>z!=t&&z.api!=null))other.api.IsMuted=other.muted=true;Draw();Save();},tabs.Any(z=>z!=t&&z.api!=null&&!z.muted));
  add("Sleep tab",()=>dispatch("sleep"),t!=active&&!t.pinned&&!t.sleeping&&t.api!=null);
  add("Find a tab     Ctrl+Shift+A",()=>Panel("tabs"),true);
  menu.Items.Add(new ToolStripSeparator());
  add("Close other tabs",()=>CloseRange(t,false),tabs.Any(z=>z!=t&&!z.pinned));
  add("Close tabs to the right",()=>CloseRange(t,true),tabs.Skip(tabs.IndexOf(t)+1).Any(z=>!z.pinned));
  add("Reopen closed tab",()=>dispatch("undo"),state.closed.Count>0);
  add("Close tab",()=>CloseTab(t),true);
  menu.Closed+=(s,e)=>BeginInvoke(new Action(menu.Dispose));
  menu.Show(Cursor.Position);
 }
}
