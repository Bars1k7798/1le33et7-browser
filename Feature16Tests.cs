using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.WinForms;
partial class Browser{
 async Task TestEmergency(){
  try{
   Check(priv&&safe&&panel=="emergency"&&state.session.Count==0&&normal==null,"clean safe window");
   string before=File.ReadAllText(file);
   ReadSavedPages();await Task.Delay(350);
   Check(tabs.Count>1&&tabs.All(x=>x.api==null),"recovered links unloaded");
   stabilityMode=true;
   var t=tabs.First(x=>Domain(x.url)=="stability.invalid");
   SelectTab(t);await WaitFixture(t);
   Check(t.api.Profile.IsInPrivateModeEnabled&&normal==null,"safe site isolation");
   FlushProfile();Check(before==File.ReadAllText(file),"regular profile unchanged");
   Log("PASS");
  }catch(Exception e){Log(e.ToString());}finally{Close();}
 }
 async Task Test16(){
  Check(Target("http://example.org/")=="http://example.org/","HTTP remains supported");
  Check(!SafeDefaults().On("motion")&&!SafeDefaults().On("autoUpdates"),"safe preferences");
  var draft=active;var api=draft.api;
  var second=new Browser(false);
  try{
   second.Show();for(int i=0;i<120&&(!second.ready||second.active==null);i++)await Task.Delay(100);
   Check(second.ready,"second window");
   await Task.Delay(400);
   await ui.ExecuteScriptAsync("(()=>{const e=new DragEvent('dragstart',{bubbles:true,dataTransfer:new DataTransfer()});document.querySelector('.tab.current').dispatchEvent(e)})()");
   await Task.Delay(300);Check(movingTab==draft,"drag started");
   await second.ui.ExecuteScriptAsync("(()=>{let d=new DataTransfer();d.setData('text/plain','leet-tab-"+draft.id+"');document.querySelector('#strip').dispatchEvent(new DragEvent('drop',{bubbles:true,dataTransfer:d}))})()");
   await Task.Delay(450);
   Check(second.active==draft&&draft.api==api&&draft.owner==second&&!tabs.Contains(draft),"drag transfer keeps live view");
   Check(await api.ExecuteScriptAsync("document.querySelector('#draft').value==='keep this'")=="true","draft preserved on transfer");
   second.TransferTab(draft,this,"");await Task.Delay(300);
   Check(active==draft&&draft.api==api&&draft.view.Parent==viewport,"return transfer");
  }finally{second.Close();}
  Panel("diagnose");await Task.Delay(300);
  Check(await ui.ExecuteScriptAsync("document.querySelector('#drawer').textContent.includes('WebView2')")=="true","diagnostic drawer");
  Compatibility(draft);await Task.Delay(450);await WaitFixture(draft);
  Check(draft.compatibilityHost=="stability.invalid"&&!draft.shield,"temporary site test");
  Compatibility(draft);await Task.Delay(450);await WaitFixture(draft);
  Check(draft.compatibilityHost==""&&draft.shield,"original filters restored");
  Panel("dns");await InspectDns();await Task.Delay(180);
  Check(!dnsInfo.StartsWith("Checking")&&await ui.ExecuteScriptAsync("document.querySelector('#drawer').textContent.includes('Windows DNS')")=="true","DNS panel");
  Check(!dnsInfo.Contains("unavailable"),"Windows DNS status read");
  Panel("");var path=Path.Combine(root,"document16.pdf");
  if(File.Exists(path))File.Delete(path);
  Check(await api.PrintToPdfAsync(path),"create test PDF");
  using(var f=OpenPdfWindow(path)){
   var v=f.Controls.OfType<WebView2>().First();var row=f.Controls.OfType<FlowLayoutPanel>().First();
   for(int i=0;i<100&&(!row.Enabled||v.Source==null);i++)await Task.Delay(100);
   await Task.Delay(700);
   Check(v.Source!=null&&v.Source.IsFile&&v.CoreWebView2.Profile.IsInPrivateModeEnabled&&!v.CoreWebView2.Settings.IsWebMessageEnabled,"isolated document");
   var buttons=row.Controls.OfType<Button>().ToArray();
   buttons[3].PerformClick();await Task.Delay(180);Check(v.ZoomFactor>1,"PDF zoom");
   buttons[2].PerformClick();buttons[0].PerformClick();await Task.Delay(350);
   Check(v.Source.Fragment=="#page=1","PDF page jump URI");
   f.Close();
  }
  Panel("emergency");await Task.Delay(260);
  Check(await ui.ExecuteScriptAsync("document.querySelector('#drawer').textContent.includes('safe mode')")=="true","emergency panel");
 }
}
