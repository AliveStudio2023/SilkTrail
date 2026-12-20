'use strict';
const fs=require("node:fs"),a=require("node:assert/strict"),vm=require("node:vm"),path=require("node:path");
const s=fs.readFileSync(path.resolve(process.argv[2]||path.join(__dirname,"..","CommunityHD.html")),"utf8");
const n=s.indexOf("function mapLayoutRange("),m=s.indexOf("function mapLayoutInstall(",n);a(n>0&&m>n);
const source=s.slice(n,m),{range,effective,decode,encode}=vm.runInNewContext(source+"\n({range:mapLayoutRange,effective:mapLayoutEffective,decode:mapLayoutDecode,encode:mapLayoutEncode})");
for(const k of ["stack","map-left","map-right"]){a.equal(effective(k,829),"stack");a.equal(effective(k,830),k);}
for(const w of [830,1050,1500,1920,3260]){const b=range(w);a.equal(b.min,440);a(b.max>=b.min);a(b.space-b.max>=270);}
for(const name of ["mapWorkspace","mapPane","simpleGuide","mapLayout","mapLayoutHandle"])a.equal((s.match(new RegExp('id="'+name+'"',"g"))||[]).length,1,name);
for(const malformed of [null,"","{}",'[]','[1,1,999,0,0]','[1,0,9001,0,0]','[2,1,6200,0,0]','[1,3,6200,0,0]','[1,1,6200,0,1400]','[1,1,6200,240,419]','[1,1,6200,1000,1300]','[1,1,6200,500,1521]','[1,1,6200,500,"1000"]','[1,1,6200,500,1000,"filename"]',' '.repeat(65)+'[1,1,6200,0,0]'])a.equal(decode(malformed),null,malformed);
for(const mode of ["stack","map-left","map-right"]){
 const u=decode(encode(mode,.712345,{total:1000,map:560}));
 a.equal(u.pref,mode);a.equal(u.sideRatio,.7123);a.equal(u.stack.map,560);a.equal(u.stack.total,1000);
}
const installed=s.slice(m,s.indexOf("mapLayoutInstall();",m));
a(s.includes('role="separator"'));a.match(installed,/if\(location\.protocol==="file:"\)/);a.match(installed,/if\(location\.protocol!=="file:"\|\|privacyView\.enabled\)return/);
a.match(installed,/e\.type==="pointerup"[\s\S]{1,150}rememberLayout\(\)/);
a.match(installed,/sideRatio=final\.originSide;stack=final\.originStack;refresh\(\)/);
console.log("PASS ST-LAYOUT-01/02: responsive geometry and unique shared DOM; bounded orientation/size persistence, cancel restores last committed, no private fields.");