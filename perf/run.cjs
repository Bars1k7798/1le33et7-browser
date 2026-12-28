const fs=require('fs'),path=require('path'),os=require('os'),http=require('http'),{spawn}=require('child_process');
const root=__dirname,log=s=>{console.log(s);fs.appendFileSync('events.txt',new Date().toISOString().slice(11,19)+' '+s+'\n')},sleep=ms=>new Promise(r=>setTimeout(r,ms));
async function waitFor(fn,timeout=16000){let from=Date.now();while(!fn()){if(Date.now()-from>timeout)throw Error('timeout '+fn.toString().slice(0,100));await sleep(12)}}
const start=(exe,args,cwd)=>spawn(exe,args,{cwd,stdio:'ignore',windowsHide:exe.endsWith('Sample.exe')});
const html=fs.readFileSync('fixture.html');
const server=http.createServer((req,res)=>{
 res.setHeader('content-type','text/html');res.end(html);
});
async function leet(dir,work){
 fs.cpSync('template',dir,{recursive:true});fs.copyFileSync('probe.js',path.join(dir,'probe.js'));
 const p=start(path.join(dir,'Bench.exe'),['--self-test'],dir);let i=0;
 async function cmd(op,val='-'){
  let name=path.join(dir,'cmd'+(++i));fs.writeFileSync(name+'.send',op+'\n'+val+'\n');fs.renameSync(name+'.send',name);
  if(op==='stop')return;
  await waitFor(()=>fs.existsSync(name+'.out'),12000);return JSON.parse(fs.readFileSync(name+'.out','utf8'));
 }
 try{await waitFor(()=>fs.existsSync(path.join(dir,'ready')));await work(cmd,p.pid)}
 finally{await cmd('stop');await waitFor(()=>p.exitCode!==null,9500)}
}
const avg=a=>+(a.reduce((s,n)=>s+n,0)/a.length).toFixed(2);
async function run(tag){
 if(!/^(leet|edge)-(load|stress)-[0-9-]+$/.test(tag))throw Error('Bad test name');
 const dir=path.join(root,tag),[engine,mode]=tag.split('-');
 fs.mkdirSync(dir);log('Start '+tag);
 async function work(cmd,pid){
 let sample=start(path.join(root,'Sample.exe'),[''+pid],dir);
 const out={tag,stages:{},loads:[],switches:[]};let gpu,values=[],base;
 const save=()=>fs.writeFileSync(path.join(dir,'result.json'),JSON.stringify(out));
 const elapsed=()=>Date.now()-base,local='http://127.0.0.1:'+server.address().port;
 const stage=async(key,ms)=>{
  let begin=elapsed(),index=values.length;
  await sleep(ms);let end=elapsed();
  let data=fs.readFileSync(path.join(dir,'samples.csv'),'utf8').trim().split(/\r?\n/).slice(1).map(l=>l.split(',').map(Number)).filter(r=>r[0]>=begin&&r[0]<=end&&r[5]===0);
  if(data.length<2)throw Error('Invalid samples '+key);
  let a=data[0],b=data.at(-1),v=values.slice(index);
  let o={begin,end,n:data.length,ram:avg(data.map(r=>r[1]/1048576)),commit:avg(data.map(r=>r[2]/1048576)),cpu:+((b[3]-a[3])/10000/(b[0]-a[0])/os.cpus().length*100).toFixed(2),procs:b[4],free:Math.round(os.freemem()/1048576)};
  if(v.length)o.gpu=v[0].map((x,i)=>avg(v.map(z=>z[i])));
  out.stages[key]=o;save();log(tag+' '+key+' '+JSON.stringify(o));
 };
 try{
  await waitFor(()=>fs.existsSync(path.join(dir,'go')));base=Date.now();
  if(mode==='load'){
   for(let url of ['https://en.wikipedia.org/wiki/Airbus_A320_family','https://news.ycombinator.com/','https://developer.mozilla.org/en-US/docs/Web/JavaScript','https://github.com/','https://open.spotify.com/']){
    await cmd('open',url);await sleep(2500);let r;
    for(let i=0;i<13;i++){try{r=(await cmd('read'))[0]}catch{}if(r?.load&&r.state==='complete'&&r.chars>300)break;await sleep(300)}
    if(r)delete r.video;out.loads.push(r);save();log(tag+' '+r?.host+' '+r?.load+' '+r?.visible);
   }
  }else{
   let count=0;await stage('empty',1800);
   for(let limit of [6,20,50]){
    for(;count<limit;count++){
     if(os.freemem()<1750*1048576)throw Error('Low physical RAM, ending run');
     await cmd('open',local+'/?'+count);await sleep(260);
    }
    await sleep(2500);let pages=await cmd('all');
    let ready=pages.filter(x=>x?.state==='complete'&&x.items===600).length,asleep=pages.filter(x=>x?.sleep).length;
    out['tabs'+limit]={ready,asleep};log(tag+' loaded '+ready+' sleeping '+asleep);await stage('tabs'+limit,3800);
    for(let index of [0,Math.floor(limit/2),limit-1,2,limit-2]){
     let start=Date.now();await cmd('switch',index);let r;
     for(let i=0;i<50;i++){r=(await cmd('read'))[0];if(r?.shown>=start&&r.visible==='visible')break;await sleep(25)}
     out.switches.push([limit,index,r?.shown>=start?r.shown-start:null,r?.items]);await sleep(100);
    }
   }
   await stage('beforeClose',1800);let t=Date.now();await cmd('one');out.close=Date.now()-t;
   await stage('afterClose',2000);await sleep(5100);await stage('recovery',3000);
   out.remaining=(await cmd('all')).length;log(tag+' switched '+JSON.stringify(out.switches)+' left '+out.remaining);
  }
 }finally{if(gpu)gpu.kill();fs.writeFileSync(path.join(dir,'stop'),'1');save()}
 }
 if(engine==='leet')await leet(dir,work);
 else await require('./edge.cjs')({dir,root,log,start,sleep,waitFor,work});
 log('Done '+tag)
}
server.listen(0,'127.0.0.1',async()=>{try{for(let tag of process.argv.slice(2)){try{await run(tag)}catch(e){log(tag+' ERROR '+e.stack)}await sleep(1500)}}finally{server.close()}});
