'use strict';
const fs=require("node:fs"),vm=require("node:vm"),A=require("node:assert/strict"),path=require("node:path");
const h=fs.readFileSync(path.join(__dirname,"..","CommunityHD.html"),"utf8");
const source=h.match(/const refTypes=Object\.freeze[\s\S]*?(?=let poiNativeLoad=)/)[0], checks=new Map(), writes=[];
const ctx=vm.createContext({$:k=>{if(!checks.has(k))checks.set(k,{});return checks.get(k);},location:{protocol:"file:"},localStorage:{getItem:k=>(k==="silktrail-marker-prefs-v1"?"[1,0,72]":null),setItem:(k,v)=>writes.push([k,v])},privacyView:{enabled:false},drawMap(){},simpleUpdate(){},ensurePoi(){}});
vm.runInContext(source,ctx);
const ev=s=>vm.runInContext(s,ctx);
for (const invalid of [null,"","[]","{}","[1,3,255]","[1,2,0]","[2,1,-1]","[2,2,512]","[1,2,0,0]","[1,2,\"0\"]","[1,2,1.2]"," ".repeat(50)+"[1,2,255]"])A.equal(ev("poiPrefDecode("+JSON.stringify(invalid)+")"),null,invalid);
A.equal(ev("JSON.stringify(poiPrefDecode('[2,0,-1]'))"),'{"mode":0,"custom":-1}');
ev("poiPrefInit()");A.equal(ev("poiActiveMask()"),0);A.equal(checks.get("ref-bench").checked,true);A.equal(checks.get("ref-rosaryString").checked,true);A.equal(writes.length,0);
ev("poiPrefApply(2)");A.equal(ev("poiActiveMask()"),511);A.deepEqual(writes.at(-1),["silktrail-marker-prefs-v2","[2,2,72]"]);
ev("poiPrefApply(1)");A.equal(ev("poiActiveMask()"),72);A.equal(ev("poiChecked('rosaryString')"),true);A.equal(ev("poiChecked('rosary')"),false);
ev("privacyView.enabled=true;poiPrefApply(0)");A.equal(ev("poiActiveMask()"),72);A.equal(writes.length,2);
ev("privacyView.enabled=false;poiPrefApply(1,0);poiPrefApply(0)");A.deepEqual(writes.at(-1),["silktrail-marker-prefs-v2","[2,0,0]"]);
const parse=h.match(/function legacyPoint\(pos\)[\s\S]*?(?=function setFrameInfo\()/)[0];
const pins=vm.createContext({W:20500,H:15000,itemTypes:{rosaryitem:"串",rosary:"散",mask:"面具碎片"},arrowNames:{},own:(o,k)=>Object.hasOwn(o,k)?o[k]:null});
vm.runInContext(parse,pins);
const q=(name,uid,pos=[-100,200])=>({name,uid,pos});
const p=pins.oldParse({id:"Silksong",interactiveMap:{dim:{w:131072,h:131072},url:"/ss_v3/test/"},categories:[
 {id:"rosary",list:[q("Rosaries",1),q("Rosaries",2,[-50,1400]),q("Rosary Chest",9)]},
 {id:"rosaryitem",list:[q("Frayed Rosary String",10),q("Pale Rosary Necklace",19),q("Rosary String Dispenser",21),q("Unmapped label",24)]},
 {id:"mask",list:[q("Mask Shard",18)]}
]});
A.deepEqual(Array.from(p,x=>[x.id,x.ref,x.type,x.kindLabel]),[[1,"rosary","item","散念珠"],[9,"rosary","item","念珠宝箱"],[10,"rosaryString","item","朽损念珠串"],[19,"rosaryString","item","苍白念珠项链"],[21,"rosaryString","item","念珠串分配器"],[24,"rosaryString","item","念珠串／项链参考"],[18,"item","item","面具碎片"]]);
console.log("PASS marker flags (strict-only, privacy no writes, all/custom/hide) and separate pinned-style rosary types/out-of-image rejection.");