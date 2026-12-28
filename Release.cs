using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.IO.Compression;
static class Release{
 public static readonly string[] files={"1le33et7.exe","ui/shell.html","ui/shell.js","ui/leet.png","README.txt"};
 public static readonly string inbox=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"1le33et7Desktop","Updates");
 public static string Verify(string file,string dest){
  if(new FileInfo(file).Length>24000000)throw new IOException("Package too large");
  byte[] bytes=File.ReadAllBytes(file);
  if(bytes.Length<=384)throw new InvalidDataException();
  using(var key=CngKey.Import(Convert.FromBase64String(ReleaseKey.Public),CngKeyBlobFormat.GenericPublicBlob))
  using(var rsa=new RSACng(key)){
   if(!rsa.VerifyData(bytes.Skip(384).ToArray(),bytes.Take(384).ToArray(),HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1))throw new InvalidDataException("Invalid package signature");
  }
  using(var mem=new MemoryStream(bytes.Skip(384).ToArray()))
  using(var zip=new ZipArchive(mem,ZipArchiveMode.Read)){
   foreach(string f in files){
    var entry=zip.GetEntry(f);if(entry==null||entry.Length>16000000)throw new InvalidDataException();
    if(dest!=null){string path=Path.Combine(dest,f);Directory.CreateDirectory(Path.GetDirectoryName(path));entry.ExtractToFile(path);}
   }
   using(var reader=new StreamReader(zip.GetEntry("version").Open()))return Version.Parse(reader.ReadToEnd().Trim()).ToString();
  }
 }
}
