const fs=require("node:fs"),path=require("node:path"),vm=require("node:vm"),assert=require("node:assert/strict");
const src=fs.readFileSync(path.join(__dirname,"../CommunityHD.html"),"utf8");
const a=src.indexOf("const hdNativeReopen="),b=src.indexOf("function openNativeHd",a);assert(a>=0&&b>a);
const nodes={nativeHdOverviewAsset:{textContent:'"stub"'},"hdReopenPack":{hidden:true,disabled:false}};
let calls=[],redraws=0;const sandbox={location:{protocol:"file:"},activeMode:"hd",privacyView:{enabled:false},bitmapOK:false,frameSeq:7,
 document:{activeElement:{},body:{}},m:{focus(){}},$:(k)=>nodes[k],drawMap:()=>redraws++,mountNativeHd:async(ticket,keep)=>{calls.push({ticket,keep});return true;}};
const js=vm.createContext(sandbox);vm.runInContext(src.slice(a,b),js);
const run=s=>vm.runInContext(s,js);
(async()=>{
 assert.equal(run("hdNativeRetryAvailable()"),false);
 run("hdNativeReopen.removed=true");assert.equal(run("hdNativeRetryAvailable()"),true);
 run("hdNativeRetryUi()");assert.equal(nodes.hdReopenPack.hidden,false);
 await run("reopenNativeHd()");assert.deepEqual(calls,[{ticket:8,keep:true}]);assert(redraws>=2);
 sandbox.location.protocol="https:";assert.equal(run("hdNativeRetryAvailable()"),false);
 sandbox.location.protocol="file:";sandbox.privacyView.enabled=true;assert.equal(run("hdNativeRetryAvailable()"),false);
 sandbox.privacyView.enabled=false;nodes.nativeHdOverviewAsset.textContent="null";assert.equal(run("hdNativeRetryAvailable()"),false);
 nodes.nativeHdOverviewAsset.textContent='"stub"';sandbox.mountNativeHd=async()=>{throw Error("bad");};
 await run("reopenNativeHd()");assert.match(run("hdNativeReopen.message"),/未通过核对/);
 assert(!src.slice(a,b).includes("mountTiles(null"));assert.match(src,/if\(!hdNativeReopen.removed&&!nativeAttempted/);
 assert.match(src,/const priorView=retainView&&cam\?\{\.\.\.cam\}:null/);
 assert.match(src,/if\(priorView\)adjust\(priorView\);else if\(frameVerified&&runs.length\)near\(\)/);
 assert.match(src,/function drawMap\(\)[\s\S]{30,350}mapFocusRestore/);
 assert.match(src,/const manualRecovery=style==="hd"&&hdNativeReopen.removed&&!bitmapOK/);
 console.log("HD reopen intent, scope, camera isolation, fail-closed behavior and inherited focus wrapper passed.");
})().catch(e=>{console.error(e);process.exitCode=1});
