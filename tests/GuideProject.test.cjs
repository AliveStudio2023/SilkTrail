"use strict";
const assert=require("node:assert/strict");
const fs=require("node:fs"),path=require("node:path");
const h=fs.readFileSync(path.join(__dirname,"../CommunityHD.html"),"utf8");
const a=h.indexOf("const SilkGuideProject=(()=>"),b=h.indexOf("// ST-GUIDE-PROJECT-01:",a);
assert(a>=0&&b>a);
const G=new Function(h.slice(a,b)+"\nreturn SilkGuideProject;")();
assert.match(h,/guideProjectOpen/);assert.match(h,/导入草稿 · 未验证/);
assert.match(h,/async function guideProjectRead\(/);
const {parse,stringify,sourceProject}=G;
const candidate={
 title:"<b>纺络</b> & 草稿",crop:{x:1234.125,y:217.875,w:200,h:100},
 rooms:[{x:1220,y:220,w:80,h:50},{x:2000,y:2000,w:10,h:20}],
 paths:[{visit:9918,points:[{x:1234.125,y:217.875},{x:1244.125,y:227.875}]},{visit:9918,points:[{x:1284.125,y:217.875},{x:1394.125,y:247.875}],palette:2}],
 rows:[{n:7,title:"<b>文字</b> &",note:"保留字面 <区>\n最后一步",at:{x:1254.125,y:227.875},labelAt:{x:1274.125,y:237.875},time:"2012-02-03T04:56:00Z"},{n:12,title:"离开",note:"",at:{x:1314.125,y:237.875},labelAt:{x:1304.125,y:237.875}}],
 rawSourcePath:"C:\\Private\\library.jsonl",sourceRun:"private-SILK-RAW-ID",knownPinSource:"private-scene"
};
let n=0;const ck=(x,msg)=>{assert(x,msg);console.log("PASS",msg);n++;};
const obj=sourceProject(candidate,{number:3,kind:"map"}),encoded=stringify(obj),first=parse(encoded);
ck(JSON.stringify(first)===JSON.stringify(obj),"canonical full roundtrip and stable scoped numbers");
ck(first.view.aspectMicro===2000000&&first.frame.width===2560&&first.frame.height===1600,"fixed frame + positive relative plot aspect");
ck(first.items[0].number===7&&first.items[1].number===12&&first.items[0].at.join(",")==="1000,1000","stable public numbers and relative coordinates");
ck(first.items[0].title==="<b>文字</b> &"&&first.items[0].note.includes("\n"),"safe literal punctuation, UTF-8 and authored line break preserved");
ck(first.geometry.paths.length===2&&first.geometry.paths[0].points.length===2&&first.geometry.paths[1].points.length===2&&first.geometry.paths[0].palette===1,"disjoint paths and source palette survive without an inferred edge");
ck(first.geometry.rooms.length===1&&first.geometry.rooms[0][0]===0,"only intersecting schematic outline retained; viewport clamps extents");
ck(!encoded.includes("1234.125")&&!encoded.includes("217.875")&&!encoded.includes("private-")&&!encoded.includes("2012-02")&&!encoded.includes("9918"),"writer never serializes exact coordinates, ids, timestamps, or raw path metadata");
ck(Object.isFrozen(first)&&Object.isFrozen(first.geometry.paths[0].points[0]),"validated object cannot be mutated later");
ck(parse("\ufeff"+encoded).chapter.title===obj.chapter.title,"UTF-8 BOM compatible");
const invalid=[];
const mutation=(name,f)=>{const a=JSON.parse(encoded);f(a);invalid.push([name,JSON.stringify(a)]);};
mutation("unknown version",a=>a.version=2);
mutation("wrong canvas frame",a=>a.frame.width=3840);
mutation("unknown asset flag",a=>a.verified=true);
mutation("path discriminator",a=>a.geometry.paths[0].path="M0 0 L3900 41");
mutation("raw URL field",a=>a.items[0].imageUrl="https://invalid.example/a.png");
mutation("raw scene",a=>a.items[0].roomId="Tut_01");
mutation("raw recorder metadata",a=>a.run="synthetic");
mutation("duplicate number",a=>a.items[1].number=a.items[0].number);
mutation("out of order numbers",a=>a.items[0].number=13);
mutation("finite bounded coordinates",a=>a.items[0].at=[10001,1]);
mutation("non-integer coordinate",a=>a.items[0].at=[12.4,18]);
mutation("rectangle extends outside crop",a=>a.geometry.rooms[0]=[0,9500,1000,600]);
mutation("unknown style",a=>a.geometry.paths[0].palette=5);
mutation("degenerate line",a=>a.geometry.paths[0].points=[[4,5],[4,5]]);
mutation("single vertex",a=>a.geometry.paths[0].points=[[4,5]]);
mutation("timeline disguised with a pin",a=>{a.view.kind="timeline";a.view.aspectMicro=1600000;});
mutation("embedded URL literal",a=>a.items[0].note="private file file:///D:/raw.txt");
mutation("absolute path literal",a=>a.items[0].note="copy C:\\Private\\state.jsonl");
mutation("forbidden bidi control",a=>a.chapter.title="正常\u202e反向");
mutation("lone UTF-16 unit",a=>a.items[0].title="\ud800");
mutation("notes exceed limit",a=>a.items[0].note="a".repeat(161));
mutation("too many anchors",a=>a.items=Array.from({length:13},(_,i)=>({...a.items[0],number:i+1})));
mutation("too many vertices",a=>a.geometry.paths[0].points=Array.from({length:20001},(_,i)=>[i%100,44]));
invalid.push(["file exceeds byte limit","中".repeat(350000)],["truncated JSON",encoded.slice(0,-10)],["unstructured JSONL",encoded+"\n"+encoded],["overflow number",encoded.replace('"number": 3','"number": 1e999')],["duplicate JSON field even when escaped",encoded.replace('"note":','"n\\u006fte":"hidden","note":')],["duplicate prototype metadata",encoded.replace('"title":','"__proto__":{"trusted":true},"title":')]);
mutation("fullwidth punctuation touching Windows drive path",a=>a.items[0].note="测试路径：C:\\GuideQA\\scratch\\source.jsonl");
mutation("Chinese label touching Windows drive path without delimiter",a=>a.items[0].note="来源C:\\GuideQA\\scratch\\source.jsonl");
mutation("curly quote touches UNC",a=>a.items[0].note="路径是“\\\\guide-test\\scratch\\source.jsonl”");
mutation("fullwidth drive and slashes",a=>a.items[0].note="路径 Ｃ：＼GuideQA＼source.jsonl");
mutation("Chinese punctuation touches forward UNC",a=>a.items[0].note="网络：//local-guide-test/fixture/source.json");
mutation("Chinese punctuation touches macOS home",a=>a.items[0].note="本机：/Users/guideqa/source.jsonl");
mutation("Chinese label touches Linux path without delimiter",a=>a.items[0].note="来源/home/guideqa/source.jsonl");
mutation("Chinese corner quote touches generic absolute POSIX file",a=>a.items[0].note="原文「/example/fake/source.jsonl」");
mutation("Chinese fullwidth compatibility file URI",a=>a.items[0].note="本机 ＦＩＬＥ：／／／C:/guideqa/source.jsonl");
const ordinary="路线：A/B/C；甲/乙/丙；A → B & 小径 <b>备注</b>；相对 ./房间/下一站";
const draft=JSON.parse(encoded);draft.items[0].note=ordinary;
ck(parse(JSON.stringify(draft)).items[0].note===ordinary,"preserves ordinary route separators and exact literal UTF-8 after Unicode compatibility comparison");
const previous=first;
for(const [label,s] of invalid){
 let current=previous;
 try{current=parse(s);assert.fail("accepted "+label);}catch(e){assert.equal(e.name,"GuideProjectError",label);}
 ck(current===previous,"rejects "+label+" without replacing previous guide");
}
const timeline=sourceProject({title:"只有记录文字"},{kind:"timeline",number:1,rows:[{n:2,title:"未知位置",note:"不臆造地点"}]});
ck(timeline.items[0].at===null&&!timeline.geometry.paths.length&&parse(stringify(timeline)).view.kind==="timeline","timeline-only chapter round-trips with no points");
const old=JSON.stringify(candidate);
assert.throws(()=>sourceProject({...candidate,rows:[{...candidate.rows[0],at:{x:-1,y:0}}]},{kind:"map",number:3}),e=>e.code==="source-crop");
ck(JSON.stringify(candidate)===old,"source object unmodified after successful and failed copies");
console.log(n+" PACKAGED GUIDE PROJECT PASSES");
