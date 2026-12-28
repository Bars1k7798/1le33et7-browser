using System;
using System.IO;

// Packed ASCII hosts. Slots refer to a length byte followed by the exact DNS name.
// Probe using suffixes, never accept a hash hit without comparing the full name.
sealed class ThreatIndex {
 readonly int[] slots;
 readonly byte[] names;
 int cursor=1;
 public int Count { get; private set; }
 public ThreatIndex(int count,int size){
  int capacity=8;
  while(capacity<count*2)capacity*=2;
  slots=new int[capacity];names=new byte[size+1];
 }
 static uint Step(uint h,char c){return unchecked((h^(uint)c)*16777619u);}
 int Locate(string host,int start,uint hash){
  int slot=(int)(hash&(uint)(slots.Length-1)),n=host.Length-start;
  for(int probes=0;probes<slots.Length;probes++){
   int pos=slots[slot];if(pos==0)return slot;
   if(names[pos]==n){
    int i=0;while(i<n&&names[pos+1+i]==host[start+i])i++;
    if(i==n)return slot;
   }
   slot=(slot+1)&(slots.Length-1);
  }
  throw new InvalidDataException();
 }
 public void Add(string name){
  if(name.Length>253||name.IndexOf('.')<1||Uri.CheckHostName(name)!=UriHostNameType.Dns)throw new InvalidDataException();
  uint hash=2166136261;
  for(int i=name.Length-1;i>=0;i--){
   if(name[i]>127)throw new InvalidDataException();
   hash=Step(hash,name[i]);
  }
  int slot=Locate(name,0,hash);
  if(slots[slot]!=0)return;
  if(cursor+name.Length>=names.Length||Count>=slots.Length/2)throw new InvalidDataException();
  slots[slot]=cursor;names[cursor++]=(byte)name.Length;
  foreach(char c in name)names[cursor++]=(byte)c;
  Count++;
 }
 public bool Matches(string host){
  if(Count==0)return false;
  uint hash=2166136261;bool dot=false;
  for(int i=host.Length-1;i>=0;i--){
   char ch=host[i];if(ch=='.')dot=true;
   hash=Step(hash,ch);
   if(dot&&(i==0||host[i-1]=='.')&&slots[Locate(host,i,hash)]!=0)return true;
  }
  return false;
 }
 public static ThreatIndex Read(TextReader reader,int size){
  if(size<1||size>8000000)throw new InvalidDataException();
  string line=reader.ReadLine();
  if(line==null||!line.StartsWith("# Title: HaGeZi's Threat Intelligence Feeds",StringComparison.Ordinal))throw new InvalidDataException();
  const string prefix="# Number of entries: ";
  int expected=0;ThreatIndex index=null;
  while((line=reader.ReadLine())!=null){
   if(line.StartsWith(prefix,StringComparison.Ordinal)){
    if(index!=null||!int.TryParse(line.Substring(prefix.Length),out expected)||expected<1000||expected>300000)throw new InvalidDataException();
    index=new ThreatIndex(expected,size);
   }else if(line.StartsWith("*.",StringComparison.Ordinal)){
    if(index==null)throw new InvalidDataException();
    index.Add(line.Substring(2).Trim().ToLowerInvariant());
   }
  }
  if(index==null||index.Count!=expected)throw new InvalidDataException();
  return index;
 }
}
