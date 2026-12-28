using Microsoft.Win32;
using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Collections.Generic;
[assembly:AssemblyProduct("1le33et7 Desktop")]
[assembly:AssemblyVersion("17.0.2.0")]
[assembly:AssemblyTitle("1le33et7 Setup")]
class Installer {
 const string App="1le33et7",Handler="LeetBrowser.Url.10";
 const string Client=@"Software\Clients\StartMenuInternet\1le33et7";
 const string Caps=Client+@"\Capabilities";
 const string Entry=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\1le33et7";
 const string Reg=@"Software\RegisteredApplications", Prog=@"Software\Classes\"+Handler;
 static readonly string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs",App);
 static readonly string exe=Path.Combine(folder,App+".exe"),remove=Path.Combine(folder,"Remove.exe");
 static readonly string link=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),App+".lnk");
 static readonly string[] files={"1le33et7.exe","Microsoft.Web.WebView2.Core.dll","Microsoft.Web.WebView2.WinForms.dll","WebView2Loader.dll","LeetCore.dll","LeetGuard.dll","Brave-LICENSE.txt","WebView2-LICENSE.txt","ThirdParty-LICENSE.txt","LICENSE","OFL.txt","cinzel-OFL.txt","geist-OFL.txt","grenzegotisch-OFL.txt","README.txt",@"ui\shell.html",@"ui\shell.js",@"ui\cinzel.ttf",@"ui\geist.ttf",@"ui\gothic.ttf",@"ui\grenzegotisch.ttf",@"ui\rose.png",@"ui\leet.png","Remove.exe","Update.exe"};
 [DllImport("shell32.dll")] static extern void SHChangeNotify(int evt,uint flags,IntPtr a,IntPtr b);
 static string Quote(string path){return "\""+path+"\"";}
 static string Value(string path,string name){
  using(var k=Registry.CurrentUser.OpenSubKey(path))return k==null?null:k.GetValue(name) as string;
 }
 static void Write(string key,string name,object value){
  using(var k=Registry.CurrentUser.CreateSubKey(key))k.SetValue(name,value);
 }
 static void Register(){
  Write(Prog,"",App+" web link");Write(Prog,"URL Protocol","");
  Write(Prog+@"\DefaultIcon","",Quote(exe)+",0");
  Write(Prog+@"\shell\open\command","",Quote(exe)+" --open \"%1\"");
  Write(Prog+@"\Application","ApplicationName",App);
  Write(Prog+@"\Application","ApplicationIcon",Quote(exe)+",0");
  Write(Client,"",App);Write(Client+@"\DefaultIcon","",Quote(exe)+",0");
  Write(Client+@"\shell\open\command","",Quote(exe));
  Write(Caps,"ApplicationName",App);Write(Caps,"ApplicationDescription","Browse HTTP and HTTPS links in 1le33et7.");
  Write(Caps,"ApplicationIcon",Quote(exe)+",0");
  Write(Caps+@"\Startmenu","StartMenuInternet",App);
  foreach(var protocol in new[]{"http","https"})Write(Caps+@"\URLAssociations",protocol,Handler);
  Write(Reg,App,Caps);
  Write(Entry,"DisplayName",App+" Browser");Write(Entry,"DisplayVersion","17.0.2");
  Write(Entry,"DisplayIcon",Quote(exe)+",0");Write(Entry,"InstallLocation",folder);
  Write(Entry,"UninstallString",Quote(remove)+" --uninstall");Write(Entry,"NoModify",1);Write(Entry,"NoRepair",1);
  Write(Entry,"EstimatedSize",(int)(files.Sum(f=>new FileInfo(Path.Combine(folder,f)).Length)/1024));
  dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
  dynamic shortcut=shell.CreateShortcut(link);
  shortcut.TargetPath=exe;shortcut.WorkingDirectory=folder;shortcut.IconLocation=exe+",0";shortcut.Description="1le33et7 Browser";shortcut.Save();
  SHChangeNotify(0x08000000,0,IntPtr.Zero,IntPtr.Zero);
 }
 static void Unregister(){
  if(Value(Reg,App)==Caps)using(var k=Registry.CurrentUser.OpenSubKey(Reg,true))k.DeleteValue(App,false);
  foreach(string key in new[]{Client,Prog,Entry})Registry.CurrentUser.DeleteSubKeyTree(key,false);
  if(File.Exists(link)){
   dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
   dynamic shortcut=shell.CreateShortcut(link);
   if(string.Equals((string)shortcut.TargetPath,exe,StringComparison.OrdinalIgnoreCase))File.Delete(link);
  }
  SHChangeNotify(0x08000000,0,IntPtr.Zero,IntPtr.Zero);
 }
 static void CheckPath(string path){
  if(Directory.Exists(path)&&(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException("Choose an installation without redirected directories.");
 }
 static void Install(){
  if(Directory.Exists(folder)||File.Exists(link)||Value(Reg,App)!=null||new[]{Client,Prog,Entry}.Any(path=>{using(var k=Registry.CurrentUser.OpenSubKey(path))return k!=null;}))
   throw new IOException("A previous installation or shortcut exists. Remove the existing installed copy through Windows Settings before reinstalling. Browser data will be preserved.");
  var asm=Assembly.GetExecutingAssembly();string work=folder+"."+Guid.NewGuid().ToString("N");
  bool moved=false;
  try{
   Directory.CreateDirectory(Path.Combine(work,"ui"));
   foreach(var f in files){
    using(var src=asm.GetManifestResourceStream("package."+Path.GetFileName(f))){
     if(src==null)throw new IOException("Installer is missing "+f);
     using(var output=new FileStream(Path.Combine(work,f),FileMode.CreateNew))src.CopyTo(output);
    }
   }
   Directory.Move(work,folder);moved=true;Register();
  }catch{
   if(moved){Unregister();RemoveFiles(folder,false);}
   else if(Directory.Exists(work))RemoveFiles(work,false);
   throw;
  }
 }
 static void RemoveFiles(string root,bool self){
  CheckPath(root);CheckPath(Path.Combine(root,"ui"));
  foreach(var f in files){
   string path=Path.Combine(root,f);
   if(self&&path==remove){
    string retired=Path.Combine(Path.GetTempPath(),"1le33et7-"+Guid.NewGuid().ToString("N")+".tmp");
    File.Move(remove,retired);
   }else File.Delete(path);
  }
  foreach(var dir in new[]{Path.Combine(root,"ui"),root})
   if(Directory.Exists(dir)&&!Directory.EnumerateFileSystemEntries(dir).Any())Directory.Delete(dir);
 }
 static void Uninstall(){
  if(Value(Entry,"InstallLocation")!=folder||!string.Equals(Application.ExecutablePath,remove,StringComparison.OrdinalIgnoreCase))
   throw new IOException("Use Windows Installed apps to remove the registered browser.");
  if(Process.GetProcessesByName(App).Any(p=>{try{return string.Equals(p.MainModule.FileName,exe,StringComparison.OrdinalIgnoreCase);}catch{return true;}}))
   throw new IOException("Close 1le33et7 before uninstalling.");
  RemoveFiles(folder,true);Unregister();
 }
 static bool Confirm(bool removing){
  using(var w=new Form{Text="1le33et7",Font=new Font("Segoe UI",10),BackColor=Color.FromArgb(22,20,24),ForeColor=Color.White,ClientSize=new Size(530,275),StartPosition=FormStartPosition.CenterScreen,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){
   w.Controls.Add(new Label{Text=removing?"Uninstall 1le33et7":"Install 1le33et7",Font=new Font("Segoe UI Semibold",21),AutoSize=true,Location=new Point(24,22)});
   w.Controls.Add(new Label{Text=removing?"The app, Start menu shortcut and browser registration will be removed. Your bookmarks, settings, site data and downloaded files will stay on this PC.":"Windows 11   /   Public Beta 1.1   /   Current user only\n\nAdds a Start menu shortcut and lists 1le33et7 in Default apps. Your current browser stays the default.\n\n"+folder,Bounds=new Rectangle(29,78,475,132)});
   var yes=new Button{Text=removing?"Uninstall":"Install",FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(246,197,214),ForeColor=Color.Black,Bounds=new Rectangle(379,216,122,37),DialogResult=DialogResult.OK};
   var no=new Button{Text="Cancel",FlatStyle=FlatStyle.Flat,Bounds=new Rectangle(257,216,110,37),DialogResult=DialogResult.Cancel};
   w.Controls.AddRange(new Control[]{yes,no});w.CancelButton=no;w.AcceptButton=removing?no:yes;
   return w.ShowDialog()==DialogResult.OK;
  }
 }
 [STAThread] static int Main(string[] args){
  bool quiet=args.Contains("--quiet"),uninstall=args.Contains("--uninstall");
  Application.EnableVisualStyles();
  try{
   if(!quiet&&!Confirm(uninstall))return 2;
   if(uninstall)Uninstall();else Install();
   if(!quiet)MessageBox.Show(uninstall?"1le33et7 has been removed.":"Installation complete. Open 1le33et7 from Start.",App);
   return 0;
  }catch(Exception ex){if(!quiet)MessageBox.Show(ex.Message,App);else Console.Error.WriteLine(ex);return 1;}
 }
}
