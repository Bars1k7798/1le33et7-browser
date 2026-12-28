using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.IO.Compression;
using System.Threading.Tasks;
using System.Collections.Generic;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
partial class Browser {
 static string ExtensionRoot {get{return Path.Combine(root,"Extensions10");}}
 WebView2 manager;
 bool extensionBusy;
 async Task<CoreWebView2Profile> ExtensionProfile(){
  if(priv)throw new Exception("Extensions disabled here.");
  if(active.api!=null)return active.api.Profile;
  if(manager==null){manager=new WebView2{Visible=false,Size=new Size(1,1)};Controls.Add(manager);}
  var m=manager;await m.EnsureCoreWebView2Async(env);
  if(m.IsDisposed||ending)throw new OperationCanceledException();
  Apply(m.CoreWebView2);
  m.CoreWebView2.Settings.IsWebMessageEnabled=false;m.CoreWebView2.Settings.AreHostObjectsAllowed=false;
  return m.CoreWebView2.Profile;
 }
 void CloseManager(){if(manager!=null){manager.Dispose();manager=null;}}
 async Task ListExtensions(){
  var p=await ExtensionProfile();extensions=(await p.GetBrowserExtensionsAsync()).ToList();
  if(ending||panel!="extensions")return;
  ui.CoreWebView2.PostWebMessageAsJson(json.Serialize(new{kind="extensions",items=extensions.Select(x=>new{id=x.Id,name=x.Name,on=x.IsEnabled,popup=state.actions.ContainsKey(x.Id)})}));
 }
 static string SafeChild(string rootPath,string relative){
  if(string.IsNullOrWhiteSpace(relative)||Path.IsPathRooted(relative)||relative.IndexOf(':')>=0||relative.Any(Char.IsControl))throw new InvalidDataException("Invalid package path.");
  string path=Path.GetFullPath(Path.Combine(rootPath,relative));
  if(!path.StartsWith(Path.GetFullPath(rootPath)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Package path is outside the extension.");
  return path;
 }
 static void UnzipExtension(string archive,string dir){
  using(var zip=ZipFile.OpenRead(archive)){
   if(zip.Entries.Count>4000)throw new InvalidDataException("Package has too many files.");
   long left=64*1024*1024;
   foreach(var entry in zip.Entries){
    var path=SafeChild(dir,entry.FullName);
    if(entry.Name=="")continue;
    if(entry.Length>left)throw new InvalidDataException("Extension exceeds 64 MiB.");
    Directory.CreateDirectory(Path.GetDirectoryName(path));
    using(var input=entry.Open())using(var output=new FileStream(path,FileMode.CreateNew)){
     var buf=new byte[32768];int n;
     while((n=input.Read(buf,0,buf.Length))>0){
      left-=n;if(left<0)throw new InvalidDataException("Extension exceeds 64 MiB.");output.Write(buf,0,n);
     }
    }
   }
  }
 }
 static string PopupPath(object manifest,string folder){
  var path=Field(manifest,"action","default_popup") as string??Field(manifest,"browser_action","default_popup") as string;
  if(string.IsNullOrEmpty(path))return "";
  path=path.TrimStart('/');if(path.IndexOfAny(new[]{'?','#','\\','%'})>=0||path.Split('/').Contains(".."))return "";
  return File.Exists(SafeChild(folder,path))?path:"";
 }
 async Task ExtensionCommand(string action,string id){
  if(extensionBusy||panel!="extensions"||priv)return;
  extensionBusy=true;string staging=null;
  try{
   var p=await ExtensionProfile();
   if(action=="ext"||action=="zip"){
    string folder;
    if(action=="ext"){
     using(var f=new FolderBrowserDialog{Description="Select a trusted folder with manifest.json",ShowNewFolderButton=false}){
      if(f.ShowDialog(this)!=DialogResult.OK)return;folder=f.SelectedPath;
     }
    }else{
     using(var z=new OpenFileDialog{Filter="Extension package|*.zip",RestoreDirectory=true}){
      if(z.ShowDialog(this)!=DialogResult.OK)return;
      string archive=z.FileName;
      staging=Path.Combine(ExtensionRoot,Guid.NewGuid().ToString("N"));Directory.CreateDirectory(staging);
      var dest=staging;await Task.Run(()=>UnzipExtension(archive,dest));
      if(ending)return;
      folder=dest;
      if(!File.Exists(Path.Combine(folder,"manifest.json"))){
       var sub=Directory.GetDirectories(folder);if(sub.Length==1)folder=sub[0];
      }
     }
    }
    var manifest=json.DeserializeObject(Limited(Path.Combine(folder,"manifest.json"),512000));
    var path=PopupPath(manifest,folder);
    string info=string.Join(", ",new[]{"permissions","host_permissions","optional_permissions"}.SelectMany(k=>Field(manifest,k) as object[]??new object[0]).Take(14));
    string name=DisplayName((Field(manifest,"name") as string??"Extension").Trim());
    if(MessageBox.Show(this,"Install "+name.Substring(0,Math.Min(name.Length,100))+"?"+Environment.NewLine+
     "Declared permissions (partial)   "+DisplayName(info.Substring(0,Math.Min(420,info.Length)))+
     "\n\nExtensions may read and change pages. Only install packages from a trusted source.","Review extension",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
    var added=await p.AddBrowserExtensionAsync(folder);staging=null;
    state.actions.Remove(added.Id);if(path!="")state.actions[added.Id]=path;Save();
   }else{
    var x=extensions.SingleOrDefault(a=>a.Id==id);if(x==null)return;
    if(action=="toggleext")await x.EnableAsync(!x.IsEnabled);
    if(action=="removeext"&&MessageBox.Show(this,"Remove "+x.Name+"?","Extensions",MessageBoxButtons.YesNo)==DialogResult.Yes){
     await x.RemoveAsync();state.actions.Remove(id);Save();
    }
    if(action=="popup"&&x.IsEnabled&&state.actions.ContainsKey(id)){await ShowAction(x,state.actions[id]);return;}
   }
   await ListExtensions();
  }finally{
   extensionBusy=false;
   if(staging!=null)try{Directory.Delete(staging,true);}catch(IOException){}
  }
 }
 async Task<Form> ShowAction(CoreWebView2BrowserExtension extension,string path){
  if(!extension.IsEnabled||priv)throw new InvalidOperationException();
  var target=new Uri("chrome-extension://"+extension.Id+"/" +path);
  if(target.Scheme!="chrome-extension"||target.Host!=extension.Id)throw new InvalidDataException();
  var frame=new Form{Text=extension.Name+" · Extension",ShowInTaskbar=false,Size=new Size(410,510),MinimumSize=new Size(260,200),StartPosition=FormStartPosition.Manual,MaximizeBox=false,MinimizeBox=false};
  frame.Location=PointToScreen(new Point(Math.Max(0,Width-frame.Width-20),85));
  var v=new WebView2{Dock=DockStyle.Fill};frame.Controls.Add(v);frame.Show(this);
  try{
   await v.EnsureCoreWebView2Async(env);var c=v.CoreWebView2;
   Apply(c);
   c.Settings.AreHostObjectsAllowed=false;c.Settings.IsWebMessageEnabled=false;c.Settings.IsReputationCheckingRequired=true;
   c.PermissionRequested+=(s,e)=>e.State=CoreWebView2PermissionState.Deny;
   c.LaunchingExternalUriScheme+=(s,e)=>e.Cancel=true;
   c.DownloadStarting+=(s,e)=>e.Cancel=true;
   c.NewWindowRequested+=(s,e)=>{e.Handled=true;if(e.IsUserInitiated&&Web(e.Uri))New(e.Uri);};
   c.NavigationStarting+=(s,e)=>{Uri u;if(!Uri.TryCreate(e.Uri,UriKind.Absolute,out u)||u.Scheme!=target.Scheme||u.Host!=extension.Id){e.Cancel=true;if(e.IsUserInitiated&&Web(e.Uri))New(e.Uri);}};
   c.NavigationCompleted+=(s,e)=>{if(!e.IsSuccess){Log("Popup "+e.WebErrorStatus);Notify("This popup is incompatible with this runtime.");frame.Close();}};
   c.WindowCloseRequested+=(s,e)=>frame.Close();
   c.Navigate(target.AbsoluteUri);
   return frame;
  }catch{frame.Dispose();throw;}
 }
}
