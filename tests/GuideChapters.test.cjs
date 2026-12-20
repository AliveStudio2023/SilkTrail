"use strict";
const fs=require("node:fs"),vm=require("node:vm"),path=require("node:path"),a=require("node:assert/strict");
const s=fs.readFileSync(process.argv[2]||path.join(__dirname,"..","CommunityHD.html"),"utf8");
const begin=s.indexOf("function guideDraftChapters("),end=s.indexOf("function guideDraftPlan(",begin);
a(begin>=0&&end>begin);
const f=vm.runInNewContext(s.slice(begin,end)+"\n({chapters:guideDraftChapters,slice:guideDraftChapterSlice,book:guideDraftPhaseBook})");
const row=(n,kind,v,layer,area,extra={})=>({sourceN:n,key:(kind==="visit"?"v":"e")+n,v,kind,layer,area,time:"2026-12-20T00:00:00Z",...extra});
const r=[row(10,"visit",1,"pharloom","苔穴"),row(11,"bench",1,"pharloom","苔穴"),row(12,"currency",null,null,null),row(13,"tool",1,"pharloom","苔穴"),
 row(20,"visit",2,"pharloom","髓骨"),row(30,"visit",3,"pharloom","苔穴"),row(31,"boss",3,"pharloom","苔穴"),row(40,"visit",4,null,null),
 row(41,"progress",null,null,null),row(50,"visit",5,"undersea","海底"),row(60,"visit",6,"undersea","海底",{sessionOrder:1})];
const pt=n=>({x:n,y:2*n,visit:n});
const full={rows:r,layers:new Map([["pharloom",{pts:[pt(1),pt(2),pt(3)],paths:[{visit:1,points:[pt(1)]},{visit:2,points:[pt(2)]},{visit:3,points:[pt(3)]}]}],["undersea",{pts:[pt(5),pt(6)],paths:[{visit:5,points:[pt(5)]},{visit:6,points:[pt(6)]}]}]])};
const before=JSON.stringify(full.rows),g=f.chapters(full);
a.equal(Array.from(g.chapters,q=>q.area).join("|"),"苔穴|髓骨|苔穴|仅时间线|海底|海底");
a.equal(Array.from(g.chapters,q=>[...q.visits].join(",")).join("|"),"1|2|3||5|6");
a.equal(Array.from(g.chapters,q=>[...q.keys].join(",")).join("|"),"v10,e11,e12,e13|v20|v30,e31|v40,e41|v50|v60");
a.equal(g.numbers.get("e31"),7);a.equal(g.chapters[2].start,6);a.equal(g.chapters[2].index,3);
const cropped=f.slice(full,g.chapters[2]);a.equal(cropped.layers.size,1);a.equal(cropped.layers.get("pharloom").pts.map(q=>q.visit).join(","),"3");
a.equal(cropped.layers.get("pharloom").paths.map(q=>q.visit).join(","),"3");a.equal(f.slice(full,g.chapters[3]).layers.size,0);a.equal(JSON.stringify(full.rows),before);
const root={notes:new Map([["e31","3rd note"]])};
const first=f.book(root,g.chapters[0]);first.title="edited 1";
const later=f.book(root,g.chapters[2]);later.title="edited 3";
a.notEqual(first,later);a.equal(f.book(root,g.chapters[0]).title,"edited 1");
a.equal(later.notes.get("e31"),"3rd note");
const textPhase=f.book(root,g.chapters[3]);a.equal(textPhase.title,null);
console.log("PASS ordered A→B→A, same-visit ownerless row never splits, unknown timeline, Undersea and session split, stable numbers/notes, exact scoped points and paths");
