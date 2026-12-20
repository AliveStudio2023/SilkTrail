"use strict";
// These wholly fictional, local fixtures model file structures, not actual play.
const a=require("node:assert/strict"),fs=require("node:fs"),p=require("node:path");
const target=p.resolve(process.argv[2]||"silktrail-demo-output");
fs.mkdirSync(target,{recursive:true});
const utf=(n,s)=>fs.writeFileSync(p.join(target,n),s,{flag:"wx"});
const scenario=(i,room,w,h)=> {
 let n=0;
 const base=Date.UTC(2040,0,2,0,i);
 const row=(kind,o={})=>({schema:1,run:"synthetic-run-"+i,session:"synthetic-session-"+i,n:++n,slot:i,game:"1.1.33404",source:"external-sample",utc:new Date(base+n*400).toISOString(),elapsedMs:n*400,kind,visit:1,stroke:1,...o});
 return [
  row("session",{id:"synthetic-demonstration",label:"虚构演示 · 非游戏实录"}),
  row("room",{id:room,room,evidence:{gameVersion:"1.1.33404",coordinateSystem:"world-room",rawSceneId:room,sceneWidth:w,sceneHeight:h}}),
  row("point",{id:"hero",room,x:22+i,y:15}),
  row("point",{id:"hero",room,x:27+i,y:18}),
  row("collectable",{id:"item/DemoBundle",label:"演示物品",room,count:1,x:29+i,y:18}),
  row("point",{id:"hero",room,x:32+i,y:18}),
  row("bench",{id:"atBench",label:"演示长椅",room,count:1,confidence:"observed-bench-state",observedAfterUtc:new Date(base+6*400).toISOString()}),
  row("stop",{id:"recorder-quit"})
 ].map(JSON.stringify).join("\n")+"\n";
};
a([1,2].every(Number.isSafeInteger));
utf("demo-a.synthetic.jsonl",scenario(1,"demo_a",120,50));
utf("demo-b.synthetic.jsonl",scenario(2,"demo_b",150,70));
const guide={
 type:"silktrail-video-guide",version:1,game:null,source:"video",parts:[{id:"p1",title:"虚构演示片段（不含视频）",durationSec:100}],
 nodes:[{part:"p1",timeSec:2,overallSec:2,title:"示例：场内起点",kind:"start",locationConfidence:"unknown"},
        {part:"p1",timeSec:45,overallSec:45,title:"示例：第二阶段",kind:"note",locationConfidence:"unknown"}]
};
utf("demo-guide.synthetic.json",JSON.stringify(guide,null,2)+"\n");
console.log("Synthetic examples created, no game assets or player data: "+target);
