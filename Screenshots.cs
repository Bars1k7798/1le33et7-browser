#if SCREENSHOTS
using System.IO;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;
partial class Browser{
 async Task Screenshots(){
  foreach(string style in new[]{"original","classic"}){
   state.prefs["layout"]=style;
   Panel("");Draw();await Task.Delay(1500);
   Check(await ui.ExecuteScriptAsync(@"(()=>{if(matchMedia('(forced-colors: active)').matches||document.body.classList.contains('contrast'))return true;for(const selector of ['#query','#address','#ai','#nav [data-panel=menu]','#links button']){const el=document.querySelector(selector);if(!el||el.disabled)continue;el.focus();if(document.activeElement!==el)return false;const css=getComputedStyle(el);if(css.outlineStyle!=='none'||css.boxShadow!=='none')return false;}document.querySelector('#query').focus();return true;})()")=="true","No rectangular focus outline in "+style);

   using(var f=File.Create(Path.Combine(app,style+".jpg")))await ui.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Jpeg,f);
  }
  Close();
 }
}
#endif
