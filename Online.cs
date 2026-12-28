using System;
using System.Net;
using System.IO;
using System.Reflection;
partial class Browser{
 static bool ValidFeed(string value){
  Uri u;return value!=null&&value.Length<=2048&&Uri.TryCreate(value,UriKind.Absolute,out u)&&u.Scheme=="https"&&u.UserInfo==""&&u.Fragment==""&&!u.IsLoopback&&u.HostNameType==UriHostNameType.Dns;
 }
 static string FetchSigned(string source,string candidate){
  string temp=candidate+"."+Guid.NewGuid().ToString("N");
  try{
   for(int hop=0;hop<5;hop++){
    if(!ValidFeed(source))throw new IOException("HTTPS release URL required");
    var req=(HttpWebRequest)WebRequest.Create(source);req.AllowAutoRedirect=false;req.Timeout=12000;req.ReadWriteTimeout=12000;req.UserAgent="leet-update/12";
    using(var resp=(HttpWebResponse)req.GetResponse()){
     if((int)resp.StatusCode>=300&&(int)resp.StatusCode<400){source=new Uri(req.RequestUri,resp.Headers["Location"]).AbsoluteUri;continue;}
     if(resp.StatusCode!=HttpStatusCode.OK||resp.ContentLength>24000000)throw new IOException("Invalid response");
     using(var input=resp.GetResponseStream())using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write)){
      var clock=System.Diagnostics.Stopwatch.StartNew();byte[] buf=new byte[65536];int n;
      while((n=input.Read(buf,0,buf.Length))>0){if(output.Length+n>24000000||clock.Elapsed.TotalSeconds>60)throw new IOException("Update limit exceeded");output.Write(buf,0,n);}
     }
    }
    var v=Version.Parse(Release.Verify(temp,null));
    if(v<=Assembly.GetExecutingAssembly().GetName().Version)return "Already current";
    if(File.Exists(candidate))return "Pending release preserved";
    File.Move(temp,candidate);return "Downloaded "+v;
   }
   throw new IOException("Too many redirects");
  }finally{if(File.Exists(temp))File.Delete(temp);}
 }
}
