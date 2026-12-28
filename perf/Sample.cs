using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
class Sample{
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct Entry{
  public uint size,usage,pid;
  public UIntPtr heap;
  public uint module,threads,parent;
  public int priority;
  public uint flags;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)] public string name;
 }
 [DllImport("kernel32.dll")]static extern IntPtr CreateToolhelp32Snapshot(uint flags,uint pid);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern bool Process32FirstW(IntPtr snapshot,ref Entry e);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern bool Process32NextW(IntPtr snapshot,ref Entry e);
 [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr h);
 [DllImport("kernel32.dll")]static extern bool GetProcessTimes(IntPtr handle,out long creation,out long exit,out long kernel,out long user);
 static HashSet<int> Family(int root){
  var kids=new List<Entry>();
  var h=CreateToolhelp32Snapshot(2,0);
  try{
   var e=new Entry{size=(uint)Marshal.SizeOf(typeof(Entry))};
   if(Process32FirstW(h,ref e))do{
    if(e.name.Equals("chrome.exe",StringComparison.OrdinalIgnoreCase)||e.name.Equals("firefox.exe",StringComparison.OrdinalIgnoreCase)||e.name.Equals("opera.exe",StringComparison.OrdinalIgnoreCase)||e.name.Equals("msedge.exe",StringComparison.OrdinalIgnoreCase)||e.name.Equals("msedgewebview2.exe",StringComparison.OrdinalIgnoreCase))kids.Add(e);
   }while(Process32NextW(h,ref e));
  }finally{CloseHandle(h);}
  var group=new HashSet<int>{root};int n;
  do{n=group.Count;foreach(var e in kids)if(group.Contains((int)e.parent))group.Add((int)e.pid);}while(group.Count>n);
  return group;
 }
 public static void Main(string[] args){
  int root=int.Parse(args[0]);
  var ps=new Dictionary<int,Process>();
  var cpu=new Dictionary<int,long>();
  var timer=Stopwatch.StartNew();
  using(var log=new StreamWriter("samples.csv",false,Encoding.ASCII)){
   log.AutoFlush=true;log.WriteLine("ms,privateResidentBytes,commitBytes,cpuTicks,processes,missed");
   for(int i=0;i<=600&&!File.Exists("stop");i++){
    long wait=i*300L-timer.ElapsedMilliseconds;
    if(wait>0)Thread.Sleep((int)wait);
    var live=Family(root);
    long ram=0,commit=0;int missed=0;
    foreach(int id in live){
     try{
      Process p;
      if(!ps.TryGetValue(id,out p)){p=Process.GetProcessById(id);ps.Add(id,p);}
      p.Refresh();long mem=Footprint.PrivateResident(p);
      if(mem<0){missed++;continue;}
      ram+=mem;commit+=p.PrivateMemorySize64;
     }catch{missed++;}
    }
    foreach(var item in ps)try{
     long c,e,k,u;if(GetProcessTimes(item.Value.Handle,out c,out e,out k,out u))cpu[item.Key]=k+u;
    }catch{}
    if(i==0){timer.Restart();File.WriteAllText("go","1");}
    log.WriteLine("{0},{1},{2},{3},{4},{5}",timer.ElapsedMilliseconds,ram,commit,cpu.Values.Sum(),live.Count,missed);
   }
  }
  foreach(var p in ps.Values)p.Dispose();
 }
}
