using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Text.RegularExpressions;
using System.Net;
partial class Browser {
 static bool LocalFolder(string dir){
  return dir!=null&&Regex.IsMatch(dir,@"^[A-Za-z]:[\\/]")&&Directory.Exists(dir);
 }
 static object Field(object o,params string[] keys){
  foreach(var key in keys){var map=o as Dictionary<string,object>;if(map==null||!map.TryGetValue(key,out o))return null;}
  return o;
 }
 static string Limited(string f,int limit){
  var info=new FileInfo(f);
  if(info.Length>limit)throw new IOException("File too large. Try a smaller export.");
  return File.ReadAllText(f);
 }
 class Migration {
  public List<Link> links=new List<Link>();
  public Dictionary<string,string> settings=new Dictionary<string,string>();
  public HashSet<string> seen=new HashSet<string>();
  public void Add(string u,string title,string folder){
   if(u==null||u.Length>8192||!Web(u))return;
   u=new Uri(u).AbsoluteUri;
   if(!seen.Add(u))return;
   if(links.Count>=5000)throw new IOException("Choose an export with at most 5,000 new bookmarks.");
   if(string.IsNullOrEmpty(title))title=u;
   links.Add(new Link{url=u,name=title.Substring(0,Math.Min(220,title.Length)),folder=folder.Substring(0,Math.Min(250,folder.Length))});
  }
  public void Tree(object node,string folder,int depth){
   if(node==null||depth>32)return;
   string title=Field(node,"name") as string;
   var children=Field(node,"children") as object[];
   if(children==null){Add(Field(node,"url") as string,title,folder);return;}
   foreach(var c in children)Tree(c,folder+(String.IsNullOrEmpty(title)?"":" / "+title),depth+1);
  }
  public void ReadProfile(string dir,string source){
   var b=Path.Combine(dir,"Bookmarks");var p=Path.Combine(dir,"Preferences");
   if(File.Exists(b)){
    var roots=Field(json.DeserializeObject(Limited(b,15000000)),"roots") as Dictionary<string,object>;
    if(roots!=null)foreach(var item in roots.Values)Tree(item,source,0);
   }
   if(!File.Exists(p))return;
   var prefs=json.DeserializeObject(Limited(p,15000000));
   var home=Field(prefs,"homepage") as string;
   if(Web(home)&&!true.Equals(Field(prefs,"homepage_is_newtabpage")))settings["home"]=home;
   var dirName=Field(prefs,"download","default_directory") as string;
   if(LocalFolder(dirName))settings["downloadDir"]=dirName;
   var provider=Field(prefs,"default_search_provider_data","template_url_data");
   string address=Field(provider,"url") as string??Field(prefs,"default_search_provider","search_url") as string;
   string key=Field(provider,"keyword") as string;
   var host=Web(address)?new Uri(address).IdnHost:key;
   if(host==null)return;
   host=host.ToLowerInvariant().Replace("www.","");
   if(host=="bing.com"||host=="google.com"||host=="duckduckgo.com")settings["search"]=host=="duckduckgo.com"?"duck":host.Split('.')[0];
  }
  public void Html(string text){
   var names=new List<string>{"Imported"};string folder="";
   var tokens=Regex.Matches(text,@"<H3\b[^>]*>(.*?)</H3>|<(/?)DL\b[^>]*>|<A\s+[^>]*?\bHREF\s*=\s*[""']([^""']+)[""'][^>]*>(.*?)</A>",RegexOptions.IgnoreCase|RegexOptions.Singleline,TimeSpan.FromSeconds(2));
   foreach(Match m in tokens){
    if(m.Groups[1].Success)folder=WebUtility.HtmlDecode(m.Groups[1].Value);
    else if(m.Groups[3].Success)Add(WebUtility.HtmlDecode(m.Groups[3].Value),WebUtility.HtmlDecode(m.Groups[4].Value),string.Join(" / ",names.Where(n=>n!="")));
    else if(m.Groups[2].Value=="/"){if(names.Count>1)names.RemoveAt(names.Count-1);}
    else {if(names.Count>32)throw new Exception("Too many nested folders.");names.Add(folder);folder="";}
   }
  }
 }
 Migration Plan(){var m=new Migration();foreach(var b in state.bookmarks)m.seen.Add(b.url);return m;}
 void ImportHtml(){
  if(priv)return;
  using(var picker=new OpenFileDialog{Filter="Bookmarks HTML|*.html;*.htm",RestoreDirectory=true}){
   if(picker.ShowDialog(this)!=DialogResult.OK)return;
   var m=Plan();m.Html(Limited(picker.FileName,15000000));Review(m,"HTML file");
  }
 }
 void ImportProfile(string source){
  if(priv||!(source=="Chrome"||source=="Edge"))return;
  var dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),source=="Edge"?@"Microsoft\Edge\User Data":@"Google\Chrome\User Data");
  if(!Directory.Exists(dir)){Notify(source+" profiles not found. Use a bookmarks HTML file.");return;}
  using(var picker=new OpenFileDialog{InitialDirectory=dir,Filter="Profile files|Bookmarks;Preferences",Title="Open Bookmarks or Preferences inside Default or Profile 1, 2…",RestoreDirectory=true}){
   if(picker.ShowDialog(this)!=DialogResult.OK)return;
   string parent=Path.GetDirectoryName(picker.FileName);
   if(!string.Equals(Path.GetDirectoryName(parent),dir,StringComparison.OrdinalIgnoreCase))throw new Exception("Select a local "+source+" profile.");
   var m=Plan();m.ReadProfile(parent,source);Review(m,source+" · "+Path.GetFileName(parent));
  }
 }
 void Review(Migration m,string source){
  if(m.links.Count+m.settings.Count==0){Notify("No new bookmarks or supported settings.");return;}
  using(var form=new Form{Text="Import from "+source,ClientSize=new Size(535,275),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,Font=new Font("Segoe UI",10)}){
   var list=new CheckedListBox{CheckOnClick=true,Bounds=new Rectangle(18,58,499,150),HorizontalScrollbar=true,BorderStyle=BorderStyle.FixedSingle};
   form.Controls.Add(new Label{Text="Choose what to import. Checked settings replace your current choices.",Bounds=new Rectangle(18,14,505,44)});
   var keys=m.settings.Keys.ToList();
   if(m.links.Count>0){keys.Insert(0,"bookmarks");list.Items.Add(m.links.Count+" new bookmarks with folders",true);}
   foreach(var kv in m.settings)list.Items.Add((kv.Key=="downloadDir"?"Download folder":kv.Key=="home"?"Home address":"Search engine")+"   "+kv.Value,false);
   var ok=new Button{Text="Import",Bounds=new Rectangle(310,222,96,34),DialogResult=DialogResult.OK};
   var no=new Button{Text="Cancel",Bounds=new Rectangle(418,222,98,34),DialogResult=DialogResult.Cancel};
   form.Controls.AddRange(new Control[]{list,ok,no});form.CancelButton=no;
   if(form.ShowDialog(this)!=DialogResult.OK)return;
   foreach(int i in list.CheckedIndices){
    var k=keys[i];if(k=="bookmarks")state.bookmarks.AddRange(m.links);else state.prefs[k]=m.settings[k];
   }
   state.bookmarkVersion++;Save();foreach(var w in windows.Where(w=>w.state==state))w.Draw();Notify("Imported "+list.CheckedIndices.Count+" selections.");
  }
 }
}
