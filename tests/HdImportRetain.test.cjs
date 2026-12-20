
"use strict";
const fs=require("node:fs"),path=require("node:path"),a=require("node:assert/strict");
const html=fs.readFileSync(process.argv[2]||path.join(__dirname,"..","CommunityHD.html"),"utf8");
const start=html.indexOf("function compareImportKeepsHd("),end=html.indexOf("function compareStartPosition(",start);
a.ok(start>=0&&end>start,"exact staged helper");
const f=new Function("activeMode","bitmapOK","frameVerified","cmpGeom","cmpLayerVisible",html.slice(start,end)+"\nreturn compareImportKeepsHd;");
const records=[{mergeKey:"one",visits:[{grade:"rough",count:3}]},{mergeKey:"two",visits:[{grade:"validated",count:0}]},{mergeKey:"three",visits:[{}, {grade:"validated",count:1}]}];
function run({mode="hd",ready=true,verified=true,allowed=["validated"],keys}){
 return f(mode,ready,verified,(_r,v,map)=>{a.equal(map,"hd");return v;},(g,map)=>{a.equal(map,"hd");return allowed.includes(g.grade);})(keys,records);
}
a.equal(run({keys:["three"]}),true);a.equal(run({keys:["two"]}),false);
a.equal(run({keys:["one","two"]}),false);a.equal(run({keys:["one"],allowed:["rough"]}),true);a.equal(run({keys:["unknown"]}),false);
a.equal(run({keys:["three"],mode:"route"}),false);a.equal(run({keys:["three"],verified:false}),false);a.equal(run({keys:["three"],ready:false}),false);a.equal(run({keys:[]}),false);
a.match(html,/focusFirstImport\(append,requestedSeed\);/u);
a.match(html,/const lacksHD=primaryLacksHD&&!compareImportKeepsHd\(automaticCompareKeys\);/u);
console.log("Retain verified HD only for a real grade-enabled projected sample from a seeded segment; no effect on one-file, other map, unready, unverified, hidden or unselected.");
