'use strict';const fs=require("node:fs"),path=require("node:path"),a=require("node:assert/strict"),vm=require("node:vm");
const input=path.resolve(process.argv[2]||path.join(__dirname,"..","CommunityHD.html")),source=fs.readFileSync(input,"utf8");
const i=source.indexOf("function guideGroupBookId"),j=source.indexOf("function guideDraftGroupCurrent",i);const imp=j<0?source.slice(i):source.slice(i,j);
const {collect,book}=vm.runInNewContext(imp+"\n({collect:guideDraftCollectGroup,book:guideGroupBookId})");
const ids={A:9,B:4,C:1,W:5},starts={"A":"2026-12-12T00:10:00Z","B":"2026-12-12T00:00:00Z","C":"2026-12-12T00:20:00Z","W":"2026-12-11T00:20:00Z"};
const mk=(d,patch="1.1.33404",layer="pharloom")=>({mergeKey:d,start:starts[d],end:starts[d],patch,layer,points:3,gaps:0,visits:[{n:1,sourceN:28,id:"bone_04",name:d,utc:starts[d]}],closed:true,events:d==="A"?[{kind:"ending"}]:[]});
const raw=[mk("A"),mk("B"),mk("C"),mk("W",null)];
const mkManual=(...ids)=>({id:1,members:new Set(ids)});
function collectOne(r,limit){
 const known=r.patch==="1.1.33404",pts=known&&limit>=2?[{visit:1,x:0,y:0},{visit:1,x:1,y:1}]:[];
 return {seen:pts.length,limited:known&&!pts.length,layers:pts.length?new Map([[r.layer,{pts,paths:[{visit:1,points:pts,arrow:pts,max:1.41}]}]]):new Map(),rows:[{key:"v28",v:1,point:pts[0]??null,sourceN:28,title:r.mergeKey,kind:"visit",layer:r.layer,reason:"无位置"}]};
}
const opt={stableId:r=>ids[r.mergeKey],collect:collectOne,budget:120,roomProof:(v,r)=>({b:{layer:r.layer,x:0,y:0,w:10,h:10}})};
const group=collect(mkManual("A","B","W"),raw,opt);
a.equal(group.source,"manual-same-save");a.equal(group.complete,false);a.equal(group.endings,1);a.equal(group.sessions.length,3);
a.equal(Array.from(group.data.rows,r=>r.title).join(","),"W,B,A");a.equal(Array.from(group.data.rows,r=>r.key).join(","),"s5:v28,s4:v28,s9:v28");a.equal(Array.from(group.data.rows,r=>r.sourceN).join(","),"28,28,28");
a.equal(group.verifiedRooms.size,2);a(!group.verifiedRooms.has(1));a.equal(group.verifiedRooms.get(2).sessionOrder,2);a.equal(group.data.rows[0].point,null);a.match(group.data.rows[0].reason,/版本未核对/);
const p=group.data.layers.get("pharloom");a.equal(p.paths.length,2);a.equal(p.paths[0].visit,2);a.equal(p.paths[1].visit,3);
a.equal(p.pts.filter(q=>q.visit===2).length,2);a.equal(p.pts.filter(q=>q.visit===3).length,2);a(p.paths.every(x=>x.points.length===2&&x.points.every(q=>q.sessionOrder===x.sessionOrder)));
a.equal(collect({id:2},raw,opt),null);a.equal(collect(mkManual("A","X"),raw,opt),null);a.equal(collect(mkManual("A"),raw,opt),null);a.equal(collect(mkManual("A","B"),raw,{...opt,stableId:()=>5}),null);
const other=collect(mkManual("A","B"),[mk("A",undefined,"undersea"),mk("B"),mk("C")],opt);a.equal(other.data.layers.size,2);a.equal(other.data.rows[1].key,group.data.rows[2].key);
const cap=collect(mkManual("A","B"),raw,{...opt,budget:2});a.equal(cap.data.seen,2);a.equal(cap.data.limited,true);
a.notEqual(book(1),JSON.stringify(["manual-guide-group","1"]));a.equal(raw[0].visits[0].n,1);
console.log("PASS group guide adapter: explicit members, start order, hard separate lines, same slot outsiders, version unknown, source ID stability, distinct atlas layers, cap, validation.");
