const fs=require('node:fs'),path=require('node:path'),os=require('node:os');
const {execFileSync:run}=require('node:child_process');
const {createHash}=require('node:crypto');
process.chdir(path.join(__dirname,'..'));
const read=p=>fs.readFileSync(p,'utf8');
if(process.argv[2]==='notices'){
 const meta=JSON.parse(run('cargo',['metadata','--format-version','1','--manifest-path','guard/Cargo.toml','--locked','--offline'],{maxBuffer:10_000_000}));
 const output=['Third-party software in 1le33et7 Browser','WebView2 and font terms accompany the installed program. QR code licensing is embedded in ui/shell.js.','Rust dependency sources can be downloaded from the versioned links below. The unmodified adblock crate is covered by MPL 2.0.'];
 for(let p of meta.packages.filter(x=>x.source).sort((a,b)=>a.id.localeCompare(b.id))){
  output.push('',p.name+' '+p.version+' | '+p.license+' | https://crates.io/crates/'+p.name+'/'+p.version);
  const base=path.dirname(p.manifest_path);
  const terms=fs.readdirSync(base).filter(x=>/^(license|copying|notice|unlicense|copyright)/i.test(x)&&fs.statSync(path.join(base,x)).isFile());
  if(!terms.length){
   if(p.name==='flatbuffers')output.push('Copyright Google LLC and FlatBuffers contributors',read('docs/Apache-2.0.txt'));
   else if(p.name==='seahash')output.push(read('LICENSE').replace('2026 1le33et7 Browser contributors','SeaHash contributors, ticki and Tom Almeida'));
   else throw Error('Missing license for '+p.name);
  }
  for(const name of terms)output.push(read(path.join(base,name)));
 }
 fs.writeFileSync('ThirdParty-LICENSE.txt',output.join('\n'));
 console.log('License notices generated');
}else if(process.argv[2]==='restore'){
 const dir=fs.mkdtempSync(path.join(os.tmpdir(),'leet-sdk-'));
 try{
  let zip=path.join(dir,'sdk.zip');
  run('curl.exe',['-fsSL','--retry','2','-o',zip,'https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/1.0.3537.50/microsoft.web.webview2.1.0.3537.50.nupkg']);
  if(createHash('sha256').update(fs.readFileSync(zip)).digest('hex')!=='5ea526bbd728adda0da4d31219267e96460494a427e4894c4e09d9f320f4b9aa')throw Error('WebView2 hash mismatch');
  const files=['lib/net462/Microsoft.Web.WebView2.Core.dll','lib/net462/Microsoft.Web.WebView2.WinForms.dll','runtimes/win-x64/native/WebView2Loader.dll'];
  run('tar.exe',['-xf',zip,'-C',dir,...files]);
  for(let f of files)fs.copyFileSync(path.join(dir,f),path.basename(f));
 }finally{fs.rmSync(dir,{recursive:true,force:true})}
}else throw Error('Choose restore or notices');
