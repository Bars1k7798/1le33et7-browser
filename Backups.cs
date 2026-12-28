using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using System.Windows.Forms;
partial class Browser{
 static string SnapshotDir{get{return Path.Combine(root,"Recovery17");}}
 static string backupNotice="";
 static DateTime lastBackup;
 static string[] Copies(){
  return Directory.Exists(SnapshotDir)?Directory.GetFiles(SnapshotDir,"*.leetbackup").OrderByDescending(x=>Path.GetFileName(x)).ToArray():new string[0];
 }
 static State DecodeState(string content){
  var s=json.Deserialize<State>(content);
  if(s==null||s.prefs==null||s.bookmarks==null||s.session==null||s.history==null||s.actions==null||s.transfers==null||s.groups==null||s.layouts==null||s.closed==null||
     s.layouts.Any(w=>w==null||w.pages==null||w.pages.Any(l=>l==null))||s.bookmarks.Concat(s.session).Concat(s.history).Concat(s.closed).Any(l=>l==null)||s.transfers.Any(d=>d==null)||s.groups.Values.Any(g=>g==null||g.Any(l=>l==null))||
     !content.Contains("\"bookmarks\"")||!content.Contains("\"prefs\""))throw new InvalidDataException("Profile is incomplete.");
  return s;
 }
 static State ReadCopy(string path){
  if(new FileInfo(path).Length>64000000)throw new IOException("Backup too large");
  return DecodeState(Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(path),null,DataProtectionScope.CurrentUser)));
 }
 static void StoreCopy(State s){
  var copy=new State{bookmarks=s.bookmarks,layouts=s.layouts,session=s.session,groups=s.groups,actions=s.actions,prefs=s.prefs,unclean=true};
  var bytes=ProtectedData.Protect(Encoding.UTF8.GetBytes(json.Serialize(copy)),null,DataProtectionScope.CurrentUser);
  Directory.CreateDirectory(SnapshotDir);
  string dest=Path.Combine(SnapshotDir,DateTime.UtcNow.ToString("yyyyMMddHHmmssfffffff")+"-"+Guid.NewGuid().ToString("N")+".leetbackup");
  try{File.WriteAllBytes(dest+".tmp",bytes);ReadCopy(dest+".tmp");File.Move(dest+".tmp",dest);}
  finally{if(File.Exists(dest+".tmp"))File.Delete(dest+".tmp");}
  lastBackup=DateTime.UtcNow;
  foreach(string old in Copies().Skip(5))File.Delete(old);
 }
 static State LoadProfile(){
  if(File.Exists(file))try{return DecodeState(File.ReadAllText(file));}catch{
   File.Copy(file,file+"."+Guid.NewGuid().ToString("N")+".broken");
  }
  foreach(string name in Copies())try{
   var restored=ReadCopy(name);
   backupNotice="Profile recovered from "+File.GetLastWriteTime(name).ToString("g");return restored;
  }catch{}
  if(File.Exists(file))backupNotice="Profile unreadable. A damaged copy was preserved.";
  return new State();
 }
 object BackupRows(){
  if(priv||panel!="backups")return null;
  return Copies().Select(p=>new{id=Path.GetFileName(p),date=File.GetLastWriteTime(p).ToString("G")}).ToArray();
 }
 void BackupAction(string id){
  if(priv)return;
  if(id=="delete"){
   if(MessageBox.Show(this,"Delete all local recovery snapshots? Automatic snapshots will resume after changes.","Delete snapshots",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
   foreach(var p in Copies())File.Delete(p);
   lastBackup=DateTime.UtcNow;Notify("Snapshots deleted");return;
  }
  Checkpoint(false);
  if(id=="save"){StoreCopy(state);Notify("Verified backup saved");return;}
  string selected=Copies().FirstOrDefault(p=>Path.GetFileName(p)==id);if(selected==null)return;
  var old=ReadCopy(selected);
  if(MessageBox.Show(this,"Replace bookmarks, workspaces, shortcuts and preferences with this snapshot? Current tabs stay open. Saved tabs will be available in session recovery. A backup of your current settings is created first.","Restore backup",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
  StoreCopy(state);
  state.bookmarks=old.bookmarks;state.bookmarkVersion++;state.prefs=old.prefs;state.groups=old.groups;state.actions=old.actions;
  pending=old.layouts;crashed=pending.Count>0;
  foreach(var w in windows.Where(w=>!w.priv)){w.restore=old.session.ToList();foreach(var tab in w.tabs)if(tab.api!=null)w.Apply(tab.api);}
  RefreshSites();FlushProfile();Panel(crashed?"recovery":"backups");Notify("Backup restored. Restart to apply all preferences.");
 }
}
