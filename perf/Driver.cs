using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Threading.Tasks;
partial class Browser{
 async void VisitBatch(){
  try{
   var start=Stopwatch.StartNew();
   File.WriteAllText(Path.Combine(app,"ready"),"1");
   for(int i=1;i<500;i++){
    string name=Path.Combine(app,"cmd"+i);
    while(!File.Exists(name)){if(start.Elapsed.TotalSeconds>240)return;await Task.Delay(10);}
    string[] args=File.ReadAllLines(name);string op=args[0],value=args[1];
    if(op=="stop")return;
    if(op=="open"&&Web(value)){
     if(active.url=="")Navigate(value);else New(value);
    }else if(op=="switch")SelectTab(tabs[int.Parse(value)]);
    else if(op=="close")CloseTab(tabs[int.Parse(value)]);
    else if(op=="one"){var a=tabs[0];SelectTab(a);foreach(var other in tabs.Skip(1).Reverse().ToArray())CloseTab(other);}
    string result="null";
    if(op=="read"||op=="all"){
     var tt=op=="all"?tabs.ToArray():new[]{active};
     var r=await Task.WhenAll(tt.Select(async t=>{
      if(t.api==null)return "null";
      if(t.sleeping)return "{\"sleep\":true}";
      try{return await t.api.ExecuteScriptAsync(File.ReadAllText(Path.Combine(app,"probe.js")));}catch{return "null";}
     }));result="["+string.Join(",",r)+"]";
    }
    File.WriteAllText(name+".tmp",result);File.Move(name+".tmp",name+".out");
   }
  }catch(Exception e){Log(e.ToString());}finally{Close();}
 }
}
