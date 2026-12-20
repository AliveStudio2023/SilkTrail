
"use strict";
const fs=require("node:fs"),p=require("node:path"),a=require("node:assert/strict");
const src=fs.readFileSync(process.argv[2]||p.join(__dirname,"..","CommunityHD.html"),"utf8");
const s=src.indexOf("/* ST-OVERLAY-EVENT-01:"),e=src.indexOf("const saveGroupBooks=new Map()",s),i=src.indexOf("function compareRecordedStart("),j=src.indexOf("function compareMostRecent(",i);
a.ok(s>=0&&e>s&&i>=0&&j>i);
const model=new Function(src.slice(i,j)+"\n"+src.slice(s,e)+"\nreturn {proof:compareEventProof,show:compareEventDescription,kind:compareEventKind};")();
const t="2026-12-20T10:00:00.000000100Z",t2="2026-12-20T10:00:00.000000200Z";
const normal={kind:"boss",game:"1.1.33404",count:1,id:"defeatedMossMother",utc:t2,observedAfterUtc:t,source:"external-sample",confidence:"observed-victory-flag",label:"String not a boss catalog"};
const show=(x,r={patch:"1.1.33404"})=>model.show({...x,compareProof:model.proof(x)},r,model.kind(x));
a.equal(show(normal).full,"击败 苔藓之母");
for(const x of [
 {...normal,id:"defeatedUnknownName"}, {...normal,id:"DefeatedMossMother"}, {...normal,source:"static-reference"},
 {...normal,game:undefined}, {...normal,game:"0.1"}, {...normal,count:0}, {...normal,confidence:"guessed"},
 {...normal,observedAfterUtc:t2.replace("200","300")}, {...normal,observedAfterUtc:"2026-12-20T10:00:00"},
])a(!show(x).confirmedBoss);
a(!show(normal,{patch:null}).confirmedBoss);
a.equal(show({...normal,kind:"collectable",id:"item/Rosary_Set_Frayed",label:"alias",confidence:null}).full,"库存净增 · 腐朽的念珠串");
a.equal(model.kind({kind:"currency"}),null);
a.equal(show({...normal,kind:"bench",id:"atBench",label:"在长椅休息",confidence:"observed-bench-state"}).full,"在长椅休息");
a.match(src,/compareEventPaint\("hd",ink,s\)/u);a.match(src,/compareEventPaint\("route",routeInk,s\)/u);
console.log("Event truth: positive strict local 24-boss flag, 10 evidence negatives, no currency pickup or raw boss promotion, typed alias, truthful bench.");
