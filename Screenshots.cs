#if SCREENSHOTS
using System.IO;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;
partial class Browser{
 async Task Screenshots(){
  foreach(string style in new[]{"original","classic"}){
   state.prefs["layout"]=style;
   Panel("");Draw();await Task.Delay(1500);
   using(var f=File.Create(Path.Combine(app,style+".jpg")))await ui.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Jpeg,f);
  }
  Close();
 }
}
#endif
