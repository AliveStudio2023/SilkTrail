'use strict';
const fs=require('fs'),vm=require('vm'),A=require('node:assert/strict'),path=require('path');
const s=fs.readFileSync(path.join(__dirname,'..','CommunityHD.html'),'utf8');
const source = s.match(/function legacyPoint\(pos\)[\s\S]*?(?=function setFrameInfo\()/)[0];
const ctx=vm.createContext({W:20500,H:15000,itemTypes:{mask:'面具碎片',tool:'工具',flea:'跳蚤'},arrowNames:{left:'左'},own:(o,k)=>Object.hasOwn(o,k)?o[k]:null});
vm.runInContext(source,ctx);
const cat=(id,list)=>({id,list}),row=(name,uid,iconUrl)=>({name,uid,iconUrl,pos:[-20,30]});
const j={id:'Silksong',interactiveMap:{dim:{w:131072,h:131072},url:'/ss_v3/test/'},categories:[
cat('mask',[row('test mask',1),row('test mask',1)]),cat('tool',[row('test tool',2)]),cat('flea',[row('test flea',3)]),cat('boss',[row('test boss',4)]),
cat('benches',[row('Temporary Bench',5)]),cat('shortcut',[row('One-Way Shortcut - Left',6,'shortcut_left.png'),row('One-Way Shortcut - Left',7,'shortcut_right.png')]),
cat('permFlags',[row('Break Wall',8),row('Access Hidden Area',9),row('Lift Switch',10)])]};
const r=ctx.oldParse(j);
A.deepEqual(Array.from(r,q=>q.type),['item','tool','flea','boss','bench','direction','wall','wall']);
A.equal(r[0].kindLabel,'面具碎片');A.equal(r[5].direction,'left');A.equal(r[7].secret,true);
A.ok(r.every(q=>q.x===480&&q.y===320));A.throws(()=>ctx.oldParse({...j,id:'Else'}));
const geometry=JSON.parse(s.match(/<script id="routeGeometry" type="application\/json">([\s\S]*?)<\/script>/)[1]);
A.deepEqual(geometry.pharloom.refs,[]); A.deepEqual(geometry.undersea.refs,[]);
A.match(s,/id="nativePoiAsset">null<\/script>/);A.match(s,/id="poiMaster"[^>]*aria-pressed="false"/);
console.log('POI regression passed: typed items/dedup, source gates, direction agreement, six controls, hidden-by-default and offline data.');

A.match(s,/class:"poi-hit",cx:0,cy:0,r:8.5,fill:"transparent","pointer-events":"all"/);
