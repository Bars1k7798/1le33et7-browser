
const $=id=>document.getElementById(id),send=(a,v='',b='')=>chrome.webview.postMessage({a,v:String(v),b:String(b)});
window.onerror=(msg,url,line)=>send('error',line+' '+msg);
let tabFocus=false,S,T,P={},drag,hide,oldPanel='',stats='',profile='',draft='';
const esc=s=>String(s??'').replace(/[&<>"']/g,x=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'})[x]);
const btn=(label,a,v='',cls='',tip='')=>`<button class="${cls}" data-a="${a}" data-v="${esc(v)}" title="${esc(tip||label)}">${esc(label)}</button>`;
const line=(label,a,v)=>btn(label,a,v,'line'),heading=s=>'<h3>'+esc(s)+'</h3>',note=s=>'<p>'+esc(s)+'</p>';
const pref=(key,defaultValue='on')=>P[key]??defaultValue;
const format=n=>(n/1048576).toFixed(1)+' MiB';
const shortcuts=()=>[['YouTube','https://www.youtube.com/'],['GitHub','https://github.com/'],['Reddit','https://www.reddit.com/'],['Spotify','https://open.spotify.com/']].map(([n,u],i)=>[P['name'+i]||n,P['url'+i]||u]);
function toast(s){$('toast').hidden=false;$('toast').textContent=s;clearTimeout(hide);hide=setTimeout(()=>$('toast').hidden=true,3200)}
for(let i=0;i<13;i++)$('art').insertAdjacentHTML('beforeend',`<i style="--x:${(i*37+6)%98}%;--s:${24+i*1.35}s;--d:-${(i*9.73+6)%(24+i*1.35)}s;--size:${10+(i*7)%14}px;--alpha:${.36+i%5*.1};--wind:${4.1+(i%6)*.8}s"></i>`);
const reduced=matchMedia('(prefers-reduced-motion: reduce)');
let lastStyle='',lastRail='',lastModes='',lastPanelMarkup='',bookmarked=new Set();
function paint(s){
 const libraryChanged=s.bookmarks!==null||s.history!==null;
 if(s.bookmarks!==null)bookmarked=new Set(s.bookmarks.map(l=>l.url));
 s.bookmarks??=S?.bookmarks??[];s.history??=S?.history??[];
 const before=S,prior=T;
 const switchTab=T?.id!==s.tabs[s.idx].id;
 const changed=!S||S.idx!==s.idx||S.panel!==s.panel||S.tabs.length!==s.tabs.length;
 S=s;T=s.tabs[s.idx];P=s.prefs;let home=!T.url;
 toolbar();if(changed)clearFloat();
 const body=document.body,side=P.layout==='classic'?'hidden':pref('side','left'),wide=P.rail==='wide';
 const style=JSON.stringify(P)+s.maximized+reduced.matches;
 if(style!==lastStyle){
 lastStyle=style;
 if(/^wall[.](png|jpeg|jpg|webp)[?][0-9]+$/.test(P.wall))body.style.setProperty('--bg','url(https://art.invalid/'+P.wall+')');else body.style.removeProperty('--bg');
 motion=P.motion!=='off'&&P.game!=='on'&&!reduced.matches;body.className=[P.vertical==='on'?'vertical':'',P.layout==='classic'?'classic right':'',s.maximized?'maximized':'',motion?'':'still',side,P.tabs==='flat'?'flat':'',P.animations==='off'||P.game==='on'?'off':''].join(' ');
 body.classList.toggle('large',P.large==='on');body.classList.toggle('contrast',P.contrast==='on');
 body.style.setProperty('--accent',P.accent||({crimson:'#fa5d78',silver:'#dedede',orchid:'#c395ff',abyss:'#acbaff'})[P.theme]||'#e7adbf');
 body.style.setProperty('--face',({plain:'Georgia',gothic:'rose',cinzel:'Cinzel',geist:'Geist'})[P.font]||'Grenze');
 body.style.setProperty('--rail',side==='hidden'?'0px':wide?'116px':'50px');body.style.setProperty('--panel',P.panel==='wide'?'448px':'366px');
 if(!motion)document.getAnimations().forEach(a=>a.cancel());
 }
 $('watch').hidden=!s.pip||s.pip!==T.id;
 $('floatVideo').classList.toggle('on',!!s.pip);$('floatVideo').title=(s.pip?'Return floating video':'Picture in picture')+' · Ctrl+Shift+P';
 $('art').hidden=!home||P.roses==='off';$('home').hidden=!home;document.querySelector('footer').hidden=!home;
 if(before?.maximized!==s.maximized)$('frame').children[1].innerHTML=icon(s.maximized?'restore':'max',17);
 const modesKey=JSON.stringify([s.priv,P.ghost,P.game]);
 if(modesKey!==lastModes){lastModes=modesKey;
 if($('mode').children.length)for(const button of $('mode').children)button.classList.toggle('on',pref(button.dataset.v,button.dataset.v==='game'?'off':'on')==='on');
 else $('mode').innerHTML=(s.priv?'PRIVATE':'')+['ghost','game'].map((k,i)=>'<button data-a="toggle" data-v="'+k+'" title="'+(i?'Gaming Mode · Ctrl+Shift+G':'Ghost Mode')+'" class="'+(pref(k,i?'off':'on')==='on'?'on':'')+'">'+icon(k)+'<span>'+(i?'Gaming':'Ghost')+'</span></button>').join('');
 }
 const arrive=(switchTab||!prevKey)&&home&&motion;
 const engine=({google:'Google',duck:'DuckDuckGo',bing:'Bing'})[pref('search','google')];
 $('query').placeholder='Search '+engine;$('address').placeholder='Search '+engine+' or enter an address';
 $('failure').hidden=!T.error;if(T.error&&prior?.error!==T.error)$('failure').innerHTML=note(T.error)+btn('Reload','reload');
 prevKey=home?'home':'';drawTabs(s);
 if(switchTab&&motion){let el=document.querySelector('.tab.current .clip');if(el)enter(el,3,155)}
 if(changed)document.querySelector('.current')?.scrollIntoView({block:'nearest',inline:'nearest'});
 $('security').textContent=home?'':T.url.startsWith('https:')?'HTTPS':'HTTP';
 $('security').title='Address scheme. Certificate errors are handled by WebView2.';
 if((document.activeElement!==$('address')||changed)&&$('address').value!==T.url)$('address').value=T.url;
 if(prior?.loading!==T.loading)$('reload').innerHTML=icon(T.loading?'stop':'reload');$('reload').title=T.loading?'Stop':'Reload';
 if(changed||prior?.loading!==T.loading)for(const button of document.querySelectorAll('button[title]'))if(button.title&&!button.closest('.tab'))button.setAttribute('aria-label',button.title);
 if(libraryChanged||prior?.url!==T.url)$('star').innerHTML=icon('star',18,bookmarked.has(T.url));$('star').disabled=home;
 if(libraryChanged)$('suggest').innerHTML=[...new Set(s.bookmarks.concat(s.history).map(l=>l.url))].slice(0,180).map(u=>'<option value="'+esc(u)+'"></option>').join('');
 const nextLinks=shortcuts().map(([n,u])=>btn(n,'go',u)).join('');if($('links').dataset.key!==nextLinks){$('links').innerHTML=nextLinks;$('links').dataset.key=nextLinks}
 for(const el of $('links').children){
  let badge=el.querySelector('.siteBadge');if(!badge){badge=document.createElement('span');badge.className='siteBadge';el.prepend(badge)}
  updateBadge(badge,el.dataset.v)
 }
 if(arrive)[document.getElementById("wordmark"),$('search'),...$('links').children].forEach((el,i)=>enter(el,9,340,26*i));
 const railKey=side+wide;
 if(lastRail!==railKey){
 lastRail=railKey;
 let items=[['⌂','Home','home'],['☆','Bookmarks','bookmarks'],['◷','History','history'],['♫','Music','music'],['◫','Tabs','tabs'],['↧','Downloads','downloads'],['✧','Shortcuts','links'],['','Modes','modes'],['','Workspaces','workspaces'],['>_','Terminal','settings'],['∿','Performance','performance']];
 $('rail').hidden=side==='hidden';$('rail').innerHTML=items.map(([ico,n,k])=>`<button title="${n}" class="${s.panel===k?'on':''}" ${k==='home'?'data-a="home"':'data-panel="'+k+'"'}>${icon(k)}${wide?'<small>'+n+'</small>':''}</button>`).join('');
 }else if(oldPanel!==s.panel)for(const el of $('rail').children)el.classList.toggle('on',el.dataset.panel===s.panel);
 if(s.panel)$('drawer').dataset.p=s.panel;
 $('drawer').hidden=!s.panel;
 if(s.panel!=='settings'&&s.panel!=='modes'){section='';terminalLog=''}

 if(before?.prefs?.layout!==P.layout)lastPanelMarkup='';
 if(s.panel!==oldPanel){if(s.panel!=='groups')targetGroup='';lastPanelMarkup='';profile='';stats='';draft='';$('drawer').scrollTop=0;}
 if(s.panel&&(changed||!$('drawer').contains(document.activeElement)||!['INPUT','TEXTAREA'].includes(document.activeElement.tagName)))renderPanel();
 if(s.panel&&s.panel!==oldPanel&&motion)revealPanel();
 $('strip').setAttribute('aria-orientation',P.vertical==='on'?'vertical':'horizontal');
 if(s.panel!==oldPanel&&s.panel&&!$('drawer').querySelector('[autofocus]'))$('drawer').querySelector('button')?.focus({preventScroll:true});
 if(tabFocus&&switchTab){document.querySelector('.current [role=tab]')?.focus();tabFocus=false}
 oldPanel=s.panel;
 if(s.notice)toast(s.notice);
 if(changed&&s.panel)$('drawer').querySelector('[autofocus]')?.focus();
 if(changed&&home&&!s.panel){if(switchTab)$('query').value='';$('query').focus()}
}
const menu=[['Accessibility','panel','access'],['Backups and recovery','panel','backups'],['Troubleshoot website','panel','diagnose'],['Emergency safe mode','panel','emergency'],['Security','panel','security'],['Website appearance & blocking','panel','siteTools'],['Per-site performance','panel','sites'],['Create QR code','panel','qr'],['Windows Hello & passkeys','panel','passkeys'],['Reader mode','reader'],['Open PDF','pdf'],['Save page as PDF','pdf','export'],['Vertical tabs','toggle','vertical'],['Site notifications','panel','alerts'],['New tab','new'],['New window','window'],['Private window','private'],['Reopen closed tab','undo'],['Restore session','restore'],['Bookmarks','panel','bookmarks'],['History','panel','history'],['Downloads','panel','downloads'],['Find on page','panel','find'],['Tab manager','panel','tabs'],['Print','print'],['Save page as','save'],['Developer tools','dev'],['Fullscreen','full'],['Privacy','panel','privacy'],['Performance','panel','performance'],['Ghost and Gaming','panel','modes'],['Workspaces','panel','workspaces'],['ChatGPT page tools','panel','chat'],['Extensions','panel','extensions'],['Music','panel','music'],['Shortcuts','panel','links'],['Home','home']];
function select(k,title,values,def){return heading(title)+'<select data-key="'+k+'">'+values.map(x=>'<option '+(pref(k,def)===x?'selected':'')+'>'+x+'</option>').join('')+'</select>'}
function toggle(k,title,def){let on=pref(k,def)==='on';return '<button role="switch" aria-checked="'+on+'" class="switch '+(on?'on':'')+'" data-a="toggle" data-v="'+k+'">'+esc(title)+'<b>['+(on?' ON ':' OFF ')+']</b></button>'}
let section='',terminalLog='',motion=true,prevKey='',lastStrip='';
const icons={pip:'M2 4H22V20H2ZM11 11H19V17H11Z',
 home:'M3 10 12 3 21 10V21H14V14H10V21H3Z',
 bookmarks:'M6 3H18V21L12 16 6 21Z',history:'M3 4V10H9M3 10A9 9 0 1 1 5 18M12 7V12L16 14',
 music:'M9 17V5L20 3V15M9 17A3.5 2.5 0 1 1 2 17A3.5 2.5 0 1 1 9 17M20 15A3.5 2.5 0 1 1 13 15A3.5 2.5 0 1 1 20 15',
 tabs:'M4 3H21V17H4ZM1 7V21H17M10 3V17',
 links:'M10 14 14 10M8 11 5 14A4 4 0 1 0 11 20L14 17M10 7L13 4A4 4 0 1 1 19 10L16 13',
 downloads:'M12 3V16M6 10L12 16 18 10M3 16V21H21V16',
 settings:'M4 6 10 12 4 18M12 18H21',
 performance:'M1 12H6L10 3 14 21 18 12H23',
 workspaces:'M3 7 12 2 21 7 12 12ZM3 12 12 17 21 12M3 17 12 22 21 17',
 ghost:'M5 21V10A7 7 0 0 1 19 10V21L15 18 12 21 9 18ZM10 10V12M14 10V12',
 game:'M8 7H16Q20 7 21 12L22 18Q21 22 16 16H8Q3 22 2 18L3 12Q4 7 8 7ZM6 12H10M8 10V14M15 12H15.2M18 10H18.2',
 modes:'M4 6H11M15 6H20M4 17H7M11 17H20M11 4H15V8H11ZM7 15H11V19H7Z',
 back:'M20 12H4M11 5 4 12 11 19',forward:'M4 12H20M13 5 20 12 13 19',reload:'M20 5V11H14M20 11A8 8 0 1 0 18 17',stop:'M5 5 19 19M19 5 5 19',
 star:'M12 2 15 9 22 10 17 15 18 22 12 18 6 22 7 15 2 10 9 9Z',
 privacy:'M3 5 12 2 21 5V11Q21 18 12 22Q3 18 3 11ZM12 6V17M8 10H16',
 extensions:'M3 4H9A3 3 0 0 1 15 4H20V10A3 3 0 0 1 20 16V21H14A3 3 0 0 0 8 21H3V15A3 3 0 0 0 3 9Z',
 menu:'M4 6H20M4 12H20M4 18H20',min:'M5 12H19',max:'M5 5H19V19H5Z',restore:'M8 8H19V19H8ZM5 16V5H16',exit:'M6 6 18 18M18 6 6 18',
 chat:'M12 2Q12 11 22 12Q12 13 12 22Q11 13 2 12Q11 11 12 2ZM19 2V7M16.5 4.5H21.5'
};
function icon(k,size=18,fill=false){return '<svg aria-hidden="true" width="'+size+'" height="'+size+'" viewBox="0 0 24 24" fill="'+(fill?'currentColor':'none')+'" stroke="currentColor" stroke-width="1.55" stroke-linecap="round" stroke-linejoin="round"><path d="'+icons[k]+'"/></svg>'}
const siteIcons=new Map();
function originOf(url){try{return new URL(url).origin}catch{return ''}}
function siteBadge(url){
 const origin=originOf(url),png=siteIcons.get(origin);
 if(png)return '<img alt="" draggable="false" src="data:image/png;base64,'+png+'">';
 if(!origin)return icon('home',16);
 const host=new URL(url).hostname.replace(/^www\./,'');
 const known={
 'youtube.com':'M3 5H21V19H3Z M10 9L15 12L10 15Z',
 'github.com':'M7 21V18Q2 17 2 11Q2 8 4 7L4 3L9 5Q12 4 15 5L20 3L20 7Q22 8 22 11Q22 17 16 18V21M7 20Q4 21 3 18',
 'reddit.com':'M2 14A10 7 0 1 0 22 14A10 7 0 1 0 2 14M12 7L14 2L19 3M7 13H9M15 13H17M9 17Q12 19 15 17',
 'open.spotify.com':'M2 12A10 10 0 1 0 22 12A10 10 0 1 0 2 12M5 9Q13 6 19 10M6 12Q13 10 18 13M7 15Q12 14 16 16'
 };
 if(known[host])return icon(host,18).replace('d="undefined"','d="'+known[host]+'"');
 return '<b style="--h:'+([...host].reduce((x,c)=>(x*37+c.charCodeAt(0))%360,11))+'">'+esc(host[0]?.toUpperCase()||'?')+'</b>';
}
function updateBadge(el,url){
 const key=originOf(url),src=siteIcons.get(key)||key;
 if(el._src!==src){el.innerHTML=siteBadge(url);el._src=src}
}
function fitTabs(){
 const strip=$('strip'),n=strip.childElementCount;if(!n||!strip.clientWidth)return;
 const space=strip.clientWidth/Math.max(1,strip.querySelectorAll('.tab:not([hidden])').length);
 strip.classList.toggle('crowded',n>=8||space<134);
 strip.classList.toggle('tight',P.vertical!=='on'&&space<98);
}
new ResizeObserver(fitTabs).observe($('strip'));
$('strip').addEventListener('wheel',e=>{
 const strip=$('strip');if(P.vertical!=='on'&&!e.ctrlKey&&strip.scrollWidth>strip.clientWidth&&Math.abs(e.deltaY)>Math.abs(e.deltaX)){strip.scrollBy({left:e.deltaY,behavior:motion&&P.smooth!=='off'?'smooth':'instant'});e.preventDefault()}
},{passive:false});
function tabFilter(){
 const box=$('tabQuery');if(!box)return;
 let count=0;
 for(const el of document.querySelectorAll('#drawer [data-tabid]')){
  const t=S.tabs.find(x=>x.id===el.dataset.tabid);
  el.hidden=!t||!(t.title+' '+t.url).toLowerCase().includes(box.value.toLowerCase().trim());
  if(!el.hidden)count++;
 }
 $('matchCount').textContent=count+' of '+S.tabs.length+' tabs';
}
Object.assign(icons,{
 new:'M12 4V20M4 12H20',window:'M3 4H21V20H3ZM3 9H21',private:'M2 12H22M6 12L9 4H15L18 12M3 17A4 4 0 1 0 11 17A4 4 0 1 0 3 17M13 17A4 4 0 1 0 21 17A4 4 0 1 0 13 17',
 find:'M2 10A8 8 0 1 0 18 10A8 8 0 1 0 2 10M16 16L22 22',
 print:'M6 8V3H18V8M6 17H2V8H22V17H18M6 13H18V21H6Z',
 full:'M3 9V3H9M15 3H21V9M21 15V21H15M9 21H3V15',
 dev:'M7 6L1 12L7 18M17 6L23 12L17 18M14 3L10 21',
 layout:'M3 4H21V20H3ZM10 4V20',undo:icons.history,save:icons.downloads,restoreSession:icons.history
});

const palette=['#d96f95','#567bda','#1b9980','#bb7714','#925bdd','#c34848'];
let pageKey='1',targetGroup='',hoverId='',hoverClock,choice=-1,results=[],dragTool='',lastTools='';
const toolbarNames={star:'Bookmark',downloads:'Downloads',extensions:'Extensions',pip:'Picture in picture',chat:'ChatGPT',privacy:'Privacy',split:'Split view',capture:'Screenshot',translate:'Translate'};
Object.assign(icons,{split:'M3 4H21V20H3ZM12 4V20',capture:'M3 8H7L9 5H15L17 8H21V20H3ZM8 14A4 4 0 1 0 16 14A4 4 0 1 0 8 14',translate:'M2 5H14M8 2V5M12 5Q10 13 3 16M5 8L12 15M12 21L17 9L22 21M14 17H20',preferences:icons.modes});
function orderTools(){return [...new Set([...(P.toolOrder||'').split(','),...Object.keys(toolbarNames)])].filter(k=>Object.hasOwn(toolbarNames,k))}
function toolVisible(k){return P['tool_'+k]?P['tool_'+k]==='on':k!=='translate'&&k!=='capture'&&(k!=='downloads'||P.layout==='classic')}
function toolbar(){
 const key=JSON.stringify([P.toolOrder,P.layout,...Object.keys(toolbarNames).map(toolVisible),!!S.split]);
 if(key===lastTools)return;lastTools=key;
 const nav=$('nav'),end=nav.querySelector('[data-panel=menu]');
 for(const k of orderTools()){
  const b=nav.querySelector('[data-a="'+k+'"],[data-panel="'+k+'"]');if(!b)continue;
  b.classList.remove('onlyClassic');b.classList.toggle('toolOff',!toolVisible(k)&&!(k==='split'&&S.split));
  b.dataset.tool=k;b.draggable=true;nav.insertBefore(b,end);
  if(k==='split'){b.classList.toggle('on',!!S.split);b.title=S.split?'Manage split view':'Split view'}
 }
}
function arrange(a,b){if(!a||!b||a===b)return;const order=orderTools(),i=order.indexOf(a),j=order.indexOf(b);if(i<0||j<0)return;order.splice(i,1);order.splice(j,0,a);send('pref','toolOrder',order.join(','))}
function preferences(){
 const pages=['Appearance','Performance','Privacy','Extensions','Shortcuts','General','Toolbar','Updates'];
 const saved=section;section=pageKey;
 let content=settings();section=saved;
 if(pageKey==='7')content=note('Drag a row or use the arrows. Visible tools can also be dragged directly on the toolbar.')+orderTools().map((k,i,a)=>'<div class="row sortRow" draggable="true" data-tool="'+k+'"><span class="grow">'+toolbarNames[k]+'</span>'+btn('↑','position',k+'|-1','','Move up')+btn('↓','position',k+'|1','','Move down')+btn(toolVisible(k)?'Hide':'Show','visibility',k)+'</div>').join('');
 if(pageKey==='8')content=S.priv?note('Open a normal window to manage releases.'):heading('1le33et7 · Public Beta 1.0')+heading('Release URL')+'<input data-key="releaseUrl" placeholder="https://…/next.leet" value="'+esc(P.releaseUrl||'')+'">'+note('Leave blank for local releases. A verified update asks before restarting.')+toggle('autoUpdates','Check on startup')+line('Open Updates folder','updates','folder')+line('Check for update','updates','check')+line('Restore previous signed version','updates','rollback')+note(S.updateStatus);
 return '<div class="prefPage"><section><h2>Settings</h2>'+pages.map((n,i)=>btn(n,'page',i+1,'line '+(+pageKey===i+1?'chosen':''))).join('')+line('Terminal','panel','settings')+'</section><section><div class="row"><h2 class="grow">'+pages[+pageKey-1]+'</h2>'+btn('×','dismiss','','','Close settings')+'</div>'+content+'</section></div>';
}
function toolsAction(a,v){
 if(a==='page'){pageKey=v;renderPanel();$('drawer').scrollTop=0;return true}
 if(a==='visibility'){send('pref','tool_'+v,toolVisible(v)?'off':'on');return true}
 if(a==='position'){let [key,step]=v.split('|'),o=orderTools();arrange(key,o[o.indexOf(key)+Number(step)]);return true}
 if(a==='setGroup'){
  const name=v==='remove'?'':$('bandName').value.trim();
  if(v!=='remove'&&!name){toast('Choose a group name');return true}
  send('band',targetGroup||T.id,JSON.stringify([name,$('bandColour').value]));return true
 }
 if(a==='pickGroup'){const t=S.tabs.find(t=>t.band===v);$('bandName').value=v;$('bandColour').value=t.tint;return true}
 return false
}
function groupsPanel(){
 const t=S.tabs.find(x=>x.id===targetGroup)||T,names=[...new Set(S.tabs.map(x=>x.band).filter(Boolean))];
 return note(t.title)+heading('Group name')+'<input id="bandName" maxlength="32" placeholder="Research" value="'+esc(t.band)+'">'+heading('Group colour')+'<input id="bandColour" type="color" value="'+esc(t.tint||palette[names.length%6])+'">'+line('Apply group','setGroup')+(t.band?line('Remove from group','setGroup','remove'):'')+(names.length?heading('Join an existing group')+names.map(n=>line(n,'pickGroup',n)).join(''):'');
}
function extraPanel(k){
 if(k==='groups')return groupsPanel();
 if(k==='split')return (S.split?line('Swap sides','swap')+line('Exit split view','split')+note('Drag the centre divider to resize. Double-click to reset.'):'')+heading('Open on the right')+(T.url?S.tabs.filter(t=>t.id!==T.id&&t.url&&t.id!==S.pip).map(t=>line(t.title,'split',t.id)).join('')||note('Open a second website first.'):note('Start from a website.'));
 if(k==='capture')return T.url?line('Entire page','screenshot','full')+line('Visible area','screenshot','visible')+line('Select a region','screenshot','region')+note('The active page is saved as a PNG. Protected media may appear black.'):note('Open a website to capture.');
 if(k==='translate')return S.priv||!T.url?note('Open a public site in a normal window.'):note('Open a translated copy in a new tab using Google Translate. You can review the address first.')+Object.entries({en:'English',ru:'Русский',el:'Ελληνικά',de:'Deutsch',fr:'Français',es:'Español',it:'Italiano','zh-CN':'简体中文',ja:'日本語',tr:'Türkçe',uk:'Українська',pl:'Polski',pt:'Português',ar:'العربية'}).map(([v,n])=>line(n,'translate',v)).join('');
 return ''
}
function bandStyle(el,t,seen){
 let marker=el.querySelector('.band');const first=t.band&&!seen.has(t.band);
 if(t.band)seen.add(t.band);
 const folded=t.band&&S.folded.includes(t.band);
 el.hidden=!!folded&&!first&&t!==T;
 el.classList.toggle('compactGroup',!!folded&&first&&t!==T);
 el.classList.toggle('rightPane',t.id===S.split);
 el.classList.toggle('grouped',!!t.band);
 if(t.band)el.style.setProperty('--band',/^#[\da-f]{6}$/i.test(t.tint)?t.tint:palette[0]);
 if(first){
  if(!marker){marker=document.createElement('button');marker.className='band';marker.dataset.a='fold';el.insertBefore(marker,el.firstChild)}
  marker.dataset.v=t.band;marker.textContent=(folded?'▸ ':'▾ ')+t.band;marker.title='Collapse or expand '+t.band;
 }else marker?.remove()
}
function clearFloat(){
 clearTimeout(hoverClock);hoverId='';choice=-1;results=[];
 if(!$('floatCard').hidden){$('floatCard').hidden=true;send('clip','[]')}
}
function showFloat(anchor,html,small){
 const f=$('floatCard'),r=anchor.getBoundingClientRect();
 f.className=small?'thumb':'choices';f.innerHTML=html;f.hidden=false;
 f.style.width=Math.min(innerWidth-30,small?260:Math.max(390,r.width))+'px';
 f.style.left=Math.max(6,Math.min(innerWidth-f.offsetWidth-6,r.left))+'px';
 f.style.top=(r.bottom+4)+'px';
 const b=f.getBoundingClientRect();send('clip',JSON.stringify([b.x,b.y,b.width,b.height].map(Math.round)));
}
function hoverTab(el,id,img){
 const t=S.tabs.find(x=>x.id===id);if(!t||!el||!el.isConnected||id!==hoverId)return;
 showFloat(el,(img?'<img alt="" src="data:image/jpeg;base64,'+img+'">':'')+'<strong>'+esc(t.title)+'</strong>'+note((t.sleeping?'Sleeping · ':'')+(originOf(t.url)||'New tab')),true)
}
$('strip').addEventListener('pointerover',e=>{
 const el=e.target.closest('.tab');if(!el||el.contains(e.relatedTarget)||P.previews==='off'||S.priv||results.length||drag!=null||el.dataset.id===T.id)return;
 clearFloat();hoverId=el.dataset.id;
 hoverClock=setTimeout(()=>{hoverTab(el,hoverId);send('preview',hoverId)},360)
});
$('strip').addEventListener('pointerout',e=>{let el=e.target.closest('.tab');if(hoverId&&el&&!el.contains(e.relatedTarget))clearFloat()});
function suggest(){
 clearFloat();const q=$('address').value.trim().toLowerCase();if(!q)return;
 const seen=new Set(),rows=[];
 for(const [kind,items] of [['Open tab',S.tabs],['Bookmark',S.bookmarks],['History',S.history]]){
  for(const x of items){
   const title=x.title||x.name||x.url;
   if(!x.url||seen.has(x.url)||!(title+' '+x.url).toLowerCase().includes(q))continue;
   seen.add(x.url);rows.push({kind,title,url:x.url,id:x.id});if(rows.length>=6)break;
  }if(rows.length>=6)break
 }
 results=rows.concat([{kind:'Search or open',title:$('address').value,url:$('address').value}]);
 showFloat($('address'),results.map((r,i)=>'<button data-result="'+i+'">'+siteBadge(r.url)+'<span class="clip">'+esc(r.title)+'<small>'+esc(r.url)+'</small></span><em>'+r.kind+'</em></button>').join(''),false);
}
function pick(i){let row=results[i];if(!row)return;clearFloat();send(row.id?'tabId':'go',row.id||row.url)}
$('address').addEventListener('input',suggest);
$('address').addEventListener('keydown',e=>{
 if(!results.length)return;
 if(e.key==='Escape'){clearFloat();return}
 if(e.key==='Enter'){if(choice>=0){e.preventDefault();e.stopPropagation();pick(choice)}else clearFloat();return}
 if(!['ArrowDown','ArrowUp'].includes(e.key))return;e.preventDefault();
 choice=(choice+(e.key==='ArrowDown'?1:choice<0?0:-1)+results.length)%results.length;
 [...$('floatCard').children].forEach((el,i)=>el.classList.toggle('chosen',i===choice));
});
$('floatCard').onpointerdown=e=>{let b=e.target.closest('[data-result]');if(b){e.preventDefault();pick(+b.dataset.result)}};
$('address').onblur=clearFloat;
window.addEventListener('resize',clearFloat);window.addEventListener('blur',clearFloat);
document.addEventListener('pointerdown',e=>{if(!e.target.closest('#floatCard,#address'))clearFloat()});
document.addEventListener('dragstart',e=>{clearFloat();dragTool=e.target.closest('[data-tool]')?.dataset.tool||''});
document.addEventListener('dragover',e=>{if(dragTool&&e.target.closest('[data-tool]'))e.preventDefault()});
document.addEventListener('drop',e=>{if(dragTool){e.preventDefault();arrange(dragTool,e.target.closest('[data-tool]')?.dataset.tool);dragTool=''}});
document.addEventListener('dragend',()=>dragTool='');

function setupFrame(){
 $('cross').innerHTML='<svg viewBox="0 0 22 30"><path fill="#ddd4d5" d="M11 0 15 4 13 7 13 10 17 9 19 7 22 12 19 16 17 14 13 13 13 23 15 25 11 30 7 25 9 23 9 13 5 14 3 16 0 12 3 7 5 9 9 10 9 7 7 4Z"/><path stroke="#574e53" d="M11 3V27M3 11.5H19"/></svg>';
 for(const b of document.querySelectorAll('#nav button')){let key=b.dataset.a||b.dataset.panel;if(icons[key])b.innerHTML=icon(key)}
 $('ai').oncontextmenu=e=>{e.preventDefault();send('panel','chat')};
 $('frame').innerHTML=['min','max','exit'].map((k,i)=>'<button data-a="frame" data-v="'+k+'" title="'+['Minimise','Maximise or restore','Close window'][i]+'">'+icon(k,17)+'</button>').join('');
 const sides=['left:0;top:5px;bottom:5px;width:4px','right:0;top:5px;bottom:5px;width:4px','left:5px;top:0;right:5px;height:4px','left:0;top:0;width:6px;height:6px','right:0;top:0;width:6px;height:6px','left:5px;bottom:0;right:5px;height:4px','left:0;bottom:0;width:6px;height:6px','right:0;bottom:0;width:6px;height:6px'];
 sides.forEach((s,i)=>{const g=document.createElement('div');g.className='grip';g.style.cssText=s+';cursor:'+['w','e','n','nw','ne','s','sw','se'][i]+'-resize';g.onmousedown=e=>{if(!e.button)send('frame','r'+(i+1))};document.body.appendChild(g)})
}
const ease='cubic-bezier(.18,.78,.22,1)';
function enter(el,dist=8,duration=255,delay=0){
 if(!motion||!el)return;
 el.animate([{opacity:0,transform:'translate3d(0,'+dist+'px,0)'},{opacity:1,transform:'none'}],{duration,delay,easing:ease,fill:'backwards'})
}
function revealPanel(){
 if(!motion)return;
 const items=$('drawer').children;
 for(let i=0;i<Math.min(8,items.length);i++)enter(items[i],S.panel==='performance'?-9:7,220,15*i)
}
function drawTabs(s){
 const seenBands=new Set();const strip=$('strip'),order=s.tabs.map(t=>t.id).join('|'),moved=order!==lastStrip;
 const previous=new Map([...strip.children].map(c=>[c.dataset.id,c]));
 const old=motion&&moved?new Map([...previous].map(([id,el])=>[id,el.getBoundingClientRect().left])):null;
 for(const [id,el] of previous)if(moved&&!order.includes(id))el.remove();
 for(const [i,t] of s.tabs.entries()){
  let el=previous.get(t.id);
  if(!el){
   el=document.createElement('div');el.className='tab';el.draggable=true;el.dataset.id=t.id;
   el.innerHTML='<span class="siteBadge" aria-hidden="true"></span><span class="clip"></span>'+btn('×','close',i,'','Close tab')
  }
  if(moved&&strip.children[i]!==el)strip.insertBefore(el,strip.children[i]||null);
  if(el.dataset.i!==String(i)){el.dataset.i=i;el.lastChild.dataset.v=i}
  const handle=el.querySelector('.clip');
  handle.setAttribute('role','tab');handle.tabIndex=s.idx===i?0:-1;
  handle.setAttribute('aria-selected',String(s.idx===i));handle.setAttribute('aria-label',(t.title||'New tab')+(t.pinned?', pinned':'')+(t.sleeping?', sleeping':''));
  el.lastChild.setAttribute('aria-label','Close '+(t.title||'new tab'));el.lastChild.tabIndex=s.idx===i?0:-1;
  const tip=(t.released?'Reload on selection · ':'')+(t.url||t.title);
  if(el.title!==tip)el.title=tip;
  el.classList.toggle('released',!!t.released);
  el.classList.toggle('current',s.idx===i);
  const title=(t.muted?'🔇 ':'')+(t.pinned?'◆ ':'')+(t.released?'↻ ':t.sleeping?'☾ ':t.loading?'◌ ':t.media?'♫ ':'')+t.title;
  updateBadge(el.querySelector('.siteBadge'),t.url);bandStyle(el,t,seenBands);
  el.classList.toggle('pinned',t.pinned);
  const clip=el.querySelector('.clip');if(clip.textContent!==title)clip.textContent=title;
 }
 if(old){
  const starts=[...strip.children].map(el=>[el,old.get(el.dataset.id),el.getBoundingClientRect().left]);
  for(const [el,x,end] of starts){
   if(x==null)enter(el,-7,235);
   else if(x!==end)el.animate([{transform:'translate3d('+(x-end)+'px,0,0)'},{transform:'none'}],{duration:245,easing:ease})
  }
 }
 lastStrip=order;if(moved||s.tabs.some(x=>x.band))fitTabs()
}
function modes(){
 return toggle('ghost','Ghost Mode')+toggle('adaptive','Adaptive sleep')+toggle('copies','Release extra YouTube homes')+note(P.ghost==='off'||P.adaptive==='off'?'Requires Ghost Mode and Adaptive sleep.':P.copies==='off'?'All copies stay loaded.':'Keeps two YouTube homepages ready. Extra untouched copies reload when selected and may show new recommendations.')+toggle('game','Gaming Mode','off')+heading('Tab controls')+
 note(S.tabs.filter(t=>t.sleeping).length+' asleep · '+S.tabs.filter(t=>t.released).length+' released · '+S.tabs.length+' total')+line('Sleep eligible tabs now','sleepAll')+line('Wake all tabs','wakeAll')+line('Inspect each tab','panel','tabs')+
 heading('Automatic sleep')+note(P.game==='on'?'Gaming pauses petals and requests sleep after 30 seconds.':P.ghost==='off'?'Automatic sleep is off.':'Idle limit · '+pref('minutes','10')+' min. '+(P.adaptive==='off'?'':'With six or more loaded tabs or low RAM, less-used tabs can sleep sooner. ')+ 'Pinned, busy and audible tabs stay awake.')+line('Configure rules','rules')
}
function settings(){
 const sections=['Appearance','Performance','Privacy','Extensions','Shortcuts','General'];
 let html='<div class="command">1le33et7 &gt; <input id="terminal" autofocus spellcheck="false" placeholder="settings" autocomplete="off"></div>';
 if(!section)html+=line('Open full settings','panel','preferences')+select('layout','Browser layout',['original','classic'],'original')+sections.map((x,i)=>'<button class="entrypoint" data-a="section" data-v="'+(i+1)+'"><b>[0'+(i+1)+']</b><span>'+x+'</span>›</button>').join('');
 else html+=line('‹ settings / '+sections[section-1],'section','');
 if(section==='1')html+=toggle('night','Dark websites','off')+toggle('vertical','Vertical tabs','off')+toggle('previews','Tab previews')+toggle('smooth','Smooth scrolling')+select('layout','Browser layout',['original','classic'],'original')+toggle('motion','Interface motion');
 if(section==='1'&&P.layout!=='classic')html+=select('theme','Theme',['rose','crimson','silver','orchid','abyss'],'rose')+heading('Accent')+'<input type="color" data-key="accent" value="'+esc(P.accent||'#e7adbf')+'">'+line('Use theme colour','resetAccent')+toggle('animations','Petals')+toggle('roses','Wallpaper')+(S.priv?'':line('Choose wallpaper','wall'))+line('Reset wallpaper','resetWall')+select('font','Display type',['grenze','cinzel','geist','gothic','plain'],'grenze')+select('tabs','Tab edge',['angled','flat'],'angled')+select('side','Sidebar',['left','right','hidden'],'left')+select('rail','Sidebar width',['compact','wide'],'compact');
 if(section==='2')html+=toggle('trim','Reduce background memory')+line('Per-site performance','panel','sites')+select('ram','RAM target · MiB',['off','384','512','768','1024','1536','2048','3072','4096','6144','8192'],'off')+note('Above target, eligible tabs can sleep after five seconds. Protected tabs stay awake. This is a soft limit.')+toggle('ghost','Ghost Mode')+toggle('adaptive','Adaptive sleep')+toggle('copies','Release extra YouTube homes')+note(P.ghost==='off'||P.adaptive==='off'?'Requires Ghost Mode and Adaptive sleep.':P.copies==='off'?'All copies stay loaded.':'Keeps two YouTube homepages ready. Extra untouched copies reload when selected and may show new recommendations.')+toggle('game','Gaming Mode','off')+select('minutes','Idle minutes',['1','5','10','20','60'],'10')+select('presentation','Panel behaviour',['overlay','dock'],'overlay')+select('panel','Panel width',['slim','wide'],'slim')+heading('Never suspend · hosts')+'<input data-key="exclude" placeholder="music.example, mail.example" value="'+esc(P.exclude)+'">'+line('Show performance','panel','performance');
 if(section==='3')html+=line('Secure DNS','dns')+line('Troubleshoot website','panel','diagnose')+line('Emergency safe mode','panel','emergency')+line('Security','panel','security')+line('Windows Hello & passkeys','panel','passkeys')+line('Site notifications','panel','alerts')+(S.priv?'':toggle('advanced','HaGeZi Multi LIGHT','off')+note('Requires Privacy shield. Updates every eight hours from GitHub. '+S.filterStatus)+line('Refresh blocklist','refreshFilters'))+toggle('shield','Privacy shield')+line('Permissions and data','panel','privacy')+line('New private window','private');
 if(section==='4')html+=line('Manage extensions','panel','extensions')+note('Review permissions before installing a ZIP or folder.');
 if(section==='5')html+=line('Edit suggested sites','panel','links')+heading('Keyboard · Ctrl +')+Object.entries(S.bindings).map(([k,v])=>'<div class="row"><span class="grow">'+esc(k)+'</span>'+btn(v,'rebind',k)+'</div>').join('');
 if(section==='6')html+=line('Accessibility','panel','access')+line('Backups and recovery','panel','backups')+select('search','Search engine',['google','duck','bing'],'google')+line('Import from another browser','panel','migration')+line('Windows default apps…','defaults')+heading('Home address')+'<input data-key="home" placeholder="New tab" value="'+esc(P.home)+'">'+line('Saved workspaces','panel','workspaces')+(S.restore?line('Restore previous session','restore'):'')+line('Clear history','clearhistory');
 return html+'<div id="output">'+esc(terminalLog||'Type help for commands.')+'</div>'
}
function commandLine(v){
 const input=$('terminal');input.value='';
 const cmd=v.trim().toLowerCase(),parts=cmd.split(/\s+/),[op,key,arg]=parts;
 const k=({'ghost-mode':'ghost','gaming-mode':'game',sidebar:'side',gaming:'game',background:'roses'})[key]||key;
 const valid={layout:['classic','original'],theme:['rose','orchid','silver','crimson','abyss'],side:['left','right','hidden'],font:['grenze','cinzel','geist','gothic','plain'],search:['duck','google','bing'],presentation:['overlay','dock'],minutes:['1','5','10','20','60']};
 let msg='Unknown command. Type help.';
 if(cmd==='settings'||cmd==='back'||/^0?[1-6]$/.test(cmd)){section=Number(cmd)?String(Number(cmd)):'';terminalLog='';renderPanel();$('terminal').focus();return}
 if(cmd==='help')msg='settings · 01 … 06 · back\nset theme crimson\nset animations off\nset ghost-mode on\nset gaming on\nset sidebar hidden\nset font cinzel\nshow performance\nsleep tabs · wake tabs\nclear history';
 else if(cmd==='1337'){send('pref','theme','abyss');msg='Abyss unlocked.'}
 else if(cmd==='clear history'){send('clearhistory');msg='History cleared.'}
 else if(cmd==='sleep tabs'||cmd==='wake tabs'){send(op==='sleep'?'sleepAll':'wakeAll');msg='Tab request sent.'}
 else if(op==='show'&&['performance','tabs','modes','privacy','workspaces'].includes(key))return send('panel',key);
 else if(op==='set'&&parts.length===3&&(['ghost','game','adaptive','copies','shield','animations','motion','roses'].includes(k)?['on','off']:valid[k]||[]).includes(arg)){send('pref',k,arg);msg='OK  '+key+' → '+arg}
 else if(op==='set')msg='Invalid setting or value. Type help.';
 terminalLog='> '+v+'\n'+msg;$('output').textContent=terminalLog;
}
let downloadFilter='All',downloadOrder='Newest',downloadText='';
function transferList(){
 const all=S.downloads||[],running=all.filter(d=>d.status==='Downloading');
 let rows=all.filter(d=>(downloadFilter==='All'||(downloadFilter==='Active'?!d.finished:d.status===downloadFilter))&&(d.name+' '+d.site).toLowerCase().includes(downloadText.toLowerCase()));
 if(downloadOrder==='Largest')rows.sort((a,b)=>Math.max(b.total,b.bytes)-Math.max(a.total,a.bytes));
 if(downloadOrder==='Name')rows.sort((a,b)=>a.name.localeCompare(b.name));
 return rows.map(transferRow).join('')||note('No matching downloads');
}
function downloadPanel(){
 const all=S.downloads||[],running=all.filter(d=>d.status==='Downloading');
 const choose=(id,opts,val)=>'<select aria-label="'+id+'" id="'+id+'">'+opts.map(x=>'<option '+(x===val?'selected':'')+'>'+x+'</option>').join('')+'</select>';
 return '<input id="dlText" placeholder="Search files or sites" value="'+esc(downloadText)+'"><div style="display:flex;gap:6px">'+choose('Status',['All','Active','Completed','Paused','Interrupted','Cancelled'],downloadFilter)+choose('Sort',['Newest','Name','Largest'],downloadOrder)+'</div>'+note(running.length+' downloading · '+Math.round(running.reduce((n,x)=>n+x.speed,0)/1024)+' KiB/s')+(running.length?btn('Pause all','pauseAll'):'')+(all.some(d=>d.status==='Paused')?btn('Resume all','resumeAll'):'')+'<div id="dlList">'+transferList()+'</div>'+line('Clear finished entries','clearTransfers')+note('Files stay on disk.');
}
document.addEventListener('input',e=>{
 if(e.target.id==='dlText')downloadText=e.target.value;
 else if(e.target.id==='Status')downloadFilter=e.target.value;
 else if(e.target.id==='Sort')downloadOrder=e.target.value;
 else return;
 $('dlList').innerHTML=transferList();
});
function transferRow(d){
 const running=d.status==='Downloading',paused=d.status==='Paused',done=d.status==='Completed';
 const percent=d.total>0?Math.max(0,Math.min(100,Math.floor(d.bytes/d.total*100))):null;
 const size=n=>n<1024?n+' B':n<1048576?(n/1024).toFixed(1)+' KiB':format(n);
 const when=new Date(d.stamp).toLocaleString();
 const time=d.eta>0?(d.eta<60?d.eta+'s':Math.ceil(d.eta/60)+' min')+' left':'Estimating…';
 const progress='<progress aria-label="Download progress" max="100" '+(percent==null?'':'value="'+percent+'"')+'></progress>';
 return '<div class="entry transfer"><strong dir="auto">'+esc(d.name)+'</strong>'+note(d.site+' · '+when)+(running||paused?progress:'')+note([d.status,d.verdict,size(d.bytes)+(percent==null?'':' of '+size(d.total)+' ('+percent+'%)'),running&&d.speed?size(d.speed)+'/s':'',running?time:''].filter(Boolean).join(' · '))+(running?btn('Pause','pause',d.id):d.resume?btn('Resume','resume',d.id):'')+(running||paused?btn('Cancel','cancel',d.id):done?btn('Show in folder','showfile',d.id):'')+(d.finished?btn('Forget','forgetFile',d.id):'')+'</div>'
}
function siteOptions(){
 let host='';try{host=new URL(T.url).hostname.replace(/\.$/,'')}catch{}
 let html=toggle('night','Dark websites','off')+toggle('shield','Ad and tracker blocking')+line('Per-site performance','panel','sites');
 if(!host)return html+note('Open a website to set an exception.');
 html+=heading(host);
 for(const [key,name] of [['night','Dark mode'],['shield','Block ads and trackers']]){
  const own=P[key+'@'+host],enabled=(own||pref(key,key==='night'?'off':'on'))==='on';
  html+=line(name+' · '+(enabled?'On':'Off')+(own?'':' (default)'),'siteRule',key)+(own?btn('Use default','ruleReset',key):'');
 }
 return html+note(T.blocked+' requests blocked. Reload to reapply ad rules to existing content.')+line('Reload page','reload')+line('Privacy and filter lists','panel','privacy');
}
function siteRows(){
 if(!S.sites?.length)return note('Open a website to see its resource usage.');
 return note('Main renderers in this window. Shared processes across hosts are excluded. Traffic is counted while performance or tab panels are open.')+(S.sites||[]).map(x=>'<div class="entry">'+line(x.host,'tabId',x.id)+note(x.count+' tabs · '+x.sleep+' asleep · '+x.blocks+' blocked')+note((x.ram<0?'RAM —':format(x.ram))+' · '+(x.cpu<0?'CPU —':x.cpu.toFixed(1)+'% CPU')+(x.shared?' · shared renderer':''))+note(format(x.net)+' received')+'</div>').join('')||'';
}
function qrPanel(){
 let url='';try{let u=new URL(T.url);if(/^https?:$/.test(u.protocol)){u.hash='';u.search='';url=u.href}}catch{}
 return note('Generated on this device. Query and fragment removed by default. Check the text before sharing.')+'<textarea id="qrText" maxlength="1600" aria-label="QR content">'+esc(url)+'</textarea>'+btn('Generate','makeQr')+(url?btn('Use full URL','fullQr'):'')+'<div style="text-align:center;margin:14px 0"><canvas id="qrCanvas" style="max-width:100%;height:auto;image-rendering:pixelated" hidden></canvas><p id="qrError"></p><div id="qrActions" hidden>'+btn('Copy image','qrCopy')+btn('Save PNG','qrSave')+'</div></div>';
}
function drawQr(){
 let str=$('qrText').value,canvas=$('qrCanvas');
 canvas.hidden=$('qrActions').hidden=true;$('qrError').textContent='';
 if(!str.trim())return;
 try{
  if(new TextEncoder().encode(str).length>1600)throw Error();
  qrcode.stringToBytes=qrcode.stringToBytesFuncs['UTF-8'];
  const code=qrcode(0,'M');code.addData(str,'Byte');code.make();
  const n=code.getModuleCount(),k=Math.max(4,Math.floor(950/(n+8)));
  canvas.width=canvas.height=k*(n+8);const ctx=canvas.getContext('2d');ctx.fillStyle='#fff';ctx.fillRect(0,0,canvas.width,canvas.height);ctx.fillStyle='#000';
  for(let y=0;y<n;y++)for(let x=0;x<n;x++)if(code.isDark(y,x))ctx.fillRect((x+4)*k,(y+4)*k,k,k);
  canvas.hidden=$('qrActions').hidden=false;
 }catch{$('qrError').textContent='Use a shorter link or text (up to 1,600 UTF-8 bytes).'}
}

function renderPanel(){
 const k=S.panel;let html='',title=k[0].toUpperCase()+k.slice(1);
 const protectedSite=t=>t.url&&(P.exclude||'').split(',').some(h=>h.trim().toLowerCase()===new URL(t.url).hostname);
 const tab=(t,i)=>'<div class="entry" data-tabid="'+t.id+'"><div class="row"><span class="siteBadge">'+siteBadge(t.url)+'</span>'+btn((t.released?'↻ ':t.sleeping?'☾ ':'')+t.title,'tabId',t.id,'clip',t.url)+btn('×','close',i)+'</div>'+note(t.url||'Homepage')+(t.meter?note(t.meter):'')+note((t.policy?t.policy+' · ':'')+format(t.bytes)+' received · '+t.blocked+' blocked')+btn(t.pinned?'Unpin':'Pin','pin',i)+btn('Duplicate','duplicate',i)+(t.released?btn('Reload','select',i):t.url?btn(t.muted?'Unmute':'Mute','mute',i):'')+(i!==S.idx&&t.url&&!t.sleeping&&!t.released&&!t.pinned&&!protectedSite(t)?btn('Sleep','sleep',i):'')+(t.url?line(protectedSite(t)?'✓ Always awake · allow sleep':'Keep this site awake','protect',i):'')+'</div>';
 if(k==='menu'||k==='commands'){
  if(k==='commands')html='<input id="filter" autofocus placeholder="Search commands">';
  html+=line(P.layout==='classic'?'Switch to Original layout':'Switch to Classic layout','layout')+line('Settings','panel','preferences')+line('Split view','panel','split')+line('Tab group…','panel','groups')+line('Screenshot','panel','capture')+line('Translate page','panel','translate')+line('Terminal','panel','settings')+'<div class="row">'+btn('−','zoom',-1)+btn(T.zoom+'%','zoom',0)+btn('+','zoom',1)+'</div>'+menu.filter(x=>(x[1]!=='restore'||S.restore)&&(x[1]!=='undo'||S.closed.length)&&(T.url||!['dev','print','save','full'].includes(x[1])&&x[2]!=='find')).map(x=>line(...x)).join('');
 }else if(k==='settings'){title=P.layout==='classic'?'Settings':'Terminal';html=settings()}
 else if(k==='modes')html=modes();
 else if(k==='workspaces')html=note('Save this window’s sites as a named group. Reopen them together without replacing your current tabs.')+'<div class="row"><input id="groupName" maxlength="40" placeholder="Study, Flight planning…">'+btn('Save','groupName')+'</div>'+S.groups.map(g=>'<div class="entry row">'+btn(g.name+' · '+g.count,'openGroup',g.name,'clip')+btn('×','removeGroup',g.name,'','Remove group')+'</div>').join('');
 else if(k==='tabs'||k==='music'){
  html=S.tabs.map((t,i)=>k==='tabs'||t.media||t.muted?tab(t,i):'').join('');
  if(k==='tabs')html='<input id="tabQuery" type="search" autofocus placeholder="Search tabs by title or address"><p id="matchCount"></p>'+line('Sleep eligible tabs','sleepAll')+line('Wake all tabs','wakeAll')+note('Renderer totals may be shared between tabs. Network bytes accumulate while Tabs or Performance is open. Warm tabs stay ready for quick switches.')+html;
  if(k==='music')html=line(S.pip?'Return floating video':'Picture in picture','pip')+(html||note('No tabs playing audio.'))+line('Open Spotify','link','https://open.spotify.com/');
  else html+=(S.restore?line('Restore previous session','restore'):'')+heading('Recently closed')+S.closed.map((x,i)=>line(x.name,'undo',i)).join('');
 }else if(k==='history')html=line('Clear history and recently closed','clearhistory')+S.history.map(x=>line(x.name||x.url,'go',x.url)).join('');
 else if(k==='bookmarks'){
  html=S.priv?'':line('Import from another browser','panel','migration');
  for(const f of new Set(S.bookmarks.map(l=>l.folder)))html+=heading(f||'Unfiled')+S.bookmarks.map((x,i)=>x.folder!==f?'':'<div class="row">'+btn(x.name,'go',x.url,'clip',x.url)+btn('Move','folder',i)+btn('×','remove',i)+'</div>').join('');
 }else if(k==='links')html=shortcuts().map(([n,u],i)=>heading('Shortcut '+(i+1))+'<input data-key="name'+i+'" value="'+esc(n)+'"><input data-key="url'+i+'" value="'+esc(u)+'">'+line('Open '+n,'go',u)).join('');
 else if(k==='performance')html=line('Per-site performance','panel','sites')+note(P.ram&&P.ram!=='off'?'Memory target '+P.ram+' MiB · '+S.residentMiB+' MiB used'+(S.overBudget?' · conserving memory':''):'RAM target off')+line('Ghost and Gaming Mode','panel','modes')+'<div id="stats">'+(stats||note('Sampling processes…'))+'</div>'+heading('This window')+note(S.tabs.length+' tabs · '+S.tabs.filter(t=>t.sleeping).length+' asleep · '+S.tabs.filter(t=>t.released).length+' released')+S.tabs.map((t,i)=>'<div class="entry">'+btn((t.released?'↻ ':t.sleeping?'☾ ':'')+t.title,'select',i,'line')+(t.meter?note(t.meter):'')+note((t.policy?t.policy+' · ':'')+format(t.bytes)+' received · '+t.blocked+' blocked')+'</div>').join('')+line('Individual tab controls','panel','tabs')+note('Private RAM counts resident pages unique to each process. Totals include this window’s profile, interface and host. Shared renderer figures can overlap. Network counts bytes observed while Tabs or Performance is open. See Tabs for renderer totals.');
 else if(k==='recovery'){
  title='Recover your session';
  html=line('Emergency safe mode','panel','emergency')+note('Your last session ended unexpectedly. Restore '+S.restore+' tabs in '+S.recovery.length+' windows? Only selected tabs load immediately.')+line('Restore windows','restore')+line('Discard saved session','discardRecovery')+line('Decide later','dismiss');
 }else if(k==='migration'){
  title='Import browser data';
  html=S.priv?note('Use a normal window to import.'):note('Open a profile folder such as Default or Profile 1. Select Bookmarks or Preferences, then review the import.')+line('Microsoft Edge','migrate','Edge')+line('Google Chrome','migrate','Chrome')+line('Bookmarks HTML file','import')+note('Keeps bookmark folders and skips duplicate addresses. Available settings include your home page, search engine and download folder. Passwords and cookies stay in the original browser.');
 }else if(k==='downloads')html=downloadPanel();
 else if(k==='passkeys'){
  title='Windows Hello';
  html=heading('Passkeys')+note(S.helloStatus||'Checking Windows Hello…')+line('Check again','hello','refresh')+
   heading('On this device')+line('Manage passkeys in Windows ↗','hello','manage')+line('Set up Windows Hello ↗','hello','setup')+
   heading('Sign in on a website')+note('Choose “Sign in with a passkey” on a supported HTTPS site. Confirm the site name in the Windows prompt, then use your PIN, face or fingerprint.')+
   heading('Create a passkey')+note('Open the website’s security settings and choose Add passkey. Select this Windows device to save it locally. The browser has no password vault.')+
   (S.priv?note('A passkey you create in a private window can stay on your device after the window closes.'):'');
 }
 else if(k==='access'){
  title='Accessibility';html=toggle('large','Larger controls and text','off')+toggle('contrast','High contrast','off')+toggle('motion','Interface animations')+note('F6 moves between the page and address bar. Use the arrow keys on a tab, Home or End to jump, Delete to close, and Shift + F10 for tab actions. Ctrl + plus or minus zooms a website.')
 }else if(k==='backups'){
  title='Backups and recovery';html=S.priv?note('Backups are unavailable in private windows.'):note('Up to five encrypted snapshots on this PC. Includes bookmarks, settings, workspaces and saved tab links. Restoring requires this Windows account. Cookies, download history and passwords are excluded.')+line('Back up now','backup','save')+heading('Restore a snapshot')+(S.backups||[]).map(r=>line(r.date,'backup',r.id)).join('')+line('Delete saved snapshots','backup','delete')
 }
 else if(k==='dns'){
  title='Secure DNS';
  html=heading('Windows DNS over HTTPS')+note('Uses your current Windows resolvers. These settings affect all apps. A registered template alone does not confirm encrypted traffic.')+S.dnsInfo.split(/\r?\n/).map(note).join('')+line('Refresh status','dns')+(S.priv?'':line('Enable on supported resolvers…','enableDoh'))+line('Windows network settings','networkSettings')+note('Lookups for unsupported resolvers remain unchanged. Your browser can still open HTTP websites.')
 }else if(k==='emergency'){
  title=S.safe?'Safe mode active':'Emergency safe mode';
  html=S.safe?note('Extensions are off. This private window uses clean settings. Closing it leaves your regular session intact.')+line('Load saved links without opening them','savedPages')+line('Troubleshoot this tab','panel','diagnose'):note('Start a separate private window without extensions or saved settings. Your regular windows stay open.')+line('Open safe mode','emergency')+note('You can also hold Shift while starting the browser.')
 }else if(k==='diagnose'){
  title='Troubleshoot website';const d=S.diagnostic;
  html=heading(d.host||'No website selected')+note('WebView2 '+d.runtime+' · '+(d.online?'Network interface available':'No network interface'))+note(d.issue||'No navigation error reported')+(d.host?note('Ad filter '+(d.shield?'on':'off')+' · Dark mode '+(d.night?'on':'off')+' · '+d.blocked+' requests blocked')+note(d.threat?'Listed by threat protection':'Threat protection stays on during testing.')+line(d.compat?'Restore tab settings and reload':'Test without ad filter or dark mode','compat')+note('Temporary for this tab and host. Reloading may discard edits.')+line('Reload page','reload')+(S.priv?'':line('Open address in private window','freshSite'))+line('Check site permissions','panel','privacy'):'')+line('Check DNS','dns')+line('Emergency safe mode','panel','emergency')
 }
 else if(k==='sites'){title='Site performance';html=siteRows()}
 else if(k==='siteTools'){title='Website controls';html=siteOptions()}
 else if(k==='qr'){title='QR code';html=qrPanel()}
 else if(k==='alerts'){title='Site notifications';html=S.priv?note('Private notifications are blocked.'):toggle('alerts','Allow notifications')+line('Manage site permissions','panel','privacy')+note('Only HTTPS sites with permission can send alerts. This list clears when you close the window.')+(S.alerts||[]).map(x=>note(x)).join('')+line('Clear list','clearAlerts')}
  else if(k==='find')html='<input autofocus id="term" placeholder="Find text and press Enter">'+btn('Previous','prev')+btn('Next','next');
 else if(k==='security'){title='Security';html=line('Secure DNS','dns')+heading('Malware and phishing')+note('HaGeZi Threat Intelligence Mini · '+S.threatStatus)+note('Blocks listed websites and requests even with the privacy shield off.')+heading('Ads and trackers')+note(S.brave?'Brave adblock-rust · built-in network rules':'Brave engine unavailable · basic rules only')+toggle('shield','Privacy shield')+line('Per-site controls','panel','siteTools')+heading('Download scanning')+note('ClamAV · '+S.scanStatus)+note('Scans files up to 256 MiB locally. A warning or failed scan leaves a .partial file. Check Downloads for results.')+(S.priv?'':S.checking?note('Checking for updates…'):line('Refresh threat list and signatures','refreshSecurity'))+line('View downloads','panel','downloads');}
 else if(k==='privacy')html=line('Security','panel','security')+line('Website appearance & blocking','panel','siteTools')+(S.priv?'':toggle('advanced','HaGeZi extended blocking','off')+note(S.filterStatus)+line('Refresh list','refreshFilters'))+line('Windows Hello & passkeys','panel','passkeys')+heading('Website and file protection')+note('SmartScreen checks are requested from WebView2. Windows policy applies. This browser blocks certificate errors and warns about risky file types.')+toggle('shield','Tracker and ad blocking')+note(T.blocked+' requests blocked in this tab. Strict tracking prevention when enabled.')+(S.priv?'':note('Password saving and form autofill are disabled.')+select('cookies','Cookies',['keep','clear on exit'],'keep'))+line('Clear local history','clearhistory')+(T.url?line('Delete cookies for this address','cookies')+line('Clear site data and cache','clear')+heading('Saved permissions · click to reset')+'<div id="profile">'+profile+'</div>':note('Open a website to manage cookies and permissions.'));
 else if(k==='extensions')html=S.priv?note('Extensions are unavailable in private mode.'):line('Install from ZIP','zip')+line('Load unpacked folder','ext')+note('Use trusted sources. Some extensions require browser features unavailable here.')+'<div id="profile">'+profile+'</div>';
 else if(k==='chat'){title='ChatGPT';html=note('Review the draft. Copy it and paste in ChatGPT when ready. Nothing is sent automatically.')+line('Reference this page','reference')+line('Summarise this page','summary')+line('Explain selected text','selection')+'<textarea id="draft" placeholder="Ask a question">'+esc(draft)+'</textarea>'+line('Copy draft and open ChatGPT','copy')+line('Open ChatGPT','chat');}
 html+=extraPanel(k);
 const markup=k==='preferences'?preferences():'<div class="row"><h2 class="grow">'+esc(title)+'</h2>'+btn('×','dismiss')+'</div>'+html;
 if(markup!==lastPanelMarkup){
  const focused=document.activeElement,restoreFocus=$('drawer').contains(focused)&&focused.dataset.a;
  $('drawer').innerHTML=markup;
  if(restoreFocus)[...$('drawer').querySelectorAll('button')].find(x=>x.dataset.a===restoreFocus&&x.dataset.v===focused.dataset.v)?.focus({preventScroll:true});
  for(const field of $('drawer').querySelectorAll('input:not([aria-label]),select:not([aria-label]),textarea:not([aria-label])'))field.setAttribute('aria-label',field.placeholder||field.dataset.key||field.id||'Setting');
  lastPanelMarkup=markup;
  if(k==='tabs')tabFilter();if(k==='qr')drawQr();
  if(P.layout==='classic'){
   for(const b of $('drawer').querySelectorAll('button.line,.entrypoint')){
    let a=b.dataset.a,v=b.dataset.v;
    if(a==='go'||a==='undo'){
     const url=a==='go'?v:S.closed[v]?.url;
     b.insertAdjacentHTML('afterbegin','<span class="siteBadge">'+siteBadge(url)+'</span>');
    }else{
     let name=a==='section'?['','layout','performance','privacy','extensions','links','modes'][v]:a==='panel'?v:a==='restore'?'restoreSession':a;
     if(icons[name])b.insertAdjacentHTML('afterbegin',icon(name,16))
    }
   }
  }
 }
}
function action(a,v=''){
 if(a==='ruleReset')return send('siteRule',v,'reset');
 if(a==='fullQr'){$('qrText').value=T.url;return drawQr()}
 if(a==='makeQr')return drawQr();
 if(a==='qrCopy'||a==='qrSave')return send('qrImage',$('qrCanvas').toDataURL().split(',')[1],a==='qrCopy'?'copy':'save');
 if(toolsAction(a,v))return;
 if(a==='layout')return send('pref','layout',P.layout==='classic'?'original':'classic');
 if(a==='groupName'){$('groupName').blur();return send('group',$('groupName').value.trim())}
 if(a==='section'){section=v;terminalLog='';renderPanel();$('drawer').scrollTop=0;revealPanel();$('terminal').focus();return}
 if(a==='rules'){section='2';send('panel','settings');return}
 if(a==='close'&&motion){let el=$('strip').children[+v];if(el){let id=el.dataset.id;el.animate([{opacity:1},{opacity:0,transform:'translateY(-5px)'}],{duration:165,easing:'ease-in-out',fill:'forwards'}).finished.then(()=>{let i=S.tabs.findIndex(x=>x.id===id);if(i>=0)send('close',i)});return}}

 if(a==='toggle')return send('pref',v,pref(v,['game','advanced','vertical','night','large','contrast'].includes(v)?'off':'on')==='on'?'off':'on');
 if(a==='resetWall')return send('pref','wall','');
 if(a==='rebind'){const c=prompt('Ctrl + letter or Shift+letter. Conflicts swap.',S.bindings[v]);if(c)send('key',v,c.toUpperCase().replace(/^SHIFT/,'Shift'));return}
 if(a==='resetAccent')return send('pref','accent','');
 if(a==='folder'){let f=prompt('Bookmark folder',S.bookmarks[v].folder);if(f!==null)send('folder',v,f);return}
 if(a==='summary'||a==='reference')return $('draft').value=draft=(a==='summary'?'Summarise this public page if accessible: ':'Question about ')+T.url;
 if(a==='copy')return send('chat',$('draft').value);
 send(a,v)
}
document.addEventListener('click',e=>{
 const button=e.target.closest('button');
 if(button?.dataset.panel)return send('panel',S.panel===button.dataset.panel?'':button.dataset.panel);
 if(button?.dataset.a)return action(button.dataset.a,button.dataset.v);
 let el=e.target.closest('.tab');if(el)send('select',el.dataset.i)
});
$('reload').onclick=()=>send(T.loading?'stop':'reload');
$('search').onsubmit=e=>{e.preventDefault();send('go',$('query').value)};
$('address').onfocus=e=>e.target.select();
$('strip').onauxclick=e=>{let t=e.target.closest('.tab');if(t&&e.button===1)send('close',t.dataset.i)};
$('strip').oncontextmenu=e=>{e.preventDefault();let t=e.target.closest('.tab');if(t)send('tabMenu',t.dataset.id)};
let dragId='';
$('strip').ondragstart=e=>{
 const t=e.target.closest('.tab');if(!t)return;
 drag=t.dataset.i;dragId=t.dataset.id;
 e.dataTransfer.effectAllowed='move';e.dataTransfer.setData('text/plain','leet-tab-'+dragId);
 send('dragTab',dragId)
};
$('strip').ondragover=e=>{e.preventDefault();e.dataTransfer.dropEffect='move'};
$('strip').ondrop=e=>{
 e.preventDefault();const t=e.target.closest('.tab'),id=e.dataTransfer.getData('text/plain').match(/^leet-tab-([a-f0-9]{32})$/)?.[1];
 if(drag!=null&&t)send('move',drag,t.dataset.i);
 else if(drag==null&&id)send('receiveTab',id,t?.dataset.id||'');
 drag=null
};
$('strip').ondragend=()=>{send('endTabDrag',dragId);drag=null;dragId=''};
document.addEventListener('drop',e=>{if(!e.target.closest('[data-tool]'))e.preventDefault()});
document.onchange=e=>{let k=e.target.dataset.key;if(k){if(k.startsWith('url')&&!/^https?:\/\//i.test(e.target.value))return toast('Use a full HTTP or HTTPS address');send('pref',k,e.target.value)}};
document.oninput=e=>{if(e.target.id==='qrText'){$('qrCanvas').hidden=$('qrActions').hidden=true;}if(e.target.id==='tabQuery')tabFilter();if(e.target.id==='filter')document.querySelectorAll('aside .line').forEach(b=>b.hidden=!b.textContent.toLowerCase().includes(e.target.value.toLowerCase()));if(e.target.id==='draft')draft=e.target.value};
$('strip').addEventListener('keydown',e=>{
 const el=e.target.closest('[role=tab]');if(!el)return;
 const t=el.closest('.tab'),n=S.tabs.length,i=+t.dataset.i;
 const dest={ArrowLeft:(i+n-1)%n,ArrowRight:(i+1)%n,ArrowUp:(i+n-1)%n,ArrowDown:(i+1)%n,Home:0,End:n-1,Enter:i,' ':i}[e.key];
 if(dest!=null){e.preventDefault();tabFocus=dest!==i;send('select',dest,'keyboard')}
 else if(e.key==='Delete'){e.preventDefault();tabFocus=true;send('close',i)}
 else if(e.key==='F10'&&e.shiftKey){e.preventDefault();send('tabMenu',t.dataset.id)}
});
document.onkeydown=e=>{
 if(e.key!=='Enter')return;let v=e.target.value?.trim();
 switch(e.target.id){
 case 'tabQuery':document.querySelector('#drawer [data-tabid]:not([hidden]) [data-a=tabId]')?.click();break;
 case 'address':send('go',v);break;
 case 'term':send('find',v);break;
 case 'filter':document.querySelector('aside .line:not([hidden])')?.click();break;
 case 'groupName':action('groupName');break;
 case 'terminal':commandLine(v);break;
 }
};
chrome.webview.addEventListener('message',e=>{
 const d=e.data;
 if(d.kind==='siteIcon'){
  if(siteIcons.size>=150)siteIcons.delete(siteIcons.keys().next().value);
  siteIcons.set(d.source,d.png);
  if(S)paint({...S,bookmarks:null,history:null,notice:''});
 }
 if(d.kind==='thumb'&&d.id===hoverId)hoverTab([...$('strip').children].find(x=>x.dataset.id===d.id),d.id,d.data);
 if(d.kind==='groupTarget'){targetGroup=d.id;if(S.panel==='groups')renderPanel()}
 if(d.kind==='state')paint(d);
 if(d.kind==='focus'){$('address').focus();$('address').select()}
 if(d.kind==='stats'){
 stats=heading(d.privateKnown?'Private RAM':'Working sets · shared included')+'<strong>'+format(d.memory)+'</strong>'+heading('CPU')+'<strong>'+(d.cpu<0?'…':d.cpu.toFixed(1)+'%')+'</strong>'+heading('Busiest GPU engine')+note(d.gpu)+heading('Network')+note(format(d.bytes)+' · '+format(d.rate)+'/s')+note(d.count+' processes');
 if($('stats'))$('stats').innerHTML=stats;
 }
 if(d.kind==='selection'&&$('draft'))$('draft').value=draft='Explain this selected text: '+d.text;
 if(d.kind===S?.panel&&d.items){
 profile=d.items.map((x,i)=>d.kind==='privacy'?line(x,'resetpermission',i):'<div class="pkg entry">'+note(x.name)+(x.on&&x.popup?btn('Open popup','popup',x.id):'')+btn(x.on?'Disable':'Enable','toggleext',x.id)+btn('Remove','removeext',x.id)+'</div>').join('')||(d.kind==='extensions'?note('No extensions installed.'):'');
 if($('profile'))$('profile').innerHTML=profile;
 }
});
reduced.addEventListener('change',()=>{if(S)paint({...S,bookmarks:null,history:null})});
document.addEventListener('visibilitychange',()=>document.documentElement.classList.toggle('paused',document.hidden));setupFrame();send('ready');

/*
MIT License
Copyright (c) 2009 Kazuhiko Arase

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
*/
//---------------------------------------------------------------------
//
// QR Code Generator for JavaScript
//
// Copyright (c) 2009 Kazuhiko Arase
//
// URL: http://www.d-project.com/
//
// Licensed under the MIT license:
//  http://www.opensource.org/licenses/mit-license.php
//
// The word 'QR Code' is registered trademark of
// DENSO WAVE INCORPORATED
//  http://www.denso-wave.com/qrcode/faqpatent-e.html
//
//---------------------------------------------------------------------

var qrcode = function() {

  //---------------------------------------------------------------------
  // qrcode
  //---------------------------------------------------------------------

  /**
   * qrcode
   * @param typeNumber 1 to 40
   * @param errorCorrectionLevel 'L','M','Q','H'
   */
  var qrcode = function(typeNumber, errorCorrectionLevel) {

    var PAD0 = 0xEC;
    var PAD1 = 0x11;

    var _typeNumber = typeNumber;
    var _errorCorrectionLevel = QRErrorCorrectionLevel[errorCorrectionLevel];
    var _modules = null;
    var _moduleCount = 0;
    var _dataCache = null;
    var _dataList = [];

    var _this = {};

    var makeImpl = function(test, maskPattern) {

      _moduleCount = _typeNumber * 4 + 17;
      _modules = function(moduleCount) {
        var modules = new Array(moduleCount);
        for (var row = 0; row < moduleCount; row += 1) {
          modules[row] = new Array(moduleCount);
          for (var col = 0; col < moduleCount; col += 1) {
            modules[row][col] = null;
          }
        }
        return modules;
      }(_moduleCount);

      setupPositionProbePattern(0, 0);
      setupPositionProbePattern(_moduleCount - 7, 0);
      setupPositionProbePattern(0, _moduleCount - 7);
      setupPositionAdjustPattern();
      setupTimingPattern();
      setupTypeInfo(test, maskPattern);

      if (_typeNumber >= 7) {
        setupTypeNumber(test);
      }

      if (_dataCache == null) {
        _dataCache = createData(_typeNumber, _errorCorrectionLevel, _dataList);
      }

      mapData(_dataCache, maskPattern);
    };

    var setupPositionProbePattern = function(row, col) {

      for (var r = -1; r <= 7; r += 1) {

        if (row + r <= -1 || _moduleCount <= row + r) continue;

        for (var c = -1; c <= 7; c += 1) {

          if (col + c <= -1 || _moduleCount <= col + c) continue;

          if ( (0 <= r && r <= 6 && (c == 0 || c == 6) )
              || (0 <= c && c <= 6 && (r == 0 || r == 6) )
              || (2 <= r && r <= 4 && 2 <= c && c <= 4) ) {
            _modules[row + r][col + c] = true;
          } else {
            _modules[row + r][col + c] = false;
          }
        }
      }
    };

    var getBestMaskPattern = function() {

      var minLostPoint = 0;
      var pattern = 0;

      for (var i = 0; i < 8; i += 1) {

        makeImpl(true, i);

        var lostPoint = QRUtil.getLostPoint(_this);

        if (i == 0 || minLostPoint > lostPoint) {
          minLostPoint = lostPoint;
          pattern = i;
        }
      }

      return pattern;
    };

    var setupTimingPattern = function() {

      for (var r = 8; r < _moduleCount - 8; r += 1) {
        if (_modules[r][6] != null) {
          continue;
        }
        _modules[r][6] = (r % 2 == 0);
      }

      for (var c = 8; c < _moduleCount - 8; c += 1) {
        if (_modules[6][c] != null) {
          continue;
        }
        _modules[6][c] = (c % 2 == 0);
      }
    };

    var setupPositionAdjustPattern = function() {

      var pos = QRUtil.getPatternPosition(_typeNumber);

      for (var i = 0; i < pos.length; i += 1) {

        for (var j = 0; j < pos.length; j += 1) {

          var row = pos[i];
          var col = pos[j];

          if (_modules[row][col] != null) {
            continue;
          }

          for (var r = -2; r <= 2; r += 1) {

            for (var c = -2; c <= 2; c += 1) {

              if (r == -2 || r == 2 || c == -2 || c == 2
                  || (r == 0 && c == 0) ) {
                _modules[row + r][col + c] = true;
              } else {
                _modules[row + r][col + c] = false;
              }
            }
          }
        }
      }
    };

    var setupTypeNumber = function(test) {

      var bits = QRUtil.getBCHTypeNumber(_typeNumber);

      for (var i = 0; i < 18; i += 1) {
        var mod = (!test && ( (bits >> i) & 1) == 1);
        _modules[Math.floor(i / 3)][i % 3 + _moduleCount - 8 - 3] = mod;
      }

      for (var i = 0; i < 18; i += 1) {
        var mod = (!test && ( (bits >> i) & 1) == 1);
        _modules[i % 3 + _moduleCount - 8 - 3][Math.floor(i / 3)] = mod;
      }
    };

    var setupTypeInfo = function(test, maskPattern) {

      var data = (_errorCorrectionLevel << 3) | maskPattern;
      var bits = QRUtil.getBCHTypeInfo(data);

      // vertical
      for (var i = 0; i < 15; i += 1) {

        var mod = (!test && ( (bits >> i) & 1) == 1);

        if (i < 6) {
          _modules[i][8] = mod;
        } else if (i < 8) {
          _modules[i + 1][8] = mod;
        } else {
          _modules[_moduleCount - 15 + i][8] = mod;
        }
      }

      // horizontal
      for (var i = 0; i < 15; i += 1) {

        var mod = (!test && ( (bits >> i) & 1) == 1);

        if (i < 8) {
          _modules[8][_moduleCount - i - 1] = mod;
        } else if (i < 9) {
          _modules[8][15 - i - 1 + 1] = mod;
        } else {
          _modules[8][15 - i - 1] = mod;
        }
      }

      // fixed module
      _modules[_moduleCount - 8][8] = (!test);
    };

    var mapData = function(data, maskPattern) {

      var inc = -1;
      var row = _moduleCount - 1;
      var bitIndex = 7;
      var byteIndex = 0;
      var maskFunc = QRUtil.getMaskFunction(maskPattern);

      for (var col = _moduleCount - 1; col > 0; col -= 2) {

        if (col == 6) col -= 1;

        while (true) {

          for (var c = 0; c < 2; c += 1) {

            if (_modules[row][col - c] == null) {

              var dark = false;

              if (byteIndex < data.length) {
                dark = ( ( (data[byteIndex] >>> bitIndex) & 1) == 1);
              }

              var mask = maskFunc(row, col - c);

              if (mask) {
                dark = !dark;
              }

              _modules[row][col - c] = dark;
              bitIndex -= 1;

              if (bitIndex == -1) {
                byteIndex += 1;
                bitIndex = 7;
              }
            }
          }

          row += inc;

          if (row < 0 || _moduleCount <= row) {
            row -= inc;
            inc = -inc;
            break;
          }
        }
      }
    };

    var createBytes = function(buffer, rsBlocks) {

      var offset = 0;

      var maxDcCount = 0;
      var maxEcCount = 0;

      var dcdata = new Array(rsBlocks.length);
      var ecdata = new Array(rsBlocks.length);

      for (var r = 0; r < rsBlocks.length; r += 1) {

        var dcCount = rsBlocks[r].dataCount;
        var ecCount = rsBlocks[r].totalCount - dcCount;

        maxDcCount = Math.max(maxDcCount, dcCount);
        maxEcCount = Math.max(maxEcCount, ecCount);

        dcdata[r] = new Array(dcCount);

        for (var i = 0; i < dcdata[r].length; i += 1) {
          dcdata[r][i] = 0xff & buffer.getBuffer()[i + offset];
        }
        offset += dcCount;

        var rsPoly = QRUtil.getErrorCorrectPolynomial(ecCount);
        var rawPoly = qrPolynomial(dcdata[r], rsPoly.getLength() - 1);

        var modPoly = rawPoly.mod(rsPoly);
        ecdata[r] = new Array(rsPoly.getLength() - 1);
        for (var i = 0; i < ecdata[r].length; i += 1) {
          var modIndex = i + modPoly.getLength() - ecdata[r].length;
          ecdata[r][i] = (modIndex >= 0)? modPoly.getAt(modIndex) : 0;
        }
      }

      var totalCodeCount = 0;
      for (var i = 0; i < rsBlocks.length; i += 1) {
        totalCodeCount += rsBlocks[i].totalCount;
      }

      var data = new Array(totalCodeCount);
      var index = 0;

      for (var i = 0; i < maxDcCount; i += 1) {
        for (var r = 0; r < rsBlocks.length; r += 1) {
          if (i < dcdata[r].length) {
            data[index] = dcdata[r][i];
            index += 1;
          }
        }
      }

      for (var i = 0; i < maxEcCount; i += 1) {
        for (var r = 0; r < rsBlocks.length; r += 1) {
          if (i < ecdata[r].length) {
            data[index] = ecdata[r][i];
            index += 1;
          }
        }
      }

      return data;
    };

    var createData = function(typeNumber, errorCorrectionLevel, dataList) {

      var rsBlocks = QRRSBlock.getRSBlocks(typeNumber, errorCorrectionLevel);

      var buffer = qrBitBuffer();

      for (var i = 0; i < dataList.length; i += 1) {
        var data = dataList[i];
        buffer.put(data.getMode(), 4);
        buffer.put(data.getLength(), QRUtil.getLengthInBits(data.getMode(), typeNumber) );
        data.write(buffer);
      }

      // calc num max data.
      var totalDataCount = 0;
      for (var i = 0; i < rsBlocks.length; i += 1) {
        totalDataCount += rsBlocks[i].dataCount;
      }

      if (buffer.getLengthInBits() > totalDataCount * 8) {
        throw 'code length overflow. ('
          + buffer.getLengthInBits()
          + '>'
          + totalDataCount * 8
          + ')';
      }

      // end code
      if (buffer.getLengthInBits() + 4 <= totalDataCount * 8) {
        buffer.put(0, 4);
      }

      // padding
      while (buffer.getLengthInBits() % 8 != 0) {
        buffer.putBit(false);
      }

      // padding
      while (true) {

        if (buffer.getLengthInBits() >= totalDataCount * 8) {
          break;
        }
        buffer.put(PAD0, 8);

        if (buffer.getLengthInBits() >= totalDataCount * 8) {
          break;
        }
        buffer.put(PAD1, 8);
      }

      return createBytes(buffer, rsBlocks);
    };

    _this.addData = function(data, mode) {

      mode = mode || 'Byte';

      var newData = null;

      switch(mode) {
      case 'Numeric' :
        newData = qrNumber(data);
        break;
      case 'Alphanumeric' :
        newData = qrAlphaNum(data);
        break;
      case 'Byte' :
        newData = qr8BitByte(data);
        break;
      case 'Kanji' :
        newData = qrKanji(data);
        break;
      default :
        throw 'mode:' + mode;
      }

      _dataList.push(newData);
      _dataCache = null;
    };

    _this.isDark = function(row, col) {
      if (row < 0 || _moduleCount <= row || col < 0 || _moduleCount <= col) {
        throw row + ',' + col;
      }
      return _modules[row][col];
    };

    _this.getModuleCount = function() {
      return _moduleCount;
    };

    _this.make = function() {
      if (_typeNumber < 1) {
        var typeNumber = 1;

        for (; typeNumber < 40; typeNumber++) {
          var rsBlocks = QRRSBlock.getRSBlocks(typeNumber, _errorCorrectionLevel);
          var buffer = qrBitBuffer();

          for (var i = 0; i < _dataList.length; i++) {
            var data = _dataList[i];
            buffer.put(data.getMode(), 4);
            buffer.put(data.getLength(), QRUtil.getLengthInBits(data.getMode(), typeNumber) );
            data.write(buffer);
          }

          var totalDataCount = 0;
          for (var i = 0; i < rsBlocks.length; i++) {
            totalDataCount += rsBlocks[i].dataCount;
          }

          if (buffer.getLengthInBits() <= totalDataCount * 8) {
            break;
          }
        }

        _typeNumber = typeNumber;
      }

      makeImpl(false, getBestMaskPattern() );
    };

    _this.createTableTag = function(cellSize, margin) {

      cellSize = cellSize || 2;
      margin = (typeof margin == 'undefined')? cellSize * 4 : margin;

      var qrHtml = '';

      qrHtml += '<table style="';
      qrHtml += ' border-width: 0px; border-style: none;';
      qrHtml += ' border-collapse: collapse;';
      qrHtml += ' padding: 0px; margin: ' + margin + 'px;';
      qrHtml += '">';
      qrHtml += '<tbody>';

      for (var r = 0; r < _this.getModuleCount(); r += 1) {

        qrHtml += '<tr>';

        for (var c = 0; c < _this.getModuleCount(); c += 1) {
          qrHtml += '<td style="';
          qrHtml += ' border-width: 0px; border-style: none;';
          qrHtml += ' border-collapse: collapse;';
          qrHtml += ' padding: 0px; margin: 0px;';
          qrHtml += ' width: ' + cellSize + 'px;';
          qrHtml += ' height: ' + cellSize + 'px;';
          qrHtml += ' background-color: ';
          qrHtml += _this.isDark(r, c)? '#000000' : '#ffffff';
          qrHtml += ';';
          qrHtml += '"/>';
        }

        qrHtml += '</tr>';
      }

      qrHtml += '</tbody>';
      qrHtml += '</table>';

      return qrHtml;
    };

    _this.createSvgTag = function(cellSize, margin, alt, title) {

      var opts = {};
      if (typeof arguments[0] == 'object') {
        // Called by options.
        opts = arguments[0];
        // overwrite cellSize and margin.
        cellSize = opts.cellSize;
        margin = opts.margin;
        alt = opts.alt;
        title = opts.title;
      }

      cellSize = cellSize || 2;
      margin = (typeof margin == 'undefined')? cellSize * 4 : margin;

      // Compose alt property surrogate
      alt = (typeof alt === 'string') ? {text: alt} : alt || {};
      alt.text = alt.text || null;
      alt.id = (alt.text) ? alt.id || 'qrcode-description' : null;

      // Compose title property surrogate
      title = (typeof title === 'string') ? {text: title} : title || {};
      title.text = title.text || null;
      title.id = (title.text) ? title.id || 'qrcode-title' : null;

      var size = _this.getModuleCount() * cellSize + margin * 2;
      var c, mc, r, mr, qrSvg='', rect;

      rect = 'l' + cellSize + ',0 0,' + cellSize +
        ' -' + cellSize + ',0 0,-' + cellSize + 'z ';

      qrSvg += '<svg version="1.1" xmlns="http://www.w3.org/2000/svg"';
      qrSvg += !opts.scalable ? ' width="' + size + 'px" height="' + size + 'px"' : '';
      qrSvg += ' viewBox="0 0 ' + size + ' ' + size + '" ';
      qrSvg += ' preserveAspectRatio="xMinYMin meet"';
      qrSvg += (title.text || alt.text) ? ' role="img" aria-labelledby="' +
          escapeXml([title.id, alt.id].join(' ').trim() ) + '"' : '';
      qrSvg += '>';
      qrSvg += (title.text) ? '<title id="' + escapeXml(title.id) + '">' +
          escapeXml(title.text) + '</title>' : '';
      qrSvg += (alt.text) ? '<description id="' + escapeXml(alt.id) + '">' +
          escapeXml(alt.text) + '</description>' : '';
      qrSvg += '<rect width="100%" height="100%" fill="white" cx="0" cy="0"/>';
      qrSvg += '<path d="';

      for (r = 0; r < _this.getModuleCount(); r += 1) {
        mr = r * cellSize + margin;
        for (c = 0; c < _this.getModuleCount(); c += 1) {
          if (_this.isDark(r, c) ) {
            mc = c*cellSize+margin;
            qrSvg += 'M' + mc + ',' + mr + rect;
          }
        }
      }

      qrSvg += '" stroke="transparent" fill="black"/>';
      qrSvg += '</svg>';

      return qrSvg;
    };

    _this.createDataURL = function(cellSize, margin) {

      cellSize = cellSize || 2;
      margin = (typeof margin == 'undefined')? cellSize * 4 : margin;

      var size = _this.getModuleCount() * cellSize + margin * 2;
      var min = margin;
      var max = size - margin;

      return createDataURL(size, size, function(x, y) {
        if (min <= x && x < max && min <= y && y < max) {
          var c = Math.floor( (x - min) / cellSize);
          var r = Math.floor( (y - min) / cellSize);
          return _this.isDark(r, c)? 0 : 1;
        } else {
          return 1;
        }
      } );
    };

    _this.createImgTag = function(cellSize, margin, alt) {

      cellSize = cellSize || 2;
      margin = (typeof margin == 'undefined')? cellSize * 4 : margin;

      var size = _this.getModuleCount() * cellSize + margin * 2;

      var img = '';
      img += '<img';
      img += '\u0020src="';
      img += _this.createDataURL(cellSize, margin);
      img += '"';
      img += '\u0020width="';
      img += size;
      img += '"';
      img += '\u0020height="';
      img += size;
      img += '"';
      if (alt) {
        img += '\u0020alt="';
        img += escapeXml(alt);
        img += '"';
      }
      img += '/>';

      return img;
    };

    var escapeXml = function(s) {
      var escaped = '';
      for (var i = 0; i < s.length; i += 1) {
        var c = s.charAt(i);
        switch(c) {
        case '<': escaped += '&lt;'; break;
        case '>': escaped += '&gt;'; break;
        case '&': escaped += '&amp;'; break;
        case '"': escaped += '&quot;'; break;
        default : escaped += c; break;
        }
      }
      return escaped;
    };

    var _createHalfASCII = function(margin) {
      var cellSize = 1;
      margin = (typeof margin == 'undefined')? cellSize * 2 : margin;

      var size = _this.getModuleCount() * cellSize + margin * 2;
      var min = margin;
      var max = size - margin;

      var y, x, r1, r2, p;

      var blocks = {
        '██': '█',
        '█ ': '▀',
        ' █': '▄',
        '  ': ' '
      };

      var blocksLastLineNoMargin = {
        '██': '▀',
        '█ ': '▀',
        ' █': ' ',
        '  ': ' '
      };

      var ascii = '';
      for (y = 0; y < size; y += 2) {
        r1 = Math.floor((y - min) / cellSize);
        r2 = Math.floor((y + 1 - min) / cellSize);
        for (x = 0; x < size; x += 1) {
          p = '█';

          if (min <= x && x < max && min <= y && y < max && _this.isDark(r1, Math.floor((x - min) / cellSize))) {
            p = ' ';
          }

          if (min <= x && x < max && min <= y+1 && y+1 < max && _this.isDark(r2, Math.floor((x - min) / cellSize))) {
            p += ' ';
          }
          else {
            p += '█';
          }

          // Output 2 characters per pixel, to create full square. 1 character per pixels gives only half width of square.
          ascii += (margin < 1 && y+1 >= max) ? blocksLastLineNoMargin[p] : blocks[p];
        }

        ascii += '\n';
      }

      if (size % 2 && margin > 0) {
        return ascii.substring(0, ascii.length - size - 1) + Array(size+1).join('▀');
      }

      return ascii.substring(0, ascii.length-1);
    };

    _this.createASCII = function(cellSize, margin) {
      cellSize = cellSize || 1;

      if (cellSize < 2) {
        return _createHalfASCII(margin);
      }

      cellSize -= 1;
      margin = (typeof margin == 'undefined')? cellSize * 2 : margin;

      var size = _this.getModuleCount() * cellSize + margin * 2;
      var min = margin;
      var max = size - margin;

      var y, x, r, p;

      var white = Array(cellSize+1).join('██');
      var black = Array(cellSize+1).join('  ');

      var ascii = '';
      var line = '';
      for (y = 0; y < size; y += 1) {
        r = Math.floor( (y - min) / cellSize);
        line = '';
        for (x = 0; x < size; x += 1) {
          p = 1;

          if (min <= x && x < max && min <= y && y < max && _this.isDark(r, Math.floor((x - min) / cellSize))) {
            p = 0;
          }

          // Output 2 characters per pixel, to create full square. 1 character per pixels gives only half width of square.
          line += p ? white : black;
        }

        for (r = 0; r < cellSize; r += 1) {
          ascii += line + '\n';
        }
      }

      return ascii.substring(0, ascii.length-1);
    };

    _this.renderTo2dContext = function(context, cellSize) {
      cellSize = cellSize || 2;
      var length = _this.getModuleCount();
      for (var row = 0; row < length; row++) {
        for (var col = 0; col < length; col++) {
          context.fillStyle = _this.isDark(row, col) ? 'black' : 'white';
          context.fillRect(row * cellSize, col * cellSize, cellSize, cellSize);
        }
      }
    }

    return _this;
  };

  //---------------------------------------------------------------------
  // qrcode.stringToBytes
  //---------------------------------------------------------------------

  qrcode.stringToBytesFuncs = {
    'default' : function(s) {
      var bytes = [];
      for (var i = 0; i < s.length; i += 1) {
        var c = s.charCodeAt(i);
        bytes.push(c & 0xff);
      }
      return bytes;
    }
  };

  qrcode.stringToBytes = qrcode.stringToBytesFuncs['default'];

  //---------------------------------------------------------------------
  // qrcode.createStringToBytes
  //---------------------------------------------------------------------

  /**
   * @param unicodeData base64 string of byte array.
   * [16bit Unicode],[16bit Bytes], ...
   * @param numChars
   */
  qrcode.createStringToBytes = function(unicodeData, numChars) {

    // create conversion map.

    var unicodeMap = function() {

      var bin = base64DecodeInputStream(unicodeData);
      var read = function() {
        var b = bin.read();
        if (b == -1) throw 'eof';
        return b;
      };

      var count = 0;
      var unicodeMap = {};
      while (true) {
        var b0 = bin.read();
        if (b0 == -1) break;
        var b1 = read();
        var b2 = read();
        var b3 = read();
        var k = String.fromCharCode( (b0 << 8) | b1);
        var v = (b2 << 8) | b3;
        unicodeMap[k] = v;
        count += 1;
      }
      if (count != numChars) {
        throw count + ' != ' + numChars;
      }

      return unicodeMap;
    }();

    var unknownChar = '?'.charCodeAt(0);

    return function(s) {
      var bytes = [];
      for (var i = 0; i < s.length; i += 1) {
        var c = s.charCodeAt(i);
        if (c < 128) {
          bytes.push(c);
        } else {
          var b = unicodeMap[s.charAt(i)];
          if (typeof b == 'number') {
            if ( (b & 0xff) == b) {
              // 1byte
              bytes.push(b);
            } else {
              // 2bytes
              bytes.push(b >>> 8);
              bytes.push(b & 0xff);
            }
          } else {
            bytes.push(unknownChar);
          }
        }
      }
      return bytes;
    };
  };

  //---------------------------------------------------------------------
  // QRMode
  //---------------------------------------------------------------------

  var QRMode = {
    MODE_NUMBER :    1 << 0,
    MODE_ALPHA_NUM : 1 << 1,
    MODE_8BIT_BYTE : 1 << 2,
    MODE_KANJI :     1 << 3
  };

  //---------------------------------------------------------------------
  // QRErrorCorrectionLevel
  //---------------------------------------------------------------------

  var QRErrorCorrectionLevel = {
    L : 1,
    M : 0,
    Q : 3,
    H : 2
  };

  //---------------------------------------------------------------------
  // QRMaskPattern
  //---------------------------------------------------------------------

  var QRMaskPattern = {
    PATTERN000 : 0,
    PATTERN001 : 1,
    PATTERN010 : 2,
    PATTERN011 : 3,
    PATTERN100 : 4,
    PATTERN101 : 5,
    PATTERN110 : 6,
    PATTERN111 : 7
  };

  //---------------------------------------------------------------------
  // QRUtil
  //---------------------------------------------------------------------

  var QRUtil = function() {

    var PATTERN_POSITION_TABLE = [
      [],
      [6, 18],
      [6, 22],
      [6, 26],
      [6, 30],
      [6, 34],
      [6, 22, 38],
      [6, 24, 42],
      [6, 26, 46],
      [6, 28, 50],
      [6, 30, 54],
      [6, 32, 58],
      [6, 34, 62],
      [6, 26, 46, 66],
      [6, 26, 48, 70],
      [6, 26, 50, 74],
      [6, 30, 54, 78],
      [6, 30, 56, 82],
      [6, 30, 58, 86],
      [6, 34, 62, 90],
      [6, 28, 50, 72, 94],
      [6, 26, 50, 74, 98],
      [6, 30, 54, 78, 102],
      [6, 28, 54, 80, 106],
      [6, 32, 58, 84, 110],
      [6, 30, 58, 86, 114],
      [6, 34, 62, 90, 118],
      [6, 26, 50, 74, 98, 122],
      [6, 30, 54, 78, 102, 126],
      [6, 26, 52, 78, 104, 130],
      [6, 30, 56, 82, 108, 134],
      [6, 34, 60, 86, 112, 138],
      [6, 30, 58, 86, 114, 142],
      [6, 34, 62, 90, 118, 146],
      [6, 30, 54, 78, 102, 126, 150],
      [6, 24, 50, 76, 102, 128, 154],
      [6, 28, 54, 80, 106, 132, 158],
      [6, 32, 58, 84, 110, 136, 162],
      [6, 26, 54, 82, 110, 138, 166],
      [6, 30, 58, 86, 114, 142, 170]
    ];
    var G15 = (1 << 10) | (1 << 8) | (1 << 5) | (1 << 4) | (1 << 2) | (1 << 1) | (1 << 0);
    var G18 = (1 << 12) | (1 << 11) | (1 << 10) | (1 << 9) | (1 << 8) | (1 << 5) | (1 << 2) | (1 << 0);
    var G15_MASK = (1 << 14) | (1 << 12) | (1 << 10) | (1 << 4) | (1 << 1);

    var _this = {};

    var getBCHDigit = function(data) {
      var digit = 0;
      while (data != 0) {
        digit += 1;
        data >>>= 1;
      }
      return digit;
    };

    _this.getBCHTypeInfo = function(data) {
      var d = data << 10;
      while (getBCHDigit(d) - getBCHDigit(G15) >= 0) {
        d ^= (G15 << (getBCHDigit(d) - getBCHDigit(G15) ) );
      }
      return ( (data << 10) | d) ^ G15_MASK;
    };

    _this.getBCHTypeNumber = function(data) {
      var d = data << 12;
      while (getBCHDigit(d) - getBCHDigit(G18) >= 0) {
        d ^= (G18 << (getBCHDigit(d) - getBCHDigit(G18) ) );
      }
      return (data << 12) | d;
    };

    _this.getPatternPosition = function(typeNumber) {
      return PATTERN_POSITION_TABLE[typeNumber - 1];
    };

    _this.getMaskFunction = function(maskPattern) {

      switch (maskPattern) {

      case QRMaskPattern.PATTERN000 :
        return function(i, j) { return (i + j) % 2 == 0; };
      case QRMaskPattern.PATTERN001 :
        return function(i, j) { return i % 2 == 0; };
      case QRMaskPattern.PATTERN010 :
        return function(i, j) { return j % 3 == 0; };
      case QRMaskPattern.PATTERN011 :
        return function(i, j) { return (i + j) % 3 == 0; };
      case QRMaskPattern.PATTERN100 :
        return function(i, j) { return (Math.floor(i / 2) + Math.floor(j / 3) ) % 2 == 0; };
      case QRMaskPattern.PATTERN101 :
        return function(i, j) { return (i * j) % 2 + (i * j) % 3 == 0; };
      case QRMaskPattern.PATTERN110 :
        return function(i, j) { return ( (i * j) % 2 + (i * j) % 3) % 2 == 0; };
      case QRMaskPattern.PATTERN111 :
        return function(i, j) { return ( (i * j) % 3 + (i + j) % 2) % 2 == 0; };

      default :
        throw 'bad maskPattern:' + maskPattern;
      }
    };

    _this.getErrorCorrectPolynomial = function(errorCorrectLength) {
      var a = qrPolynomial([1], 0);
      for (var i = 0; i < errorCorrectLength; i += 1) {
        a = a.multiply(qrPolynomial([1, QRMath.gexp(i)], 0) );
      }
      return a;
    };

    _this.getLengthInBits = function(mode, type) {

      if (1 <= type && type < 10) {

        // 1 - 9

        switch(mode) {
        case QRMode.MODE_NUMBER    : return 10;
        case QRMode.MODE_ALPHA_NUM : return 9;
        case QRMode.MODE_8BIT_BYTE : return 8;
        case QRMode.MODE_KANJI     : return 8;
        default :
          throw 'mode:' + mode;
        }

      } else if (type < 27) {

        // 10 - 26

        switch(mode) {
        case QRMode.MODE_NUMBER    : return 12;
        case QRMode.MODE_ALPHA_NUM : return 11;
        case QRMode.MODE_8BIT_BYTE : return 16;
        case QRMode.MODE_KANJI     : return 10;
        default :
          throw 'mode:' + mode;
        }

      } else if (type < 41) {

        // 27 - 40

        switch(mode) {
        case QRMode.MODE_NUMBER    : return 14;
        case QRMode.MODE_ALPHA_NUM : return 13;
        case QRMode.MODE_8BIT_BYTE : return 16;
        case QRMode.MODE_KANJI     : return 12;
        default :
          throw 'mode:' + mode;
        }

      } else {
        throw 'type:' + type;
      }
    };

    _this.getLostPoint = function(qrcode) {

      var moduleCount = qrcode.getModuleCount();

      var lostPoint = 0;

      // LEVEL1

      for (var row = 0; row < moduleCount; row += 1) {
        for (var col = 0; col < moduleCount; col += 1) {

          var sameCount = 0;
          var dark = qrcode.isDark(row, col);

          for (var r = -1; r <= 1; r += 1) {

            if (row + r < 0 || moduleCount <= row + r) {
              continue;
            }

            for (var c = -1; c <= 1; c += 1) {

              if (col + c < 0 || moduleCount <= col + c) {
                continue;
              }

              if (r == 0 && c == 0) {
                continue;
              }

              if (dark == qrcode.isDark(row + r, col + c) ) {
                sameCount += 1;
              }
            }
          }

          if (sameCount > 5) {
            lostPoint += (3 + sameCount - 5);
          }
        }
      };

      // LEVEL2

      for (var row = 0; row < moduleCount - 1; row += 1) {
        for (var col = 0; col < moduleCount - 1; col += 1) {
          var count = 0;
          if (qrcode.isDark(row, col) ) count += 1;
          if (qrcode.isDark(row + 1, col) ) count += 1;
          if (qrcode.isDark(row, col + 1) ) count += 1;
          if (qrcode.isDark(row + 1, col + 1) ) count += 1;
          if (count == 0 || count == 4) {
            lostPoint += 3;
          }
        }
      }

      // LEVEL3

      for (var row = 0; row < moduleCount; row += 1) {
        for (var col = 0; col < moduleCount - 6; col += 1) {
          if (qrcode.isDark(row, col)
              && !qrcode.isDark(row, col + 1)
              &&  qrcode.isDark(row, col + 2)
              &&  qrcode.isDark(row, col + 3)
              &&  qrcode.isDark(row, col + 4)
              && !qrcode.isDark(row, col + 5)
              &&  qrcode.isDark(row, col + 6) ) {
            lostPoint += 40;
          }
        }
      }

      for (var col = 0; col < moduleCount; col += 1) {
        for (var row = 0; row < moduleCount - 6; row += 1) {
          if (qrcode.isDark(row, col)
              && !qrcode.isDark(row + 1, col)
              &&  qrcode.isDark(row + 2, col)
              &&  qrcode.isDark(row + 3, col)
              &&  qrcode.isDark(row + 4, col)
              && !qrcode.isDark(row + 5, col)
              &&  qrcode.isDark(row + 6, col) ) {
            lostPoint += 40;
          }
        }
      }

      // LEVEL4

      var darkCount = 0;

      for (var col = 0; col < moduleCount; col += 1) {
        for (var row = 0; row < moduleCount; row += 1) {
          if (qrcode.isDark(row, col) ) {
            darkCount += 1;
          }
        }
      }

      var ratio = Math.abs(100 * darkCount / moduleCount / moduleCount - 50) / 5;
      lostPoint += ratio * 10;

      return lostPoint;
    };

    return _this;
  }();

  //---------------------------------------------------------------------
  // QRMath
  //---------------------------------------------------------------------

  var QRMath = function() {

    var EXP_TABLE = new Array(256);
    var LOG_TABLE = new Array(256);

    // initialize tables
    for (var i = 0; i < 8; i += 1) {
      EXP_TABLE[i] = 1 << i;
    }
    for (var i = 8; i < 256; i += 1) {
      EXP_TABLE[i] = EXP_TABLE[i - 4]
        ^ EXP_TABLE[i - 5]
        ^ EXP_TABLE[i - 6]
        ^ EXP_TABLE[i - 8];
    }
    for (var i = 0; i < 255; i += 1) {
      LOG_TABLE[EXP_TABLE[i] ] = i;
    }

    var _this = {};

    _this.glog = function(n) {

      if (n < 1) {
        throw 'glog(' + n + ')';
      }

      return LOG_TABLE[n];
    };

    _this.gexp = function(n) {

      while (n < 0) {
        n += 255;
      }

      while (n >= 256) {
        n -= 255;
      }

      return EXP_TABLE[n];
    };

    return _this;
  }();

  //---------------------------------------------------------------------
  // qrPolynomial
  //---------------------------------------------------------------------

  function qrPolynomial(num, shift) {

    if (typeof num.length == 'undefined') {
      throw num.length + '/' + shift;
    }

    var _num = function() {
      var offset = 0;
      while (offset < num.length && num[offset] == 0) {
        offset += 1;
      }
      var _num = new Array(num.length - offset + shift);
      for (var i = 0; i < num.length - offset; i += 1) {
        _num[i] = num[i + offset];
      }
      return _num;
    }();

    var _this = {};

    _this.getAt = function(index) {
      return _num[index];
    };

    _this.getLength = function() {
      return _num.length;
    };

    _this.multiply = function(e) {

      var num = new Array(_this.getLength() + e.getLength() - 1);

      for (var i = 0; i < _this.getLength(); i += 1) {
        for (var j = 0; j < e.getLength(); j += 1) {
          num[i + j] ^= QRMath.gexp(QRMath.glog(_this.getAt(i) ) + QRMath.glog(e.getAt(j) ) );
        }
      }

      return qrPolynomial(num, 0);
    };

    _this.mod = function(e) {

      if (_this.getLength() - e.getLength() < 0) {
        return _this;
      }

      var ratio = QRMath.glog(_this.getAt(0) ) - QRMath.glog(e.getAt(0) );

      var num = new Array(_this.getLength() );
      for (var i = 0; i < _this.getLength(); i += 1) {
        num[i] = _this.getAt(i);
      }

      for (var i = 0; i < e.getLength(); i += 1) {
        num[i] ^= QRMath.gexp(QRMath.glog(e.getAt(i) ) + ratio);
      }

      // recursive call
      return qrPolynomial(num, 0).mod(e);
    };

    return _this;
  };

  //---------------------------------------------------------------------
  // QRRSBlock
  //---------------------------------------------------------------------

  var QRRSBlock = function() {

    var RS_BLOCK_TABLE = [

      // L
      // M
      // Q
      // H

      // 1
      [1, 26, 19],
      [1, 26, 16],
      [1, 26, 13],
      [1, 26, 9],

      // 2
      [1, 44, 34],
      [1, 44, 28],
      [1, 44, 22],
      [1, 44, 16],

      // 3
      [1, 70, 55],
      [1, 70, 44],
      [2, 35, 17],
      [2, 35, 13],

      // 4
      [1, 100, 80],
      [2, 50, 32],
      [2, 50, 24],
      [4, 25, 9],

      // 5
      [1, 134, 108],
      [2, 67, 43],
      [2, 33, 15, 2, 34, 16],
      [2, 33, 11, 2, 34, 12],

      // 6
      [2, 86, 68],
      [4, 43, 27],
      [4, 43, 19],
      [4, 43, 15],

      // 7
      [2, 98, 78],
      [4, 49, 31],
      [2, 32, 14, 4, 33, 15],
      [4, 39, 13, 1, 40, 14],

      // 8
      [2, 121, 97],
      [2, 60, 38, 2, 61, 39],
      [4, 40, 18, 2, 41, 19],
      [4, 40, 14, 2, 41, 15],

      // 9
      [2, 146, 116],
      [3, 58, 36, 2, 59, 37],
      [4, 36, 16, 4, 37, 17],
      [4, 36, 12, 4, 37, 13],

      // 10
      [2, 86, 68, 2, 87, 69],
      [4, 69, 43, 1, 70, 44],
      [6, 43, 19, 2, 44, 20],
      [6, 43, 15, 2, 44, 16],

      // 11
      [4, 101, 81],
      [1, 80, 50, 4, 81, 51],
      [4, 50, 22, 4, 51, 23],
      [3, 36, 12, 8, 37, 13],

      // 12
      [2, 116, 92, 2, 117, 93],
      [6, 58, 36, 2, 59, 37],
      [4, 46, 20, 6, 47, 21],
      [7, 42, 14, 4, 43, 15],

      // 13
      [4, 133, 107],
      [8, 59, 37, 1, 60, 38],
      [8, 44, 20, 4, 45, 21],
      [12, 33, 11, 4, 34, 12],

      // 14
      [3, 145, 115, 1, 146, 116],
      [4, 64, 40, 5, 65, 41],
      [11, 36, 16, 5, 37, 17],
      [11, 36, 12, 5, 37, 13],

      // 15
      [5, 109, 87, 1, 110, 88],
      [5, 65, 41, 5, 66, 42],
      [5, 54, 24, 7, 55, 25],
      [11, 36, 12, 7, 37, 13],

      // 16
      [5, 122, 98, 1, 123, 99],
      [7, 73, 45, 3, 74, 46],
      [15, 43, 19, 2, 44, 20],
      [3, 45, 15, 13, 46, 16],

      // 17
      [1, 135, 107, 5, 136, 108],
      [10, 74, 46, 1, 75, 47],
      [1, 50, 22, 15, 51, 23],
      [2, 42, 14, 17, 43, 15],

      // 18
      [5, 150, 120, 1, 151, 121],
      [9, 69, 43, 4, 70, 44],
      [17, 50, 22, 1, 51, 23],
      [2, 42, 14, 19, 43, 15],

      // 19
      [3, 141, 113, 4, 142, 114],
      [3, 70, 44, 11, 71, 45],
      [17, 47, 21, 4, 48, 22],
      [9, 39, 13, 16, 40, 14],

      // 20
      [3, 135, 107, 5, 136, 108],
      [3, 67, 41, 13, 68, 42],
      [15, 54, 24, 5, 55, 25],
      [15, 43, 15, 10, 44, 16],

      // 21
      [4, 144, 116, 4, 145, 117],
      [17, 68, 42],
      [17, 50, 22, 6, 51, 23],
      [19, 46, 16, 6, 47, 17],

      // 22
      [2, 139, 111, 7, 140, 112],
      [17, 74, 46],
      [7, 54, 24, 16, 55, 25],
      [34, 37, 13],

      // 23
      [4, 151, 121, 5, 152, 122],
      [4, 75, 47, 14, 76, 48],
      [11, 54, 24, 14, 55, 25],
      [16, 45, 15, 14, 46, 16],

      // 24
      [6, 147, 117, 4, 148, 118],
      [6, 73, 45, 14, 74, 46],
      [11, 54, 24, 16, 55, 25],
      [30, 46, 16, 2, 47, 17],

      // 25
      [8, 132, 106, 4, 133, 107],
      [8, 75, 47, 13, 76, 48],
      [7, 54, 24, 22, 55, 25],
      [22, 45, 15, 13, 46, 16],

      // 26
      [10, 142, 114, 2, 143, 115],
      [19, 74, 46, 4, 75, 47],
      [28, 50, 22, 6, 51, 23],
      [33, 46, 16, 4, 47, 17],

      // 27
      [8, 152, 122, 4, 153, 123],
      [22, 73, 45, 3, 74, 46],
      [8, 53, 23, 26, 54, 24],
      [12, 45, 15, 28, 46, 16],

      // 28
      [3, 147, 117, 10, 148, 118],
      [3, 73, 45, 23, 74, 46],
      [4, 54, 24, 31, 55, 25],
      [11, 45, 15, 31, 46, 16],

      // 29
      [7, 146, 116, 7, 147, 117],
      [21, 73, 45, 7, 74, 46],
      [1, 53, 23, 37, 54, 24],
      [19, 45, 15, 26, 46, 16],

      // 30
      [5, 145, 115, 10, 146, 116],
      [19, 75, 47, 10, 76, 48],
      [15, 54, 24, 25, 55, 25],
      [23, 45, 15, 25, 46, 16],

      // 31
      [13, 145, 115, 3, 146, 116],
      [2, 74, 46, 29, 75, 47],
      [42, 54, 24, 1, 55, 25],
      [23, 45, 15, 28, 46, 16],

      // 32
      [17, 145, 115],
      [10, 74, 46, 23, 75, 47],
      [10, 54, 24, 35, 55, 25],
      [19, 45, 15, 35, 46, 16],

      // 33
      [17, 145, 115, 1, 146, 116],
      [14, 74, 46, 21, 75, 47],
      [29, 54, 24, 19, 55, 25],
      [11, 45, 15, 46, 46, 16],

      // 34
      [13, 145, 115, 6, 146, 116],
      [14, 74, 46, 23, 75, 47],
      [44, 54, 24, 7, 55, 25],
      [59, 46, 16, 1, 47, 17],

      // 35
      [12, 151, 121, 7, 152, 122],
      [12, 75, 47, 26, 76, 48],
      [39, 54, 24, 14, 55, 25],
      [22, 45, 15, 41, 46, 16],

      // 36
      [6, 151, 121, 14, 152, 122],
      [6, 75, 47, 34, 76, 48],
      [46, 54, 24, 10, 55, 25],
      [2, 45, 15, 64, 46, 16],

      // 37
      [17, 152, 122, 4, 153, 123],
      [29, 74, 46, 14, 75, 47],
      [49, 54, 24, 10, 55, 25],
      [24, 45, 15, 46, 46, 16],

      // 38
      [4, 152, 122, 18, 153, 123],
      [13, 74, 46, 32, 75, 47],
      [48, 54, 24, 14, 55, 25],
      [42, 45, 15, 32, 46, 16],

      // 39
      [20, 147, 117, 4, 148, 118],
      [40, 75, 47, 7, 76, 48],
      [43, 54, 24, 22, 55, 25],
      [10, 45, 15, 67, 46, 16],

      // 40
      [19, 148, 118, 6, 149, 119],
      [18, 75, 47, 31, 76, 48],
      [34, 54, 24, 34, 55, 25],
      [20, 45, 15, 61, 46, 16]
    ];

    var qrRSBlock = function(totalCount, dataCount) {
      var _this = {};
      _this.totalCount = totalCount;
      _this.dataCount = dataCount;
      return _this;
    };

    var _this = {};

    var getRsBlockTable = function(typeNumber, errorCorrectionLevel) {

      switch(errorCorrectionLevel) {
      case QRErrorCorrectionLevel.L :
        return RS_BLOCK_TABLE[(typeNumber - 1) * 4 + 0];
      case QRErrorCorrectionLevel.M :
        return RS_BLOCK_TABLE[(typeNumber - 1) * 4 + 1];
      case QRErrorCorrectionLevel.Q :
        return RS_BLOCK_TABLE[(typeNumber - 1) * 4 + 2];
      case QRErrorCorrectionLevel.H :
        return RS_BLOCK_TABLE[(typeNumber - 1) * 4 + 3];
      default :
        return undefined;
      }
    };

    _this.getRSBlocks = function(typeNumber, errorCorrectionLevel) {

      var rsBlock = getRsBlockTable(typeNumber, errorCorrectionLevel);

      if (typeof rsBlock == 'undefined') {
        throw 'bad rs block @ typeNumber:' + typeNumber +
            '/errorCorrectionLevel:' + errorCorrectionLevel;
      }

      var length = rsBlock.length / 3;

      var list = [];

      for (var i = 0; i < length; i += 1) {

        var count = rsBlock[i * 3 + 0];
        var totalCount = rsBlock[i * 3 + 1];
        var dataCount = rsBlock[i * 3 + 2];

        for (var j = 0; j < count; j += 1) {
          list.push(qrRSBlock(totalCount, dataCount) );
        }
      }

      return list;
    };

    return _this;
  }();

  //---------------------------------------------------------------------
  // qrBitBuffer
  //---------------------------------------------------------------------

  var qrBitBuffer = function() {

    var _buffer = [];
    var _length = 0;

    var _this = {};

    _this.getBuffer = function() {
      return _buffer;
    };

    _this.getAt = function(index) {
      var bufIndex = Math.floor(index / 8);
      return ( (_buffer[bufIndex] >>> (7 - index % 8) ) & 1) == 1;
    };

    _this.put = function(num, length) {
      for (var i = 0; i < length; i += 1) {
        _this.putBit( ( (num >>> (length - i - 1) ) & 1) == 1);
      }
    };

    _this.getLengthInBits = function() {
      return _length;
    };

    _this.putBit = function(bit) {

      var bufIndex = Math.floor(_length / 8);
      if (_buffer.length <= bufIndex) {
        _buffer.push(0);
      }

      if (bit) {
        _buffer[bufIndex] |= (0x80 >>> (_length % 8) );
      }

      _length += 1;
    };

    return _this;
  };

  //---------------------------------------------------------------------
  // qrNumber
  //---------------------------------------------------------------------

  var qrNumber = function(data) {

    var _mode = QRMode.MODE_NUMBER;
    var _data = data;

    var _this = {};

    _this.getMode = function() {
      return _mode;
    };

    _this.getLength = function(buffer) {
      return _data.length;
    };

    _this.write = function(buffer) {

      var data = _data;

      var i = 0;

      while (i + 2 < data.length) {
        buffer.put(strToNum(data.substring(i, i + 3) ), 10);
        i += 3;
      }

      if (i < data.length) {
        if (data.length - i == 1) {
          buffer.put(strToNum(data.substring(i, i + 1) ), 4);
        } else if (data.length - i == 2) {
          buffer.put(strToNum(data.substring(i, i + 2) ), 7);
        }
      }
    };

    var strToNum = function(s) {
      var num = 0;
      for (var i = 0; i < s.length; i += 1) {
        num = num * 10 + chatToNum(s.charAt(i) );
      }
      return num;
    };

    var chatToNum = function(c) {
      if ('0' <= c && c <= '9') {
        return c.charCodeAt(0) - '0'.charCodeAt(0);
      }
      throw 'illegal char :' + c;
    };

    return _this;
  };

  //---------------------------------------------------------------------
  // qrAlphaNum
  //---------------------------------------------------------------------

  var qrAlphaNum = function(data) {

    var _mode = QRMode.MODE_ALPHA_NUM;
    var _data = data;

    var _this = {};

    _this.getMode = function() {
      return _mode;
    };

    _this.getLength = function(buffer) {
      return _data.length;
    };

    _this.write = function(buffer) {

      var s = _data;

      var i = 0;

      while (i + 1 < s.length) {
        buffer.put(
          getCode(s.charAt(i) ) * 45 +
          getCode(s.charAt(i + 1) ), 11);
        i += 2;
      }

      if (i < s.length) {
        buffer.put(getCode(s.charAt(i) ), 6);
      }
    };

    var getCode = function(c) {

      if ('0' <= c && c <= '9') {
        return c.charCodeAt(0) - '0'.charCodeAt(0);
      } else if ('A' <= c && c <= 'Z') {
        return c.charCodeAt(0) - 'A'.charCodeAt(0) + 10;
      } else {
        switch (c) {
        case ' ' : return 36;
        case '$' : return 37;
        case '%' : return 38;
        case '*' : return 39;
        case '+' : return 40;
        case '-' : return 41;
        case '.' : return 42;
        case '/' : return 43;
        case ':' : return 44;
        default :
          throw 'illegal char :' + c;
        }
      }
    };

    return _this;
  };

  //---------------------------------------------------------------------
  // qr8BitByte
  //---------------------------------------------------------------------

  var qr8BitByte = function(data) {

    var _mode = QRMode.MODE_8BIT_BYTE;
    var _data = data;
    var _bytes = qrcode.stringToBytes(data);

    var _this = {};

    _this.getMode = function() {
      return _mode;
    };

    _this.getLength = function(buffer) {
      return _bytes.length;
    };

    _this.write = function(buffer) {
      for (var i = 0; i < _bytes.length; i += 1) {
        buffer.put(_bytes[i], 8);
      }
    };

    return _this;
  };

  //---------------------------------------------------------------------
  // qrKanji
  //---------------------------------------------------------------------

  var qrKanji = function(data) {

    var _mode = QRMode.MODE_KANJI;
    var _data = data;

    var stringToBytes = qrcode.stringToBytesFuncs['SJIS'];
    if (!stringToBytes) {
      throw 'sjis not supported.';
    }
    !function(c, code) {
      // self test for sjis support.
      var test = stringToBytes(c);
      if (test.length != 2 || ( (test[0] << 8) | test[1]) != code) {
        throw 'sjis not supported.';
      }
    }('\u53cb', 0x9746);

    var _bytes = stringToBytes(data);

    var _this = {};

    _this.getMode = function() {
      return _mode;
    };

    _this.getLength = function(buffer) {
      return ~~(_bytes.length / 2);
    };

    _this.write = function(buffer) {

      var data = _bytes;

      var i = 0;

      while (i + 1 < data.length) {

        var c = ( (0xff & data[i]) << 8) | (0xff & data[i + 1]);

        if (0x8140 <= c && c <= 0x9FFC) {
          c -= 0x8140;
        } else if (0xE040 <= c && c <= 0xEBBF) {
          c -= 0xC140;
        } else {
          throw 'illegal char at ' + (i + 1) + '/' + c;
        }

        c = ( (c >>> 8) & 0xff) * 0xC0 + (c & 0xff);

        buffer.put(c, 13);

        i += 2;
      }

      if (i < data.length) {
        throw 'illegal char at ' + (i + 1);
      }
    };

    return _this;
  };

  //=====================================================================
  // GIF Support etc.
  //

  //---------------------------------------------------------------------
  // byteArrayOutputStream
  //---------------------------------------------------------------------

  var byteArrayOutputStream = function() {

    var _bytes = [];

    var _this = {};

    _this.writeByte = function(b) {
      _bytes.push(b & 0xff);
    };

    _this.writeShort = function(i) {
      _this.writeByte(i);
      _this.writeByte(i >>> 8);
    };

    _this.writeBytes = function(b, off, len) {
      off = off || 0;
      len = len || b.length;
      for (var i = 0; i < len; i += 1) {
        _this.writeByte(b[i + off]);
      }
    };

    _this.writeString = function(s) {
      for (var i = 0; i < s.length; i += 1) {
        _this.writeByte(s.charCodeAt(i) );
      }
    };

    _this.toByteArray = function() {
      return _bytes;
    };

    _this.toString = function() {
      var s = '';
      s += '[';
      for (var i = 0; i < _bytes.length; i += 1) {
        if (i > 0) {
          s += ',';
        }
        s += _bytes[i];
      }
      s += ']';
      return s;
    };

    return _this;
  };

  //---------------------------------------------------------------------
  // base64EncodeOutputStream
  //---------------------------------------------------------------------

  var base64EncodeOutputStream = function() {

    var _buffer = 0;
    var _buflen = 0;
    var _length = 0;
    var _base64 = '';

    var _this = {};

    var writeEncoded = function(b) {
      _base64 += String.fromCharCode(encode(b & 0x3f) );
    };

    var encode = function(n) {
      if (n < 0) {
        // error.
      } else if (n < 26) {
        return 0x41 + n;
      } else if (n < 52) {
        return 0x61 + (n - 26);
      } else if (n < 62) {
        return 0x30 + (n - 52);
      } else if (n == 62) {
        return 0x2b;
      } else if (n == 63) {
        return 0x2f;
      }
      throw 'n:' + n;
    };

    _this.writeByte = function(n) {

      _buffer = (_buffer << 8) | (n & 0xff);
      _buflen += 8;
      _length += 1;

      while (_buflen >= 6) {
        writeEncoded(_buffer >>> (_buflen - 6) );
        _buflen -= 6;
      }
    };

    _this.flush = function() {

      if (_buflen > 0) {
        writeEncoded(_buffer << (6 - _buflen) );
        _buffer = 0;
        _buflen = 0;
      }

      if (_length % 3 != 0) {
        // padding
        var padlen = 3 - _length % 3;
        for (var i = 0; i < padlen; i += 1) {
          _base64 += '=';
        }
      }
    };

    _this.toString = function() {
      return _base64;
    };

    return _this;
  };

  //---------------------------------------------------------------------
  // base64DecodeInputStream
  //---------------------------------------------------------------------

  var base64DecodeInputStream = function(str) {

    var _str = str;
    var _pos = 0;
    var _buffer = 0;
    var _buflen = 0;

    var _this = {};

    _this.read = function() {

      while (_buflen < 8) {

        if (_pos >= _str.length) {
          if (_buflen == 0) {
            return -1;
          }
          throw 'unexpected end of file./' + _buflen;
        }

        var c = _str.charAt(_pos);
        _pos += 1;

        if (c == '=') {
          _buflen = 0;
          return -1;
        } else if (c.match(/^\s$/) ) {
          // ignore if whitespace.
          continue;
        }

        _buffer = (_buffer << 6) | decode(c.charCodeAt(0) );
        _buflen += 6;
      }

      var n = (_buffer >>> (_buflen - 8) ) & 0xff;
      _buflen -= 8;
      return n;
    };

    var decode = function(c) {
      if (0x41 <= c && c <= 0x5a) {
        return c - 0x41;
      } else if (0x61 <= c && c <= 0x7a) {
        return c - 0x61 + 26;
      } else if (0x30 <= c && c <= 0x39) {
        return c - 0x30 + 52;
      } else if (c == 0x2b) {
        return 62;
      } else if (c == 0x2f) {
        return 63;
      } else {
        throw 'c:' + c;
      }
    };

    return _this;
  };

  //---------------------------------------------------------------------
  // gifImage (B/W)
  //---------------------------------------------------------------------

  var gifImage = function(width, height) {

    var _width = width;
    var _height = height;
    var _data = new Array(width * height);

    var _this = {};

    _this.setPixel = function(x, y, pixel) {
      _data[y * _width + x] = pixel;
    };

    _this.write = function(out) {

      //---------------------------------
      // GIF Signature

      out.writeString('GIF87a');

      //---------------------------------
      // Screen Descriptor

      out.writeShort(_width);
      out.writeShort(_height);

      out.writeByte(0x80); // 2bit
      out.writeByte(0);
      out.writeByte(0);

      //---------------------------------
      // Global Color Map

      // black
      out.writeByte(0x00);
      out.writeByte(0x00);
      out.writeByte(0x00);

      // white
      out.writeByte(0xff);
      out.writeByte(0xff);
      out.writeByte(0xff);

      //---------------------------------
      // Image Descriptor

      out.writeString(',');
      out.writeShort(0);
      out.writeShort(0);
      out.writeShort(_width);
      out.writeShort(_height);
      out.writeByte(0);

      //---------------------------------
      // Local Color Map

      //---------------------------------
      // Raster Data

      var lzwMinCodeSize = 2;
      var raster = getLZWRaster(lzwMinCodeSize);

      out.writeByte(lzwMinCodeSize);

      var offset = 0;

      while (raster.length - offset > 255) {
        out.writeByte(255);
        out.writeBytes(raster, offset, 255);
        offset += 255;
      }

      out.writeByte(raster.length - offset);
      out.writeBytes(raster, offset, raster.length - offset);
      out.writeByte(0x00);

      //---------------------------------
      // GIF Terminator
      out.writeString(';');
    };

    var bitOutputStream = function(out) {

      var _out = out;
      var _bitLength = 0;
      var _bitBuffer = 0;

      var _this = {};

      _this.write = function(data, length) {

        if ( (data >>> length) != 0) {
          throw 'length over';
        }

        while (_bitLength + length >= 8) {
          _out.writeByte(0xff & ( (data << _bitLength) | _bitBuffer) );
          length -= (8 - _bitLength);
          data >>>= (8 - _bitLength);
          _bitBuffer = 0;
          _bitLength = 0;
        }

        _bitBuffer = (data << _bitLength) | _bitBuffer;
        _bitLength = _bitLength + length;
      };

      _this.flush = function() {
        if (_bitLength > 0) {
          _out.writeByte(_bitBuffer);
        }
      };

      return _this;
    };

    var getLZWRaster = function(lzwMinCodeSize) {

      var clearCode = 1 << lzwMinCodeSize;
      var endCode = (1 << lzwMinCodeSize) + 1;
      var bitLength = lzwMinCodeSize + 1;

      // Setup LZWTable
      var table = lzwTable();

      for (var i = 0; i < clearCode; i += 1) {
        table.add(String.fromCharCode(i) );
      }
      table.add(String.fromCharCode(clearCode) );
      table.add(String.fromCharCode(endCode) );

      var byteOut = byteArrayOutputStream();
      var bitOut = bitOutputStream(byteOut);

      // clear code
      bitOut.write(clearCode, bitLength);

      var dataIndex = 0;

      var s = String.fromCharCode(_data[dataIndex]);
      dataIndex += 1;

      while (dataIndex < _data.length) {

        var c = String.fromCharCode(_data[dataIndex]);
        dataIndex += 1;

        if (table.contains(s + c) ) {

          s = s + c;

        } else {

          bitOut.write(table.indexOf(s), bitLength);

          if (table.size() < 0xfff) {

            if (table.size() == (1 << bitLength) ) {
              bitLength += 1;
            }

            table.add(s + c);
          }

          s = c;
        }
      }

      bitOut.write(table.indexOf(s), bitLength);

      // end code
      bitOut.write(endCode, bitLength);

      bitOut.flush();

      return byteOut.toByteArray();
    };

    var lzwTable = function() {

      var _map = {};
      var _size = 0;

      var _this = {};

      _this.add = function(key) {
        if (_this.contains(key) ) {
          throw 'dup key:' + key;
        }
        _map[key] = _size;
        _size += 1;
      };

      _this.size = function() {
        return _size;
      };

      _this.indexOf = function(key) {
        return _map[key];
      };

      _this.contains = function(key) {
        return typeof _map[key] != 'undefined';
      };

      return _this;
    };

    return _this;
  };

  var createDataURL = function(width, height, getPixel) {
    var gif = gifImage(width, height);
    for (var y = 0; y < height; y += 1) {
      for (var x = 0; x < width; x += 1) {
        gif.setPixel(x, y, getPixel(x, y) );
      }
    }

    var b = byteArrayOutputStream();
    gif.write(b);

    var base64 = base64EncodeOutputStream();
    var bytes = b.toByteArray();
    for (var i = 0; i < bytes.length; i += 1) {
      base64.writeByte(bytes[i]);
    }
    base64.flush();

    return 'data:image/gif;base64,' + base64;
  };

  //---------------------------------------------------------------------
  // returns qrcode function.

  return qrcode;
}();

// multibyte support
!function() {

  qrcode.stringToBytesFuncs['UTF-8'] = function(s) {
    // http://stackoverflow.com/questions/18729405/how-to-convert-utf8-string-to-byte-array
    function toUTF8Array(str) {
      var utf8 = [];
      for (var i=0; i < str.length; i++) {
        var charcode = str.charCodeAt(i);
        if (charcode < 0x80) utf8.push(charcode);
        else if (charcode < 0x800) {
          utf8.push(0xc0 | (charcode >> 6),
              0x80 | (charcode & 0x3f));
        }
        else if (charcode < 0xd800 || charcode >= 0xe000) {
          utf8.push(0xe0 | (charcode >> 12),
              0x80 | ((charcode>>6) & 0x3f),
              0x80 | (charcode & 0x3f));
        }
        // surrogate pair
        else {
          i++;
          // UTF-16 encodes 0x10000-0x10FFFF by
          // subtracting 0x10000 and splitting the
          // 20 bits of 0x0-0xFFFFF into two halves
          charcode = 0x10000 + (((charcode & 0x3ff)<<10)
            | (str.charCodeAt(i) & 0x3ff));
          utf8.push(0xf0 | (charcode >>18),
              0x80 | ((charcode>>12) & 0x3f),
              0x80 | ((charcode>>6) & 0x3f),
              0x80 | (charcode & 0x3f));
        }
      }
      return utf8;
    }
    return toUTF8Array(s);
  };

}();

(function (factory) {
  if (typeof define === 'function' && define.amd) {
      define([], factory);
  } else if (typeof exports === 'object') {
      module.exports = factory();
  }
}(function () {
    return qrcode;
}));
