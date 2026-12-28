using System;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;
partial class Browser{
 async Task TestPasskeys(CoreWebView2 c){
  if(!test||c.Source!="https://testsite.invalid/test.html")throw new InvalidOperationException();
  await c.ExecuteScriptAsync("window.testHello='waiting'; PublicKeyCredential.isUserVerifyingPlatformAuthenticatorAvailable().then(x=>window.testHello=x)");
  for(int i=0;i<40&&await c.ExecuteScriptAsync("window.testHello")=="\"waiting\"";i++)await Task.Delay(100);
  Log("WebAuthn platform available "+await c.ExecuteScriptAsync("window.testHello"));
  await c.CallDevToolsProtocolMethodAsync("WebAuthn.enable","{}");
  var added=await c.CallDevToolsProtocolMethodAsync("WebAuthn.addVirtualAuthenticator",@"{""options"":{""protocol"":""ctap2"",""transport"":""internal"",""hasResidentKey"":true,""hasUserVerification"":true,""isUserVerified"":true,""automaticPresenceSimulation"":true}}");
  if(!added.Contains("authenticatorId"))throw new Exception("Missing virtual device");
  await c.ExecuteScriptAsync(@"window.testResult='waiting';(async()=>{
    const bytes=()=>crypto.getRandomValues(new Uint8Array(32));
    const key=await navigator.credentials.create({publicKey:{challenge:bytes(),rp:{name:'Local test'},user:{id:bytes(),name:'fixture',displayName:'Fixture'},pubKeyCredParams:[{type:'public-key',alg:-7}],authenticatorSelection:{residentKey:'required',userVerification:'required',authenticatorAttachment:'platform'},timeout:8000}});
    const sign=await navigator.credentials.get({publicKey:{challenge:bytes(),allowCredentials:[{type:'public-key',id:key.rawId}],userVerification:'required',timeout:8000}});
    window.testResult=key.id===sign.id&&sign.response.signature.byteLength>0;
  })().catch(e=>window.testResult=e.name)");
  string result="";
  for(int i=0;i<100;i++){await Task.Delay(120);result=await c.ExecuteScriptAsync("window.testResult");if(result!="\"waiting\"")break;}
  await c.CallDevToolsProtocolMethodAsync("WebAuthn.disable","{}");
  Check(result=="true","virtual passkey registration and assertion "+result);
 }
}
