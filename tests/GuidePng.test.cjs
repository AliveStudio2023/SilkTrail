const fs=require("node:fs"),vm=require("node:vm"),path=require("node:path"),a=require("node:assert/strict");
const s=fs.readFileSync(path.join(__dirname,"../CommunityHD.html"),"utf8");
const pos=s.indexOf("const guidePngStyle="),end=s.indexOf("function guidePngPage()",pos);
a(pos>=0&&end>pos);a.match(s,/<button\b[^>]*id="guideDraftExportPng"/);a.match(s,/download="SilkTrail-Guide-Chapter-"\+String\(phase\.index\)\.padStart\(2,"0"\)\+\(wantLocal\?"-LocalOriginal":""\)\+"\.png"/);
const ctx=vm.createContext({});vm.runInContext(s.slice(pos,end),ctx);
const got=vm.runInContext("(()=>{\n const listed=[],stub=new Proxy({\n  fillText(x){listed.push(String(x));},\n  measureText(x){return {width:[...x].length*21};},\n  createLinearGradient(){return {addColorStop(){}};}\n },{get(o,k){return k in o?o[k]:()=>{};}});\n const page={title:\"中文测试\",layerLabel:\"纺络\",crop:{x:0,y:0,w:100,h:80},rooms:[],paths:[],\n  rows:[{n:1,at:{x:32,y:45},labelAt:{x:33,y:46},title:\"图例一\",note:\"完整留在草稿的较长说明。\".repeat(15).slice(0,160)},\n        {n:2,at:{x:62,y:70},labelAt:{x:64,y:67},title:\"图例二\",note:\"C:\\\\Users\\\\someone\\\\path.txt\"}],remaining:6,overflow:4};\n const info=guidePngRender(stub,page);\n return {size:[guidePngStyle.width,guidePngStyle.height],info,listed};\n})();",ctx);
a.deepEqual(Array.from(got.size),[2560,1600]);
a.equal(got.info.clipped,true);a.equal(got.info.redacted,true);
a.equal(got.listed.filter(x=>x==="1").length,2);a.equal(got.listed.filter(x=>x==="2").length,2);
a.equal(got.listed.some(x=>x.includes("someone")),false);
a.ok(got.listed.some(x=>x.includes("4 个已定位")&&x.includes("2 条未落图")&&x.includes("已缩短")));
console.log("Guide PNG: width/height, matched numbers, CJK overflow, path redaction and omitted-count distinction passed.");

assertFooter();
function assertFooter(){a.ok(s.includes('align(imported?"草稿路线（未验证）":"实测连续脚步",174,y+7,T.ink);'));}
