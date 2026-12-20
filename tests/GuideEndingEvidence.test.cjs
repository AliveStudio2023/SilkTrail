
const fs=require("node:fs"),vm=require("node:vm"),a=require("node:assert/strict"),path=require("node:path");
const h=fs.readFileSync(path.join(__dirname,"..","CommunityHD.html"),"utf8");
const data=h.match(/const guideEndingLabels[\s\S]+?\n\}\n(?=function guideEndingRecord)/)?.[0];
a.ok(data);
const exec=vm.runInThisContext("(()=>{"+data+"return guideEndingCanonical;})()");
const row={kind:"ending",id:"ending-1",source:"external-sample",game:"1.1.33404",count:1,confidence:"observed-ending-flag",utc:"2026-12-20T01:00:00Z",observedAfterUtc:"2026-12-20T00:59:59Z",label:"a title is not proof"};
for(const id of ["ending-1","ending-2","ending-4","ending-8","ending-16"])a.equal(exec({...row,id}),id);
for(const x of [{kind:"stop"},{source:"private"},{game:"1.1.33339"},{count:2},{confidence:undefined},{id:"ending-32"},{observedAfterUtc:"incorrect"},{observedAfterUtc:"2026-12-20T01:00:01Z"}])a.equal(exec({...row,...x}),null);
console.log("Ending evidence: all five recorder tuples accepted, stop/legacy/unknown sources/versions/IDs and false prior times rejected.");
