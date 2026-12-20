"use strict";
const el=id=>document.getElementById(id), atlas=window.TRAIL_ATLAS||[], dict=window.TRAIL_NAMES||{};
const reward=new Set(["collectable","tool","crest","progress","currency"]), milestone=new Set(["boss","bench","death","area","ending"]);
const label={session:"记录开始",room:"进入房间",stop:"记录结束",collectable:"物品",tool:"工具",crest:"纹章",progress:"进度",ending:"结局",currency:"资源",gap:"未连续观测",boss:"首领",bench:"长椅",death:"阵亡",area:"区域到访"};
const reason={"new-game":"观察到新开局","slot-resume":"继续记录旧档","existing-or-unknown":"从现有进度开始",menu:"返回菜单","game-quit":"退出游戏","plugin-unload":"插件停止","new-run":"新开周目",transition:"场景切换",cutscene:"过场"};
const ids=["pharloom","undersea"], hash="08af9fc2461982f499632fcba49008490481024153beb5315074760d5a55a532", patch="1.1.33404";
const artDefault="公开源码版使用虚构房间示意；实际房间只显示局部足迹和时间线。";
const roomIndex=new Map(), geos=new Map(), camera=new Map(), suppress=new Map();
for(const l of atlas){
 const m=new Map(); geos.set(l.id,m);
 for(const [id,x,y,w,h] of l.rooms){
  const k=id.toLowerCase(), r={x:l.w*x,y:l.h*y,w:l.w*w,h:l.h*h,id,l:l.id};
  if(!m.has(k))m.set(k,r);else m.set(k,null);
  if(!roomIndex.has(k))roomIndex.set(k,r);else roomIndex.set(k,null);
 }
}
let records=[], data=[], visits=[], selected=-1, limit=180, art=new Map(), importSequence=0, selectionMemo="", located=0, unlocated=0;
const key=s=>typeof s==="string"?s.toLowerCase():"", get=(o,k)=>o&&Object.hasOwn(o,key(k))?o[key(k)]:null;
const validText=s=>typeof s==="string"&&s.length>0&&s.length<=300;
const isPoint=e=>Number.isFinite(e.x)&&Number.isFinite(e.y)&&Math.abs(e.x)<=1e6&&Math.abs(e.y)<=1e6;
const isMilestone=e=>milestone.has(e.kind)||(e.kind==="progress"&&e.category==="skill");
const byRoom=s=>roomIndex.get(key(s))||null;
function roomTitle(id, e={}){
 const zone=get(dict.native,e.region)||(validText(e.regionLabel)?e.regionLabel:null);
 const room=get(dict.rooms,id), knownRegion=zone||get(dict.sceneRegion,id);
 return room||((knownRegion?knownRegion+" · ":"")+"未命名房间");
}
function itemTitle(e){
 const mapped=get(dict.items,e.id);
 if(mapped)return mapped+(e.kind==="currency"?" · 余额净增":e.kind==="collectable"&&e.id.startsWith("item/")?" · 库存净增":"");
 if(e.kind==="area")return get(dict.native,e.region||e.id)||(validText(e.regionLabel)?e.regionLabel:"区域名称未校对");
 if(e.kind==="room")return roomTitle(e.id,e);
 if(["session","stop","gap"].includes(e.kind))return reason[e.id]||(validText(e.label)?e.label:"记录状态变化");
 if(e.kind==="boss"&&validText(e.label)&&e.label!==e.id)return e.label;
 if(["bench","death","ending"].includes(e.kind)&&validText(e.label)&&e.label!==e.id)return e.label;
 if(validText(e.label)&&e.label!==e.id&&/[\u3000-\u9fff]/u.test(e.label)&&!/^救出跳蚤 ·|^区域地图 ·| · 库存净增$/u.test(e.label))return e.label;
 if(e.kind==="collectable"&&e.id.startsWith("SavedFlea_"))return "救出跳蚤";
 if(e.kind==="progress"&&/^Has.*Map$/u.test(e.id))return "取得区域地图";
 return ({collectable:"未识别物品",tool:"未识别工具",crest:"未识别纹章",progress:"未识别进度",ending:"结局已记录",boss:"首领记录",bench:"长椅记录",death:"阵亡记录",currency:"资源变化"})[e.kind]||"未识别事件";
}
function parse(s){
 const good=[]; let bad=0;
 for(const l of s.split(/\r?\n/u)){
  if(!l.trim())continue;
  try{
   if(l.length>65536)throw Error();
   const e=JSON.parse(l);
   if(!e||e.schema!==1||!validText(e.run)||!validText(e.session)||!validText(e.kind)||!validText(e.id)||!Number.isSafeInteger(e.n)||e.n<1||typeof e.utc!=="string"||!Number.isFinite(Date.parse(e.utc)))throw Error();
   good.push(e);
  }catch{bad++;}
 }
 return {good,bad};
}
function order(p){
 const dedup=new Set(), start=new Map(), out=[];
 for(const e of p){
  const k=JSON.stringify([e.run,e.session,e.n]), segment=JSON.stringify([e.run,e.session]);
  if(dedup.has(k))continue;
  dedup.add(k);out.push(e);e._s=segment;
  const t=Date.parse(e.utc), first=start.get(segment);
  if(!first||e.n<first.n)start.set(segment,{n:e.n,t});
 }
 return out.sort((a,b)=>a._s===b._s?a.n-b.n:(start.get(a._s).t-start.get(b._s).t||a._s.localeCompare(b._s)));
}
function model(rows){
 const vs=[];let segment=null,i=-1,bridge=null,afterGap=false,roomBeforeGap=null,breakPoint=false;
 for(const e of rows){
  e._v=-1;e._loc=null;e._break=false;
  if(e._s!==segment||e.kind==="session"){segment=e._s;i=-1;bridge=null;roomBeforeGap=null;afterGap=false;}
  if(e.kind==="gap"){roomBeforeGap=vs[i]||roomBeforeGap;breakPoint=true;afterGap=true;i=-1;bridge=null;continue;}
  if(e.kind==="room"){
   const pt=byRoom(e.id);
   vs.push({id:e.id,name:roomTitle(e.id,e),e,pt,points:[],rewards:[],events:[],bridge,section:segment,index:vs.length,afterGap});
   i=vs.length-1;bridge=i;roomBeforeGap=null;afterGap=false;
  }
  // After a reported gap, a room ID alone cannot reattach a point to a previous visit/stroke.
  // Confidence-marked event location may still be shown as a room-level marker WITHOUT a link to that visit.
  const candidate=i>=0?vs[i]:null;
  if(e.kind==="room"||(candidate&&typeof e.room==="string"&&key(e.room)===key(candidate.id)&&
       (e.visit==null||candidate.e.visit==null||e.visit===candidate.e.visit))){
   e._v=i;e._loc=candidate.pt;
   if(/^从此房间开始观察$/u.test(candidate.e.label||""))candidate.baseline=true;
   if(e.kind==="point"&&isPoint(e))candidate.points.push(e);
   else if(reward.has(e.kind))candidate.rewards.push(e);
   if(isMilestone(e))candidate.events.push(e);
  } else if(e.kind==="point"&&afterGap&&roomBeforeGap&&e.visit!=null&&e.visit===roomBeforeGap.e.visit&&key(e.room)===key(roomBeforeGap.id)&&isPoint(e)){
   // Some older logs reacquire the same room after a cutscene without a new entry.
   // Retain samples but force a drawable break even when the source repeats its stroke ID.
   if(breakPoint){e._break=true;breakPoint=false;}
   roomBeforeGap.points.push(e);e._v=roomBeforeGap.index;
  } else if(validText(e.room)){e._loc=byRoom(e.room);}
  if(e.kind==="stop"){i=-1;bridge=null;roomBeforeGap=null;afterGap=false;}
  if(e.kind==="death"){bridge=null;}
 }
 return vs;
}
const tags=new Set(["rect","line","g","circle","text","title","image","path"]);
function se(name,attrs,parent){
 if(!tags.has(name))throw Error();
 const s=document.createElementNS("http://www.w3.org/2000/svg",name);
 for(const [k,v] of Object.entries(attrs))s.setAttribute(k,String(v));parent.appendChild(s);return s;
}
function empty(svg,s){svg.setAttribute("viewBox","0 0 500 240");se("text",{x:250,y:125,fill:"#adc2b9","text-anchor":"middle","font-size":15},svg).textContent=s;}
function txt(svg,x,y,s,more={}){se("text",{x,y,...more},svg).textContent=s;}
function setRecords(input,note){
 records=order(input); el("run").replaceChildren();const seen=new Set();
 for(const e of records){
  if(seen.has(e.run))continue; seen.add(e.run);
  const d=new Date(e.utc).toLocaleDateString("zh-CN");
  el("run").add(new Option((e.slot==="演示"?"演示周目":"档位 "+(e.slot??"未知"))+" · "+d,e.run));
 }
 if(seen.has(selectionMemo))el("run").value=selectionMemo;
 el("notice").textContent=note; selectRun();
}
function selectRun(){
 selectionMemo=el("run").value; data=records.filter(e=>e.run===selectionMemo); visits=model(data);
 selected=visits.length?0:-1;limit=180; located=visits.filter(v=>v.pt).length;unlocated=visits.length-located; resetView(); draw();
}
function full(layer){return {x:0,y:0,w:layer.w,h:layer.h};}
function setCamera(layer,b){
 const home=full(layer), w=Math.min(home.w,Math.max(home.w/24,b.w)), h=w*home.h/home.w;
 const x=Math.max(0,Math.min(home.w-w,b.x)),y=Math.max(0,Math.min(home.h-h,b.y));
 const o={x,y,w,h}; camera.set(layer.id,o);
 el("map-"+layer.id).setAttribute("viewBox",[x,y,w,h].join(" "));return o;
}
function resetView(){for(const l of atlas)setCamera(l,full(l));}
function zoom(l,k,at){
 const b=camera.get(l.id)||full(l), a=at||{x:b.x+b.w/2,y:b.y+b.h/2};
 const w=Math.min(l.w,Math.max(l.w/24,b.w*k)),h=w*l.h/l.w;
 setCamera(l,{x:a.x-(a.x-b.x)*w/b.w,y:a.y-(a.y-b.y)*h/b.h,w,h});
 drawMaps();
}
function pick(i){
 if(i<0||i>=visits.length)return;
 selected=i;const p=visits[i].pt;
 if(p){if(el("layer").value!=="world"&&el("layer").value!==p.l)el("layer").value=p.l;
  const l=atlas.find(l=>l.id===p.l), b=camera.get(p.l);
  if(b&&(p.x+p.w/2<b.x||p.x+p.w/2>b.x+b.w||p.y+p.h/2<b.y||p.y+p.h/2>b.y+b.h))
   setCamera(l,{...b,x:p.x+p.w/2-b.w/2,y:p.y+p.h/2-b.h/2});
 }
 draw();
}
function renderMap(l){
 const map=el("map-"+l.id), b=camera.get(l.id)||full(l); map.replaceChildren();
 const bg=art.get(l.id);
 if(bg)se("image",{href:bg,x:0,y:0,width:l.w,height:l.h,preserveAspectRatio:"none"},map);
 else {
  const frame=se("g",{fill:"#22383c",stroke:"#3b5557","stroke-width":.8},map);
  for(const r of geos.get(l.id).values())if(r)se("rect",{x:r.x,y:r.y,width:r.w,height:r.h,rx:2},frame);
 }
 const markers=new Map(), lines=se("g",{fill:"none",stroke:"#f7ce7e","stroke-opacity":.9,"stroke-width":1.4,"stroke-dasharray":"4 5","pointer-events":"none"},map);
 const center=r=>({x:r.x+r.w/2,y:r.y+r.h/2});
 let count=0;
 for(const v of visits){
  const r=v.pt;if(!r||r.l!==l.id)continue; count++;
  const p=center(r), k=key(v.id);
  const m=markers.get(k)||{...p,vs:[],events:[],label:v.name};m.vs.push(v);markers.set(k,m);
  if(el("hops").checked&&v.bridge!=null){
   const prev=visits[v.bridge],pr=prev.pt;
   if(pr&&pr.l===l.id&&prev.section===v.section){
    const q=center(pr);
    // Never suggest a long jump is a traversal. Even short dashed links are order, not navigation.
    const gx=Math.max(0,Math.max(pr.x,r.x)-Math.min(pr.x+pr.w,r.x+r.w)),gy=Math.max(0,Math.max(pr.y,r.y)-Math.min(pr.y+pr.h,r.y+r.h));
    if(Math.hypot(gx,gy)<=22&&key(prev.id)!==k)se("line",{x1:q.x,y1:q.y,x2:p.x,y2:p.y,"vector-effect":"non-scaling-stroke"},lines);
   }
  }
 }
 const filter=el("filter").value;
 for(const e of data){
  if(!isMilestone(e)||!filterMatches(e,filter)||!e._loc||e._loc.l!==l.id)continue;
  const p=center(e._loc),k=key(e.room),m=markers.get(k)||{...p,vs:[],events:[],label:roomTitle(e.room,e)};
  m.events.push(e); markers.set(k,m);
 }
 const front=se("g",{},map), scale=Math.max(b.w,b.h)/450;
 const display=(m,k)=>{
  const entries=m.vs, first=entries[0],last=entries.at(-1),hot=entries.some(v=>v.index===selected),start=first?.index===0;
  const annot=hot||start||entries.length>1;
  const group=se("g",{class:"marker"+(hot?" focused":""),role:entries.length?"button":"img","aria-label":m.label+(entries.length?" "+entries.length+" 次到访":"")},front);
  if(entries.length)group.setAttribute("tabindex","0");
  const r=(annot?6:4.2)*scale, stroke="#172927";
  if(m.events.length)se("circle",{cx:m.x,cy:m.y,r:r+3.4*scale,fill:"none",stroke:"#efad7a","stroke-width":2*scale},group);
  se("circle",{cx:m.x,cy:m.y,r,fill:hot?"#ffe1a4":start?"#9addbf":entries.length?"#86becb":"#efad7a",stroke,"stroke-width":1.3*scale},group);
  const lines=[];
  if(start)lines.push(first.baseline||first.e.label?"观察起点":"本记录首访");
  if(entries.length)lines.push("进房 "+entries.map(v=>"#"+(v.index+1)).slice(0,20).join("、")+(entries.length>20?" 等共 "+entries.length+" 次":""));
  if(m.events.length)lines.push(...m.events.slice(0,8).map(e=>label[e.kind]+"： "+itemTitle(e)));
  se("title",{},group).textContent=[m.label,...lines].join("\n");
  if(annot&&entries.length){
   const s=hot?"#"+(selected+1):start?"始":"×"+entries.length;
   txt(group,m.x+(9*scale),m.y+(3*scale),s,{fill:hot||start?"#fff2ca":"#d9ebea",stroke,"stroke-width":2.5*scale,"paint-order":"stroke","font-weight":"700","font-size":9*scale});
  }
  if(entries.length){const next=()=>{
   if(suppress.get(l.id))return;
   const pos=entries.findIndex(v=>v.index===selected);pick(entries[(pos+1)%entries.length].index);
  };group.onclick=next;group.onkeydown=e=>{if(e.key==="Enter"||e.key===" "){e.preventDefault();next();}};}
 };
 for(const [k,m] of markers)if(!m.vs.some(v=>v.index===selected))display(m,k);
 for(const [k,m] of markers)if(m.vs.some(v=>v.index===selected))display(m,k);
 el("count-"+l.id).textContent=count+" 次进房"+(bg?" · 原版底图":" · 示意");
}
function drawMaps(){
 const mode=el("layer").value;
 el("atlases").classList.toggle("solo",mode!=="world");
 for(const l of atlas){
  const show=mode==="world"||mode===l.id;el("fig-"+l.id).hidden=!show;if(show)renderMap(l);
 }
 const segments=new Set(data.map(e=>e._s)).size;
 el("mapInfo").textContent=visits.length?("定位 "+located+"/"+visits.length+" 次进房 · "+segments+" 段记录"+(unlocated?" · "+unlocated+" 次只能在时间线上查看":"")+"。虚线只表示相近房间的观测先后；缺口、跨记录段和跨图层不连线。重复点击同一房间可回看每次到访。"):"先导入日志或打开示例。这里保留完整底图范围，不裁切到已到访房间。";
}
function drawRoom(){
 const v=visits[selected], mini=el("mini");
 mini.replaceChildren();el("previous").disabled=selected<=0;el("next").disabled=selected<0||selected+1>=visits.length;
 el("roomName").textContent=v?"#"+(selected+1)+" · "+v.name+(v.baseline?" · 观察起点":v.afterGap?" · 间隔后":""):"尚未选择房间";
 el("roomId").hidden=!v||!el("ids").checked;
 el("roomId").textContent=v?[v.id,roomStamp(v.e)].filter(Boolean).join(" · "):"";
 if(!v){empty(mini,"未选择房间");return;}
 const marks=v.rewards.concat(v.events).filter(isPoint),all=v.points.concat(marks);
 if(!all.length){empty(mini,"这次进房没有位置采样");return;}
 let x1=Infinity,y1=Infinity,x2=-Infinity,y2=-Infinity;
 for(const e of all){x1=Math.min(x1,e.x);y1=Math.min(y1,-e.y);x2=Math.max(x2,e.x);y2=Math.max(y2,-e.y);}
 const w=Math.max(1,x2-x1),h=Math.max(1,y2-y1),p=Math.max(w,h)*.12+.8,s=Math.max(w,h,6)/100;
 mini.setAttribute("viewBox",[x1-p,y1-p,w+2*p,h+2*p].join(" "));
 let d="",last=null;const strokePresent=e=>typeof e.stroke==="string"||Number.isSafeInteger(e.stroke);
 for(const e of v.points){
  if(!e._break&&last&&strokePresent(e)&&last.stroke===e.stroke&&Math.hypot(last.x-e.x,last.y-e.y)<=20)d+=`M${last.x} ${-last.y}L${e.x} ${-e.y}`;
  last=e;
 }
 if(d)se("path",{d,fill:"none",stroke:"#8fdcc5","stroke-width":1.2*s},mini);
 const step=Math.max(1,Math.ceil(v.points.length/2000));
 for(let j=0;j<v.points.length;j+=step){const e=v.points[j];se("circle",{cx:e.x,cy:-e.y,r:s*.85,fill:"#99d9c8"},mini);}
 for(const e of marks){
  const c=se("circle",{cx:e.x,cy:-e.y,r:s*2.4,fill:"#ffd18e",stroke:"#233934","stroke-width":s*.4},mini);
  se("title",{},c).textContent=itemTitle(e);
 }
}
function filterMatches(e,f){return e.kind!=="point"&&(!f||(f==="reward"?reward.has(e.kind):f==="milestone"?isMilestone(e):e.kind===f));}
function roomStamp(e){
 const q=e&&e.evidence;
 if(!q||q.gameVersion!=="1.1.33404"||q.coordinateSystem!=="world-room"||!validText(q.rawSceneId)||q.rawSceneId.length>64||key(q.rawSceneId)!==key(e.id))return "";
 const result=[];
 if([q.sceneWidth,q.sceneHeight].every(n=>Number.isFinite(n)&&n>=1&&n<=10000))result.push("原生 "+q.sceneWidth+"×"+q.sceneHeight);
 if(typeof q.entryGateName==="string"&&/^(?:left|right|top|bottom|bot|door)[0-9]{1,3}$/.test(q.entryGateName))result.push("实测入口 "+q.entryGateName);
 return result.join(" · ");
}

function drawTimeline(){
 const f=el("filter").value, list=data.filter(e=>filterMatches(e,f)), h=el("list");
 h.replaceChildren(); el("summary").textContent=visits.length+" 次进房 · "+new Set(visits.map(v=>key(v.id))).size+" 个房间 · "+data.filter(isMilestone).length+" 条里程碑";
 for(const e of list.slice(0,limit)){
  const li=document.createElement("li"),t=document.createElement("time"),b=document.createElement("button"),main=document.createElement("span"),sub=document.createElement("span");
  t.dateTime=e.utc;t.textContent=new Date(e.utc).toLocaleTimeString("zh-CN",{hour:"2-digit",minute:"2-digit",hour12:false});t.title=new Date(e.utc).toLocaleString("zh-CN");
  const rn=e._v>=0?visits[e._v].name:roomTitle(e.room,e);
  main.textContent=(e.kind==="room"?"#"+(e._v+1):label[e.kind]||"记录")+" · "+itemTitle(e)+(Number.isFinite(e.count)&&e.count>1?" ×"+e.count:"");
  const detail=[];if(e.kind==="room"){const tag=roomStamp(e);if(tag)detail.push(tag);}
  if(e.kind==="room"&&visits[e._v]?.baseline)detail.push("从现有进度开始观察，不一定是首次到房");
  if(isMilestone(e)||reward.has(e.kind))detail.push(e.room?rn:"地点未记录");
  if(e.kind==="area")detail.push("本段首次观察，不等于生涯首次到访");
  if(validText(e.observedAfterUtc))detail.push("在两次观测之间发生");
  if(el("ids").checked)detail.push(e.id+(e.room&&e.room!==e.id?" / "+e.room:""));
  sub.className="sub";sub.textContent=detail.join(" · ");b.type="button";
  b.append(main);if(detail.length)b.append(sub);
  if(e._v>=0)b.onclick=()=>pick(e._v);
  else if(e._loc)b.onclick=()=>{
   const p=e._loc,l=atlas.find(a=>a.id===p.l),w=l.w/4,h=l.h/4;
   if(el("layer").value!=="world")el("layer").value=p.l;
   setCamera(l,{x:p.x+p.w/2-w/2,y:p.y+p.h/2-h/2,w,h});drawMaps();
  };
  else b.setAttribute("aria-disabled","true");
  if(e.kind==="room"&&e._v===selected)li.className="current";
  li.append(t,b);h.append(li);
 }
 el("more").hidden=list.length<=limit;
}
function draw(){drawMaps();drawRoom();drawTimeline();}
function checkManifest(){throw Error("公开源码版没有真实房间坐标库，普通查看器不加载实际底图。");}
function checkPng(buf,l){
 const u=new Uint8Array(buf),d=new DataView(buf);
 if(u.length<24||![137,80,78,71,13,10,26,10].every((v,i)=>u[i]===v)||d.getUint32(8)!==13||String.fromCharCode(...u.slice(12,16))!=="IHDR")throw Error("不是有效的 PNG 头。");
 const w=d.getUint32(16),h=d.getUint32(20);
 if(w!==l.w||h!==l.h)throw Error("图片尺寸不匹配。需要 "+l.w+" × "+l.h+"（"+l.id+"）。");
}
function readPNG(f,l){return new Promise(async(resolve,reject)=>{
 let url;
 try{
  if(!f||f.size<24||f.size>24*1024*1024)throw Error("图片缺失或超过 24 MB。");
  checkPng(await f.slice(0,24).arrayBuffer(),l);url=URL.createObjectURL(f);
  const decoded=new Image();decoded.src=url;await decoded.decode();
  if(decoded.naturalWidth!==l.w||decoded.naturalHeight!==l.h)throw Error("PNG 无法按原尺寸解码。");
  resolve(url);
 }catch(e){if(url)URL.revokeObjectURL(url);reject(e);}
});}
function setArt(next){
 for(const u of art.values())URL.revokeObjectURL(u);
 art=next;el("dropPack").hidden=!art.size;resetView();drawMaps();
}
async function loadPack(files){
 const rootFiles=new Map();let root=null;
 for(const f of files){
  const p=f.webkitRelativePath?.split("/");
  if(!p||p.length!==2)continue;
  if(root!==null&&root!==p[0])throw Error("请一次只选择一个地图文件夹。");
  root=p[0];if(rootFiles.has(f.name))throw Error("文件名重复。");
  rootFiles.set(f.name,f);
 }
 const m=rootFiles.get("manifest.json");
 if(!m||m.size>16384)throw Error("未找到小写的 manifest.json；请直接选择地图文件夹。");
 checkManifest(JSON.parse(await m.text()));
 const next=new Map();
 try{
  for(const id of ids){const l=atlas.find(x=>x.id===id);if(!l)throw Error("投影配置缺少图层。");next.set(id,await readPNG(rootFiles.get(id+".png"),l));}
  return next;
 }catch(e){for(const v of next.values())URL.revokeObjectURL(v);throw e;}
}
function sampleLog(){
 let n=0,room=null,visit=0;const d=[],append=(kind,id,extra={})=>{
  if(kind==="room"){room=id;visit++;}
  d.push({schema:1,utc:new Date(1730000000000+n*9000).toISOString(),n:++n,session:"demo",run:"DEMO",slot:"演示",room,visit,kind,id,...extra});
 };
 append("session","existing-or-unknown");append("room","Tut_01",{label:"从此房间开始观察",regionLabel:"苔穴"});
 append("point","hero",{x:0,y:0,stroke:1});append("point","hero",{x:7,y:3,stroke:1});
 append("area","MOSS_CAVE",{regionLabel:"苔穴"});append("bench","bench",{label:"在长椅休息"});
 append("room","Bone_06");append("collectable","SavedFlea_Bone_06");
 append("room","Bone_07");append("room","Bone_06");append("progress","hasNeedleThrow",{label:"丝之矛",category:"skill"});
 append("gap","transition",{room:null});append("room","Bay_Fort_01",{regionLabel:"劫掠者堡垒"});
 append("boss","example",{label:"演示首领"});append("death","death",{label:"阵亡"});
 append("room","Bay_Fort_02");append("stop","menu"); return d;
}
function install(){
 el("run").onchange=selectRun;el("layer").onchange=drawMaps; el("hops").onchange=drawMaps;
 el("filter").onchange=()=>{limit=180;drawMaps();drawTimeline();}; el("ids").onchange=()=>{drawTimeline();drawRoom();};
 el("reset").onclick=()=>{resetView();drawMaps();};el("more").onclick=()=>{limit+=240;drawTimeline();};
 el("previous").onclick=()=>pick(selected-1);el("next").onclick=()=>pick(selected+1);
 el("files").onchange=async ev=>{
  const files=Array.from(ev.target.files);if(!files.length)return;ev.target.value="";
  try{
   if(files.reduce((n,f)=>n+f.size,0)>50*1024*1024)throw Error("一次请勿超过 50 MB；可分组查看。");
   const loaded=[];let bad=0;
   for(const f of files){const v=parse(await f.text());for(const e of v.good)loaded.push(e);bad+=v.bad;}
   setRecords(loaded,loaded.length?"已读取 "+files.length+" 份日志。"+(bad?" 已跳过 "+bad+" 行无效或截断记录。":""):"没有读到有效记录"+(bad?"（跳过 "+bad+" 行）":"")+"。");
  }catch(e){el("notice").textContent="读取失败："+e.message;}
 };
 el("demo").onclick=()=>setRecords(sampleLog(),"示例数据：房间取自参考 atlas，进房、物品、首领和阵亡均为演示，不是你的存档。");
 el("dropPack").onclick=()=>{importSequence++;setArt(new Map());el("packStatus").textContent=artDefault;};
 el("pack").onchange=async e=>{
  const files=Array.from(e.target.files);e.target.value="";if(!files.length)return;
  const ticket=++importSequence;
  try{
   const next=await loadPack(files);
   if(ticket!==importSequence){for(const v of next.values())URL.revokeObjectURL(v);return;}
   setArt(next);
   el("packStatus").textContent="已载入本地 1.1.33404 原版底图：纺络与地下海（验证投影标识、尺寸和可解码性）。图片不会写入或上传。";
  }catch(err){if(ticket===importSequence)el("packStatus").textContent="未载入地图："+err.message+(art.size?" 原有底图未变。":" 继续使用房间示意。");}
 };
 for(const l of atlas){
  el("in-"+l.id).onclick=()=>zoom(l,.7);el("out-"+l.id).onclick=()=>zoom(l,1/.7);
  const m=el("map-"+l.id);let start=null;
  m.addEventListener("wheel",e=>{
   if(!e.ctrlKey)return;e.preventDefault();
   const inv=m.getScreenCTM()?.inverse();let at;
   if(inv)at=new DOMPoint(e.clientX,e.clientY).matrixTransform(inv);
   zoom(l,e.deltaY>0?1.15:1/1.15,at);
  },{passive:false});
  m.addEventListener("pointerdown",e=>{
   if(e.button!==0)return;const matrix=m.getScreenCTM(); if(!matrix)return;
   start={id:e.pointerId,x:e.clientX,y:e.clientY,b:{...camera.get(l.id)},factor:Math.hypot(matrix.a,matrix.b),drag:false};suppress.set(l.id,false);
  });
  m.addEventListener("pointermove",e=>{
   if(!start||start.id!==e.pointerId||!start.factor)return;
   const dx=e.clientX-start.x,dy=e.clientY-start.y;
   if(!start.drag&&Math.hypot(dx,dy)<6)return;
   if(!start.drag){start.drag=true;suppress.set(l.id,true);m.setPointerCapture(e.pointerId);m.classList.add("panning");}
   setCamera(l,{...start.b,x:start.b.x-dx/start.factor,y:start.b.y-dy/start.factor});
  });
  const end=e=>{
   if(!start||start.id!==e.pointerId)return;
   if(start.drag)m.classList.remove("panning"); start=null;
   setTimeout(()=>suppress.set(l.id,false),30);
  };
  m.addEventListener("pointerup",end);m.addEventListener("pointercancel",end);m.addEventListener("lostpointercapture",end);
 }
 resetView();draw();
}
if(typeof module==="object"&&module.exports)module.exports={parse,order,model,checkManifest,checkPng,filterMatches,roomTitle,itemTitle,byRoom,sampleLog,roomStamp};
else install();
