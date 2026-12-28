const fs=require('fs'),http=require('http'),path=require('path'),{spawn}=require('child_process');
const video=fs.readFileSync(path.join(__dirname,'compat.webm'));
const server=http.createServer((req,res)=>{
 if(req.headers.host!=='127.0.0.1:'+server.address().port){res.writeHead(400);return res.end()}
 res.setHeader('Cache-Control','no-store');
 if(req.url==='/video'){res.setHeader('Content-Type','video/webm');return res.end(video)}
 if(req.url==='/session'){res.writeHead(302,{'Set-Cookie':'fixture=ok; HttpOnly; SameSite=Strict; Path=/','Location':'/check'});return res.end()}
 if(req.url==='/check'){return res.end((req.headers.cookie||'').includes('fixture=ok')?'session-ok':'missing')}
 if(req.method==='POST'&&req.url==='/upload'){
  let data='';req.on('data',d=>{data+=d;if(data.length>2048)req.destroy()});
  return req.on('end',()=>res.end(data.includes('synthetic upload 17')&&data.includes('sample.txt')?'upload-ok':'missing'));
 }
 res.setHeader('Content-Type','text/html');
 res.end(`<!doctype html><title>Local compatibility</title><video id="v" autoplay loop muted playsinline src="/video"></video><input type=file id="file">
 <script>
 const t=new DataTransfer();t.items.add(new File(['synthetic upload 17'],'sample.txt',{type:'text/plain'}));
 const field=document.querySelector('#file');field.files=t.files;
 const data=new FormData();data.append('file',field.files[0]);
 fetch('/upload',{method:'POST',body:data}).then(r=>r.text()).then(s=>window.upload=s);
 fetch('/session').then(r=>r.text()).then(s=>window.session=s);
 </script>`);
});
server.listen(0,'127.0.0.1',()=>{
 const base=path.resolve(__dirname,'..'),flag=path.join(base,'compat.flag');
 fs.writeFileSync(flag,String(server.address().port),{flag:'wx'});
 const child=spawn(path.join(base,'1le33et7.exe'),['--self-test'],{cwd:base});
 child.on('exit',()=>{fs.unlinkSync(flag);server.close();console.log(fs.readFileSync(path.join(base,'test.log'),'utf8').slice(-1500))});
});
