
"use strict";
const a=require("node:assert/strict"),f=require("node:fs"),p=require("node:path"),hash=require("node:crypto");
const h=f.readFileSync(p.join(__dirname,"../CommunityHD.html"),"utf8");
const start=h.indexOf("const SilkGuideProject=(()=>"),stop=h.indexOf("// ST-GUIDE-PROJECT-01:",start);
a.ok(start>=0&&stop>start);
const V1=new Function(h.slice(start,stop)+"\nreturn SilkGuideProject;")();
const firstLine=h.indexOf("const MakeSilkGuideProjectMulti"),end=h.indexOf("const SilkGuideProjectMulti=MakeSilkGuideProjectMulti",firstLine);
a.ok(firstLine>=0&&end>firstLine);
const P=new Function(h.slice(firstLine,end)+"\nreturn MakeSilkGuideProjectMulti;")()(V1);
a.match(h,/id="guideDraftSaveMultiProject"/);a.match(h,/id="importedGuideChapterSelect"/);
a.match(h,/if\(imported&&row.at===null\)continue/);
const pin=(number,title,at=[1111,2222])=>({number,kind:"pin",title,note:"原始备注",at,labelAt:[2222,4444]});
const words=(number,title,note="现场还没定位")=>({number,kind:"text",title,note,at:null,labelAt:null});
const line=(points=[[0,0],[4000,3000],[5000,6000]],palette=0)=>({palette,points});
const rooms=[[0,0,5100,6100]];
const mk=(number,title,items,[w,h]=[2,1],paths=[line(),line([[8000,8500],[9000,9000]],3)])=>({
 type:V1.TYPE,version:1,frame:P.FRAME,scope:"chapter",chapter:{number,title},
 view:{kind:"map",aspectMicro:Math.round(w*1000000/h)},geometry:{rooms,paths},items
});
const first=mk(1,"Return A",[pin(1,"开头"),words(2,"未落点 <b>文字</b> &","单独作者说明\n这里不画点"),pin(4,"下一处")]);
const second={type:V1.TYPE,version:1,frame:P.FRAME,scope:"chapter",chapter:{number:4,title:"仅文字"},
 view:{kind:"timeline",aspectMicro:1600000},geometry:{rooms:[],paths:[]},items:[words(11,"开始"),words(13,"未知房间")]};
const third=mk(5,"海底",[pin(14,"道具",[9900,1122])],[3,5],[line([[9900,1122],[9911,1153]],1)]);
let n=0;const ok=(truth,what)=>{a.ok(truth,what);console.log("PASS",what);n++};
const legacy=V1.stringify(V1.parse(JSON.stringify(first))),old=P.parse(legacy);
ok(old.version===1&&P.stringify(old)===legacy,"accepted v1 file produces byte-identical canonical v1");
const orig=P.pack([first,second,third]),raw=P.stringify(orig),pack=P.parse(raw);
ok(pack.version===2&&pack.scope==="chapters"&&P.stringify(pack)===raw,"canonical v2 round trip");
ok(P.chapters(pack).map(q=>q.number).join(",")==="1,4,5","selected chronological order with chapter gaps preserved");
ok(P.getChapter(pack,1).items.map(q=>q.number).join(",")==="1,2,4","mixed map chapter authored text keeps its original order");
ok(P.getChapter(pack,1).items[1].kind==="text"&&P.getChapter(pack,1).items[1].at===null&&P.getChapter(pack,1).items[1].labelAt===null,"authored text in schematic chapter never gains an anchor");
ok(P.getChapter(pack,1).items[1].title==="未落点 <b>文字</b> &"&&P.getChapter(pack,1).items[1].note.includes("\n"),"safe UTF-8 multiline text is literal");
ok(P.getChapter(pack,4).items.every(q=>q.at===null&&q.labelAt===null)&&P.getChapter(pack,4).geometry.paths.length===0,"standalone timeline never gains geometry");
ok(P.getChapter(pack,5).view.aspectMicro===600000&&P.getChapter(pack,1).view.aspectMicro===2000000,"each chapter’s original cropped aspect survives");
ok(P.getChapter(pack,5).geometry.paths[0].points[0][0]===9900&&P.getChapter(pack,1).geometry.paths.length===2,"geometry, order and discontinuous strokes remain scoped");
ok(P.getChapter(pack,2)===null&&P.getChapter(old,1).version===1,"request nonexistent section returns nothing; accepted v1 can use same selector");
ok(Object.isFrozen(pack)&&Object.isFrozen(pack.chapters)&&Object.isFrozen(pack.chapters[0].geometry.paths[0].points[0]),"imports are deeply frozen");
ok(P.parse("\ufeff"+raw).version===2,"UTF-8 BOM accepted without changing model");
const next=P.editChapter(pack,1,{title:"改后的 <b>字面</b>",notes:[{number:2,note:"新未落点说明"}]});
ok(next.chapters[1]===pack.chapters[1]&&next.chapters[2]===pack.chapters[2],"changing one chapter does not replace untouched chapter models");
ok(P.getChapter(next,1).items[1].note==="新未落点说明"&&P.getChapter(pack,1).items[1].note!=="新未落点说明","previous model is unchanged and mixed note edits survive");
ok(P.stringify(P.parse(P.stringify(next)))===P.stringify(next),"editing and storing v2 preserves exact canonical layout and captions");
ok(P.editChapter(old,1,{title:"单章旧格式可以修改",notes:[]}).version===1,"editing an old project does not silently migrate its format");
const leaves=[];
const corrupt=(name,make)=>{const x=JSON.parse(raw);make(x);leaves.push([name,JSON.stringify(x)]);};
corrupt("unknown versions",x=>x.version=3);
corrupt("v2 cannot masquerade as a v1 page",x=>x.scope="chapter");
corrupt("missing chapters",x=>delete x.chapters);
corrupt("empty book",x=>x.chapters=[]);
corrupt("single chapter must remain old format",x=>x.chapters.pop()&&x.chapters.pop());
corrupt("unknown scope asset",x=>x.originalMap="data:image/...");
corrupt("unknown chapter proof flag",x=>x.chapters[2].verified=true);
corrupt("link payload",x=>x.chapters[2].items[0].imageUrl="https://invalid.test/pin");
corrupt("raw scene and recorder identities",x=>x.chapters[2].chapter.run="private-run");
corrupt("path directly after Chinese punctuation in the last chapter",x=>x.chapters[2].items[0].note="测试路径：C:\\GuideQA\\scratch\\source.jsonl");
corrupt("private note URL",x=>x.chapters[2].items[0].note="C:\\Private\\record.jsonl");
corrupt("wrong pinned-size marker",x=>x.chapters[2].items[0].at=[10001,5]);
corrupt("null position for a supposed pin",x=>x.chapters[2].items[0].at=null);
corrupt("unplaced text may not be assigned a map anchor",x=>x.chapters[0].items[1].at=[1,2]);
corrupt("timeline must not carry rooms",x=>x.chapters[1].geometry.rooms=rooms);
corrupt("timeline may not fake exact markers",x=>x.chapters[1].items[0]=pin(11,"假装已知"));
corrupt("nonascending chapter identities",x=>x.chapters.reverse());
corrupt("repeated chapter number",x=>x.chapters[2].chapter.number=4);
corrupt("duplicate item inside a chapter",x=>x.chapters[0].items[1].number=1);
corrupt("extra frame data",x=>x.frame.alt="frames");
corrupt("invalid frame dimensions",x=>x.frame.width=2561);
corrupt("more than 48 chapters",x=>x.chapters=Array.from({length:49},(_,i)=>({...x.chapters[0],chapter:{number:i+1,title:"章"}})));
leaves.push(["escaped duplicate only in the last chapter",raw.replace('"number":5,"title":','"number":5,"ti\\u0074le":"影子","title":')]);
leaves.push(["truncated final chapter",raw.slice(0,-18)]);
leaves.push(["whole UTF-8 bytes over 2 MiB",'"'+"汉".repeat(700000)+'"']);
leaves.push(["excessive raw nesting","[".repeat(35)+"]".repeat(35)]);
leaves.push(["excessive lexical containers","["+ "[],".repeat(85001)+"[]]"]);
for(const [what,s] of leaves){
 let active=next;
 a.throws(()=>{active=P.parse(s);});
 ok(active===next,"atomic reject "+what);
}
const pageN=(n,patch)=>({...first,chapter:{number:n,title:"合成章 "+n},...patch});
const huge=()=>Array.from({length:20000},(_,i)=>i%2?[41,89]:[44,99]);
const manyItems=Array.from({length:12},(_,i)=>pin(i+1,"最多十二项"));
for(const [label,entries] of [
 ["sum of vertices",Array.from({length:4},(_,i)=>pageN(i+1,{geometry:{rooms,paths:[line(huge())]}}))],
 ["sum of room shapes",Array.from({length:5},(_,i)=>pageN(i+1,{geometry:{rooms:Array.from({length:430},(_,j)=>[j,0,1,1]),paths:[line()]}}))],
 ["sum of paths",Array.from({length:3},(_,i)=>pageN(i+1,{geometry:{rooms,paths:Array.from({length:690},()=>line())}}))],
 ["sum of selected items",Array.from({length:33},(_,i)=>pageN(i+1,{items:manyItems}))]
]){
 a.throws(()=>P.pack(entries),e=>e.code==="limit");
 const body=JSON.stringify({type:V1.TYPE,version:2,frame:P.FRAME,scope:"chapters",chapters:entries.map(v=>({chapter:v.chapter,view:v.view,geometry:v.geometry,items:v.items}))});
 a.throws(()=>P.parse(body),e=>e.code==="limit");
 ok(true,"applies aggregate "+label+" during both export and import");
}
a.throws(()=>P.editChapter(next,7,{title:"错章",notes:[]}),e=>e.code==="chapter");
a.throws(()=>P.editChapter(next,1,{title:"相近编号",notes:[{number:14,note:"仅另外一章才有的号"}]}),e=>e.code==="number");
a.throws(()=>P.editChapter(next,1,{title:"坏备注",notes:[{number:2,note:"D:\\Private\\record.jsonl"}]}));
a.throws(()=>P.editChapter(next,1,{title:"不能改位置",notes:[{number:2,note:"说明",at:[11,22]}]}));
a.throws(()=>P.editChapter(next,1,{title:"重复",notes:[{number:2,note:"说明"},{number:2,note:"重复"}]}));
ok(P.getChapter(next,1).chapter.title==="改后的 <b>字面</b>"&&P.getChapter(next,1).items[1].at===null,"invalid edit cannot replace facts, change another chapter or assign a position");
ok(!/raw-world|private-run|sourceVisit|record\.jsonl|\.png|mapId/.test(raw),"canonical exports contain only typed layout properties and authored prose");
console.log(n+" MULTI PROJECT CODEC PASSES; NO INSTALLED FILES WRITTEN");

const resetAt=h.indexOf("function guideDraftSyncTimelineNotes("),resetEnd=h.indexOf("function guideDraftSetTitle(",resetAt);
a(resetAt>=0&&resetEnd>resetAt);
const controls=h.slice(resetAt,resetEnd),checks=[...controls.matchAll(/guideDraftSetTitle\(\);guideDraftNotes\(\);guideDraftSyncTimelineNotes\(st\);/g)];
a.equal(checks.length,2);
const el={value:"hold",dataset:{guideKey:"e8"}};
const refresh=new Function("$",controls.slice(0,controls.indexOf("function guideDraftResetChapter"))+"\nreturn guideDraftSyncTimelineNotes;")(()=>({querySelectorAll:()=>[el]}));
refresh({book:{notes:new Map()}});a.equal(el.value,"");
refresh({book:{notes:new Map([["e8","retained"]])}});a.equal(el.value,"retained");
console.log("Reset/undo keeps displayed text-only notes and chapter project membership synchronized without re-adding positions.");
