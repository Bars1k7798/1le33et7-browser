const fs=require('node:fs'),path=require('node:path'),{once}=require('node:events');
module.exports=async({dir,urls,root,log,start,sleep,waitFor,measure,work})=>{
 const profile=path.join(dir,'private');
 const exe=path.join(process.env['ProgramFiles(x86)'],'Microsoft','Edge','Application','msedge.exe');
 const p=start(exe,['--user-data-dir='+profile,'--no-first-run','--disable-sync','--no-default-browser-check','--window-size=1350,850','--remote-debugging-address=127.0.0.1','--remote-debugging-port=0','about:blank'],dir);
 fs.writeFileSync(path.join(dir,'root.txt'),''+p.pid);
 let ws,id=0,waiting=new Map();
 function send(method,params={},sessionId){
  return new Promise((resolve,reject)=>{
   const key=++id;
   const timer=setTimeout(()=>{waiting.delete(key);reject(Error('Edge timed out '+method))},6000);
   waiting.set(key,o=>{clearTimeout(timer);if(o.error)reject(Error(method+': '+o.error.message));else resolve(o.result)});
   ws.send(JSON.stringify({id:key,method,params,sessionId}));
  })
 }
 try{
  const channel=path.join(profile,'DevToolsActivePort');
  await waitFor(()=>fs.existsSync(channel)&&fs.readFileSync(channel,'utf8').includes('/devtools/browser/'));
  const [port,endpoint]=fs.readFileSync(channel,'utf8').trim().split(/\r?\n/);
  if(!/^\d+$/.test(port)||!/^\/devtools\/browser\/[a-f0-9-]+$/i.test(endpoint))throw Error('Missing isolated test browser');
  ws=new WebSocket('ws://127.0.0.1:'+port+endpoint);
  ws.addEventListener('message',e=>{const o=JSON.parse(e.data);if(o.id&&waiting.has(o.id)){waiting.get(o.id)(o);waiting.delete(o.id)}});
  await waitFor(()=>ws.readyState===1);
  await sleep(2600);
  let tabs=(await send('Target.getTargets')).targetInfos.filter(x=>x.type==='page');
  let first=tabs.find(x=>x.url==='about:blank')||tabs[0];
  if(!first||first.url!=='about:blank')throw Error('Missing isolated tab');
  const keep=new Set([first.targetId]);
  async function trim(){
   const list=(await send('Target.getTargets')).targetInfos.filter(t=>t.type==='page'&&!keep.has(t.targetId));
   for(const t of list){
    if(['chatgpt.com','sync-confirmation-dialog','gxcorner.games'].includes(new URL(t.url).hostname)){
     try{await send('Target.closeTarget',{targetId:t.targetId})}catch{}
    }
   }
  }
  await trim();await sleep(900);
  let group=[],slots=[];
  async function cmd(op,val){
   if(op==='open'){
    if(!group.length){
     const tmp=await send('Target.createTarget',{url:'about:blank',background:false});
     await sleep(350);await send('Target.closeTarget',{targetId:first.targetId});first=tmp;
    }
    const tab=await send('Target.createTarget',{url:'about:blank',background:false});
    
    group.push(tab.targetId);keep.add(tab.targetId);
    let {sessionId}=await send('Target.attachToTarget',{targetId:tab.targetId,flatten:true});slots.push(sessionId);
    await send('Page.navigate',{url:val},sessionId);
    await send('Page.bringToFront',{},sessionId);
    if(group.length===1){await sleep(350);await send('Target.closeTarget',{targetId:first.targetId});await send('Page.bringToFront',{},sessionId);await sleep(200)}
    if(val.endsWith('/player')){
     await sleep(350);
     await send('Runtime.evaluate',{expression:"document.querySelector('video')?.play().catch(()=>{})"},sessionId);
    }
   }else if(op==='switch'){await send('Page.bringToFront',{},slots[val]);slots.current=val;return}
   else if(op==='one'){
    await cmd('switch',0);await Promise.all(group.slice(1).map(targetId=>send('Target.closeTarget',{targetId})));group.length=slots.length=1;
   }else if(op==='all'||op==='read'){
    const expression=fs.readFileSync(path.join(root,'probe.js'),'utf8');
    return await Promise.all((op==='all'?slots:[slots[slots.current??(slots.length-1)]]).map(async id=>{try{return (await send('Runtime.evaluate',{expression,returnByValue:true},id)).result.value}catch{return null}}))
   }
   slots.current=group.length-1;
  }
  await work(cmd,p.pid);
  log('Page targets after '+(await send('Target.getTargets')).targetInfos.filter(t=>t.type==='page').length)
 }finally{
  if(ws?.readyState===1){try{await send('Browser.close')}catch{}ws.close()}
 }
}
