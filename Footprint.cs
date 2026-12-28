using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
public static class Footprint {
 // PROCESS_MEMORY_COUNTERS_EX2, with a fallback for older Windows builds.
 [StructLayout(LayoutKind.Sequential)] struct Counters {
  public uint size,faults;
  public UIntPtr peakWs,ws,peakPaged,paged,peakNonPaged,nonPaged,pageFile,peakPageFile,commit,privateWs;
  public ulong sharedCommit;
 }
 [DllImport("psapi.dll")] static extern bool GetProcessMemoryInfo(IntPtr process,ref Counters counters,uint bytes);
 static readonly uint bytes=(uint)Marshal.SizeOf(typeof(Counters));
 public static long PrivateResident(Process process){
  // Zero can be real after a background trim. Detect an untouched EX2 field separately.
  var missing=new UIntPtr(ulong.MaxValue);
  var c=new Counters{size=bytes,privateWs=missing};
  if(!GetProcessMemoryInfo(process.Handle,ref c,bytes)||c.privateWs==missing||c.size<bytes)return -1;
  return (long)c.privateWs.ToUInt64();
 }
}
