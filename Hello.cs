using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Diagnostics;
partial class Browser{
 [DllImport("webauthn.dll",ExactSpelling=true)]
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 static extern int WebAuthNIsUserVerifyingPlatformAuthenticatorAvailable([MarshalAs(UnmanagedType.Bool)]out bool available);
 string helloStatus="Checking Windows Hello…";
 bool helloBusy;
 static string PlatformStatus(){
  try{
   bool ok;
   if(WebAuthNIsUserVerifyingPlatformAuthenticatorAvailable(out ok)==0)
    return ok?"Device authenticator available":"Device authenticator unavailable · Check Windows Hello setup";
  }catch(DllNotFoundException){}catch(EntryPointNotFoundException){}
  return "Could not check the Windows authenticator";
 }
 async void RefreshHello(){
  if(helloBusy)return;
  helloBusy=true;helloStatus="Checking Windows Hello…";
  try{helloStatus=await Task.Run(()=>PlatformStatus());}
  catch(Exception){helloStatus="Windows Hello status unavailable";}
  finally{helloBusy=false;if(!ending&&panel=="passkeys")Draw();}
 }
 void HelloAction(string command){
  if(panel!="passkeys")return;
  if(command=="refresh"){RefreshHello();Draw();return;}
  if(command!="manage"&&command!="setup")return;
  Process.Start(new ProcessStartInfo(command=="manage"?"ms-settings:passkeys":"ms-settings:signinoptions"){UseShellExecute=true});
 }
}
