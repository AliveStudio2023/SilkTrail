
const fs=require("node:fs"),vm=require("node:vm"),a=require("node:assert/strict"),path=require("node:path");
const html=fs.readFileSync(path.join(__dirname,"..","CommunityHD.html"),"utf8");
const src=html.match(/async function inspectPickedLogs\(files,append,ticket,guard,strict,directReplacement=false\)\{[\s\S]+?\n\}\n(?=const PIN_SHA)/)?.[0];
a.ok(src,"actual shared JSONL importer source scope");
const stub=`
 const LOG_LIMIT=64*1024,encoder=new TextEncoder();
 let watches={tracks:0,reset:0,loads:0,notices:[]},fileTicket=1,logBytes=42;let lastMultiImport=null,compareOn=false;
 let prev={mergeKey:"same",visits:[]},logRows=new Map([["a",{key:"a",signature:"same",row:{kind:"a"}}]]),runs=[prev],focus=0;
 let node={textContent:""};const $=()=>node;
 const route=()=>runs[0],simpleLogFailure=()=>{},simpleAfterLog=()=>{},focusFirstImport=()=>{};
 const recordAppendStatus=(s="",w=false)=>watches.notices.push([s,w]);
 const parseInput=s=>({bad:s==="corrupt"?1:0,rows:s==="identical"?[{key:"a",signature:"same",row:{kind:"a"}}]:s==="valid"?[{key:"b",signature:"new",row:{kind:"b"}}]:[]});
 const tracks=rows=>{watches.tracks++;return rows.length>=2?[{mergeKey:"same",visits:[]}]:[];};
 const resetHdFootProjection=()=>watches.reset++,loadRuns=()=>watches.loads++;
`;
const x=vm.runInThisContext(`(()=>{${stub}${src}\nreturn {apply:inspectPickedLogs,watches,get:()=>[runs,logRows]};})()`);
const file=s=>({size:s.length,text:async()=>s});
(async()=>{
 const old=x.get();
 for(const rows of [["corrupt"],["valid","corrupt"],[""],["identical"],["identical","identical"]]){
  const result=await x.apply(rows.map(file),true,1,()=>true,false);
  a.equal(result,rows[0]==="identical");a.equal(x.get()[0],old[0]);a.equal(x.get()[1],old[1]);
 }
 a.equal(x.watches.tracks,0);a.equal(x.watches.reset,0);a.equal(x.watches.loads,0);
 a.ok(await x.apply([file("valid")],true,1,()=>true,false));a.equal(x.watches.tracks,1);a.equal(x.watches.loads,1);
 console.log("Atomic append: no downstream rebuild or identity changes for invalid/mixed/empty/only duplicates, valid rows commit once.");
})().catch(e=>{console.error(e);process.exitCode=1});
