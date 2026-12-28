using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;
partial class Browser{
 static bool stabilityMode;
 void Fixture(CoreWebView2 api){
  api.WebResourceRequested+=(s,e)=>{
   if(Domain(e.Request.Uri)!="stability.invalid")return;
   var bytes=System.Text.Encoding.UTF8.GetBytes("<title>Fixture</title><textarea id='draft'></textarea><p>Local test</p>");
   e.Response=env.CreateWebResourceResponse(new MemoryStream(bytes),200,"OK","Content-Type: text/html");
  };
 }
 async Task WaitFixture(Tab tab){
  for(int j=0;j<160;j++){
   if(!tab.loading&&tab.api!=null&&tab.api.Source==tab.url&&await tab.api.ExecuteScriptAsync("!!document.querySelector('#draft')")=="true")return;
   await Task.Delay(50);
  }
  throw new Exception("Test page did not finish loading");
 }
 async Task StabilityChecks(){
  stabilityMode=true;Panel("");
  const string url="https://stability.invalid/";
  New(url+"draft");var draft=active;await WaitFixture(draft);
  await draft.api.ExecuteScriptAsync("document.querySelector('#draft').value='keep this'");
  New(url+"main");var main=active;await WaitFixture(main);
  await Suspend(draft,true);Check(!draft.sleeping,"modified form protected");
  int count=tabs.Count;
  for(int i=0;i<24;i++){
   New(url+"rapid"+i);var closing=active;
   if(i%3==0)await WaitFixture(closing);
   CloseTab(closing);if(active!=main)SelectTab(main);
   await Task.Delay(40);
  }
  Check(tabs.Count==count&&tabs.All(t=>t.view==null||!t.view.IsDisposed),"24 rapid open/close cycles");
  for(int i=0;i<10;i++){Navigate(url+"a"+i);Navigate(url+"b"+i);await WaitFixture(main);}
  Check(main.url==url+"b9"&&!main.loading,"10 overlapping navigation pairs");
  SelectTab(draft);
  await Suspend(main,true);Check(main.sleeping,"idle page suspends");
  SelectTab(main);await WaitFixture(main);
  Check(!main.sleeping&&!main.api.IsSuspended,"sleep and resume");
  Split(draft);await Task.Delay(200);Check(Protected(draft)&&Protected(main),"split view protected");EndSplit();
  SelectTab(main);
  Failure(main,"Simulated page failure");Check(main.failed&&main.view==null,"failure cleanup");
  Navigate(main.url);await WaitFixture(main);Check(!main.failed,"reload after simulated failure");
  SelectTab(draft);
  Check(await draft.api.ExecuteScriptAsync("document.querySelector('#draft').value==='keep this'")=="true","draft preserved across stress");
  FlushProfile();var saved=json.Deserialize<State>(File.ReadAllText(file));
  Check(saved.session.Any(x=>x.url==draft.url)&&saved.session.Any(x=>x.url==main.url),"session persisted");
 }
}
