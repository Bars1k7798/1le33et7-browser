using System;
using System.IO;
using System.Diagnostics;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Reflection;
partial class Browser{
 string updateStatus="Local signed releases";
 bool checking;
 async Task Updates(string command){
  if(priv||checking||test)return;
  checking=true;
  try{
   Directory.CreateDirectory(Release.inbox);
   if(command=="folder"){Process.Start("explorer.exe","\""+Release.inbox+"\"");return;}
   bool rollback=command=="rollback";
   string candidate=Path.Combine(Release.inbox,rollback?"previous.leet":"next.leet");
   string feed=state.Get("releaseUrl","");
   if(!rollback&&feed!=""&&!File.Exists(candidate)){updateStatus="Checking signed releases…";Draw();updateStatus=await Task.Run(()=>FetchSigned(feed,candidate));if(ending||!File.Exists(candidate))return;}
   if(!File.Exists(candidate)){updateStatus=rollback?"No signed backup available":"No pending release";return;}
   string version=await Task.Run(()=>Release.Verify(candidate,null));
   if(!rollback&&Version.Parse(version)<=Assembly.GetExecutingAssembly().GetName().Version){updateStatus="No newer release";return;}
   updateStatus="Verified "+version;
   if(ending||windows.Count!=1||state.transfers.Exists(x=>x.live!=null||x.scanning)){updateStatus+=" · Close other windows and finish downloads first";return;}
   if(MessageBox.Show(this,(rollback?"Roll back to ":"Install ")+version+" and restart? Save edits before continuing. Open URLs can be restored.","Verified release",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
   Process.Start(Path.Combine(app,"Update.exe"),(rollback?"--rollback ":"--apply ")+Process.GetCurrentProcess().Id);
   Close();
  }catch(Exception ex){updateStatus="Update unavailable · "+ex.Message;}finally{checking=false;Draw();}
 }
}
