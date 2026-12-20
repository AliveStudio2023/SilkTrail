const fs=require("node:fs"),path=require("node:path"),vm=require("node:vm"),a=require("node:assert/strict");
const s=fs.readFileSync(path.join(__dirname,"../CommunityHD.html"),"utf8"),start=s.indexOf("const hdFootMaxPoints="),end=s.indexOf("function visitPosition(",start);
a(start>=0&&end>start);
const ctx=vm.createContext({});vm.runInContext([
 'let runs=[],importedProfiles=new Map(),frameSeq=1,frameVerified=true,sourceVerified=true,sidebarCalibrationRevision=0,calls=0;',
 'const route=()=>owner,owner={patch:"1.1.33404"};',
 'function world(q,c){calls++;return q&&q[0]!==999?{x:q[0]+c.tx,y:q[1]+c.ty}:null;}',
 s.slice(start,end)
].join("\n"),ctx);
const run=x=>vm.runInContext(x,ctx);
a.equal(run('const c={draw:true,grade:"rough",fx:1,fy:1,tx:2,ty:3,size:[100,100]},v={points:[[1,1,false],[2,2,true],[999,999,true],[3,3,true]]};hdFootProjection(v,c).d'),"M3.0 4.0L4.0 5.0M5.0 6.0");
a.equal(run('hdFootProjection(v,c).used;calls'),4);
a.equal(run('c.tx+=0.003;hdFootProjection(v,c).x1'),3.003);
a.equal(run('calls'),8);
a.equal(run('frameVerified=false;hdFootProjection(v,c)'),null);
a.equal(run('frameVerified=true;frameSeq++;hdFootProjection(v,c).used;calls'),12);
a.equal(run('sidebarCalibrationRevision++;hdFootProjection(v,c).used;calls'),16);
a.equal(run('runs=[];hdFootProjection(v,c).used;calls'),20);
a.equal(run('owner.patch="other";hdFootProjection(v,c)'),null);
a.equal(run('owner.patch="1.1.33404";resetHdFootProjection();for(let i=0;i<4100;i++)hdFootProjection({points:[[0,0,false]]},c);hdFootMemo.size'),4096);
a.equal(run('resetHdFootProjection();const large={points:Array(120001)};hdFootProjection(large,c).used;hdFootMemo.size'),0);
a.equal(run('hdFootCost'),0);
console.log("HD verified projection: exact hit/miss, gap, frame/profile/run invalidation, patch guard and size/point caps passed.");
