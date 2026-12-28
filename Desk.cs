using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Web.WebView2.Core;
partial class Browser{
 readonly List<string> alerts=new List<string>();
 void Alert(CoreWebView2NotificationReceivedEventArgs e){
  if(priv||!state.On("alerts")||!e.SenderOrigin.StartsWith("https://",StringComparison.OrdinalIgnoreCase)){
   e.Handled=true;e.Notification.ReportClosed();return;
  }
  string msg=DisplayName(e.Notification.Title+"  "+e.Notification.Body);
  alerts.Insert(0,new Uri(e.SenderOrigin).Authority+" · "+msg.Substring(0,Math.Min(240,msg.Length)));
  if(alerts.Count>30)alerts.RemoveAt(30);
  if(test){e.Handled=true;e.Notification.ReportShown();e.Notification.ReportClosed();}
  Draw(); // Leave native click, dismiss and accessibility handling to WebView2.
 }
 Form Utility(string name){
  return new Form{Text=name+"   /   .leet",Icon=Icon,StartPosition=FormStartPosition.CenterParent,Size=new Size(850,740),MinimumSize=new Size(475,350),Font=new Font("Segoe UI",10)};
 }
 static Button Tool(FlowLayoutPanel row,string label,Action act){
  var b=new Button{Text=label,AutoSize=true,FlatStyle=FlatStyle.System};row.Controls.Add(b);b.Click+=(s,e)=>{try{act();}catch(Exception x){MessageBox.Show(x.Message);}};return b;
 }
 const string articleJS=@"(()=>{const root=document.querySelector('article,[role=article]')||document.querySelector('main,[role=main]')||document.body;
 const ps=[...root.querySelectorAll('h1,h2,h3,p,blockquote,pre,li')].filter(n=>!n.closest('nav,aside,footer,form,[hidden],[aria-hidden=true]')&&!n.querySelector('p,li')&&n.getClientRects().length);
 return (ps.length?ps.map(n=>n.innerText.trim()).filter(Boolean).join('\n\n'):root.innerText).slice(0,350000)})()";
 async Task Reader(){
  var t=active;var c=t.api;if(c==null||!Web(t.url)){Notify("Open an article first");return;}
  var url=t.url;var text=json.Deserialize<string>(await c.ExecuteScriptAsync(articleJS));
  if(t!=active||t.url!=url||ending)return;
  if(string.IsNullOrWhiteSpace(text)){Notify("No article text available");return;}
  Panel("");
  using(var f=Utility("Reader · "+new Uri(url).IdnHost)){
   var row=new FlowLayoutPanel{Dock=DockStyle.Top,Height=46,Padding=new Padding(5)};
   var area=new RichTextBox{Dock=DockStyle.Fill,ReadOnly=true,DetectUrls=false,BorderStyle=BorderStyle.None,Text=text};
   var wrap=new Panel{Dock=DockStyle.Fill,Padding=new Padding(42,22,42,18)};wrap.Controls.Add(area);
   f.Controls.Add(wrap);f.Controls.Add(row);
   int size=17;bool night=state.Get("layout","original")!="classic";
   Action style=()=>{area.Font=new Font("Georgia",size);wrap.BackColor=area.BackColor=night?Color.FromArgb(25,24,27):Color.FloralWhite;area.ForeColor=night?Color.WhiteSmoke:Color.FromArgb(36,32,28);};
   Tool(row,"A−",()=>{size=Math.Max(11,size-2);style();});Tool(row,"A+",()=>{size=Math.Min(35,size+2);style();});Tool(row,"Light / dark",()=>{night=!night;style();});
   var query=new TextBox{Width=130};row.Controls.Add(query);
   Tool(row,"Find next",()=>{if(query.Text.Length>0&&area.Find(query.Text,area.SelectionStart+area.SelectionLength,RichTextBoxFinds.None)<0)area.Find(query.Text);area.Focus();});
   style();f.ShowDialog(this);
  }
 }
 async Task Pdf(bool export){
  using(var d=export?(FileDialog)new SaveFileDialog{OverwritePrompt=true}:new OpenFileDialog{CheckFileExists=true}){
   d.Filter="PDF document|*.pdf";d.DefaultExt="pdf";d.RestoreDirectory=true;
   var c=active.api;if(export&&c==null){Notify("Open a page first");return;}
   if(d.ShowDialog(this)!=DialogResult.OK)return;
   string path=d.FileName;
   if(!path.EndsWith(".pdf",StringComparison.OrdinalIgnoreCase)||new Uri(path).IsUnc)throw new IOException("Choose a local PDF");
   Panel("");
   if(export){Notify(await c.PrintToPdfAsync(path)?"PDF saved":"Could not export PDF");return;}
   OpenPdfWindow(path);
  }
 }
 Form OpenPdfWindow(string path){
  var f=Utility("PDF · "+Path.GetFileName(path));
  var view=new WebView2{Dock=DockStyle.Fill,AllowExternalDrop=false};
  var row=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,Padding=new Padding(5),Enabled=false};
  f.Controls.Add(view);f.Controls.Add(row);
  var page=new NumericUpDown{Minimum=1,Maximum=999999,Width=75,AccessibleName="PDF page"};
  row.Controls.Add(page);
  Tool(row,"Go to page",()=>view.CoreWebView2.Navigate(new Uri(path).AbsoluteUri+"#page="+page.Value));
  Tool(row,"Zoom −",()=>view.ZoomFactor=Math.Max(.25,view.ZoomFactor/1.2));
  Tool(row,"100%",()=>view.ZoomFactor=1);
  Tool(row,"Zoom +",()=>view.ZoomFactor=Math.Min(5,view.ZoomFactor*1.2));
  Tool(row,"Print",()=>view.CoreWebView2.ShowPrintUI(CoreWebView2PrintDialogKind.Browser));
  Tool(row,"Full screen",()=>{
   bool fullPdf=f.FormBorderStyle==FormBorderStyle.None;
   f.WindowState=FormWindowState.Normal;f.FormBorderStyle=fullPdf?FormBorderStyle.Sizable:FormBorderStyle.None;
   if(!fullPdf)f.WindowState=FormWindowState.Maximized;
  });
  Tool(row,"Close",f.Close);
  f.KeyPreview=true;f.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape&&f.FormBorderStyle==FormBorderStyle.None){f.WindowState=FormWindowState.Normal;f.FormBorderStyle=FormBorderStyle.Sizable;}};
  f.Shown+=async(s,e)=>{
   try{await LoadDocument(view,path);if(!f.IsDisposed)row.Enabled=true;}
   catch(Exception x){if(!f.IsDisposed){Notify(x.Message);f.Close();}}
  };
  f.Show(this);return f;
 }
 async Task LoadDocument(WebView2 view,string path){
  using(var input=File.OpenRead(path)){
   var head=new byte[5];if(input.Read(head,0,5)!=5||System.Text.Encoding.ASCII.GetString(head)!="%PDF-")throw new IOException("Invalid PDF header");
  }
      var opts=env.CreateCoreWebView2ControllerOptions();opts.ProfileName="Documents";opts.IsInPrivateModeEnabled=true;
      await view.EnsureCoreWebView2Async(env,opts);var api=view.CoreWebView2;
      api.Profile.IsPasswordAutosaveEnabled=false;api.Profile.IsGeneralAutofillEnabled=false;
      api.Settings.IsWebMessageEnabled=false;api.Settings.AreHostObjectsAllowed=false;api.Settings.IsScriptEnabled=false;
      api.NewWindowRequested+=(a,b)=>b.Handled=true;api.LaunchingExternalUriScheme+=(a,b)=>b.Cancel=true;
      api.PermissionRequested+=(a,b)=>b.State=CoreWebView2PermissionState.Deny;
      string uri=new Uri(path).AbsoluteUri;
      api.NavigationStarting+=(a,b)=>b.Cancel=b.Uri.Split('#')[0]!=uri;
      api.Navigate(uri);
 }
}
