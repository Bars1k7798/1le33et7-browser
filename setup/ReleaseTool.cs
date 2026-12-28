using System;
using System.Diagnostics;
using System.Linq;
using System.IO;
using System.Reflection;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Windows.Forms;
using Microsoft.Win32;
class Tool{
 static string dir=AppDomain.CurrentDomain.BaseDirectory;
 static string exe=Path.Combine(dir,"1le33et7.exe");
 static void Sign(string source,string file){
  var ver=AssemblyName.GetAssemblyName(Path.Combine(source,"1le33et7.exe")).Version;
  using(var memory=new MemoryStream()){
   using(var zip=new ZipArchive(memory,ZipArchiveMode.Create,true)){
    foreach(string f in Release.files)zip.CreateEntryFromFile(Path.Combine(source,f),f);
    using(var w=new StreamWriter(zip.CreateEntry("version").Open()))w.Write(ver);
   }
   byte[] data=memory.ToArray();
   using(var key=CngKey.Open("1le33et7-v11-Publisher"))
   using(var rsa=new RSACng(key))File.WriteAllBytes(file,rsa.SignData(data,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1).Concat(data).ToArray());
  }
 }
 static int Main(string[] args){
  try{
#if PUBLISH
   Sign(args[0],args[1]);Console.WriteLine(Release.Verify(args[1],null));return 0;
#else
   bool trial=args.Length==1&&(args[0]=="--trial"||args[0]=="--trial-back");
   string inbox=trial?dir:Release.inbox;
   bool rollback=trial&&args[0]=="--trial-back"||!trial&&args.Length==2&&args[0]=="--rollback";
   if(!trial&&(args.Length!=2||(!rollback&&args[0]!="--apply")))return 2;
   string work=Path.Combine(dir,"staging-"+Guid.NewGuid().ToString("N"));
   string pack=Path.Combine(inbox,rollback?"previous.leet":"next.leet");
   try{
    string version=Release.Verify(pack,work);
    if(AssemblyName.GetAssemblyName(Path.Combine(work,"1le33et7.exe")).Version.ToString()!=version)throw new InvalidDataException();
    if(!rollback&&Version.Parse(version)<=AssemblyName.GetAssemblyName(exe).Version)return 3;
    if(!trial){
     try{using(var p=Process.GetProcessById(int.Parse(args[1])))if(!p.WaitForExit(60000))return 4;}catch(ArgumentException){}
    }
    var backup=Path.Combine(work,"old");
    foreach(var f in Release.files){var b=Path.Combine(backup,f);Directory.CreateDirectory(Path.GetDirectoryName(b));File.Copy(Path.Combine(dir,f),b);}
    try{
     foreach(var f in Release.files)File.Copy(Path.Combine(work,f),Path.Combine(dir,f),true);
     if(!trial&&string.Equals(dir.TrimEnd('\\'),Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","1le33et7"),StringComparison.OrdinalIgnoreCase))
      Registry.SetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Uninstall\1le33et7","DisplayVersion",version);
     if(!trial){
      var current=Path.Combine(inbox,"current.leet");var previous=Path.Combine(inbox,"previous.leet");
      if(!rollback&&File.Exists(current)&&Release.Verify(current,null)==AssemblyName.GetAssemblyName(Path.Combine(backup,"1le33et7.exe")).Version.ToString())File.Copy(current,previous,true);
      File.Copy(pack,current,true);
      if(!rollback)File.Delete(pack);
     }
    }catch{foreach(var f in Release.files)File.Copy(Path.Combine(backup,f),Path.Combine(dir,f),true);throw;}
   }finally{if(Directory.Exists(work))Directory.Delete(work,true);}
   if(!trial)Process.Start(exe);
   return 0;
#endif
  }catch(Exception e){
#if PUBLISH
   Console.WriteLine(e);
#else
   if(!args.Any(x=>x.StartsWith("--trial")))MessageBox.Show(e.Message,"Update failed");
#endif
   return 1;}
 }
}
