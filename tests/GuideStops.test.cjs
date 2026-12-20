
const fs=require("node:fs"),vm=require("node:vm"),a=require("node:assert/strict"),path=require("node:path");
const p=fs.readFileSync(path.join(__dirname,"..","CommunityHD.html"),"utf8");
const body=p.match(/function guideStopPlace\(rows,crop,numberFor,excluded=null,start=0\)\{[\s\S]+?\n\}\n(?=function guideStopExtent)/)?.[0];
a.ok(body,"pure marker planner present");
const place=vm.runInThisContext("(()=>{const guideDraftMarksMax=12;"+body+"return guideStopPlace;})()");
const rows=[0,1,2,3].map(i=>({key:"synthetic."+i,point:{x:35+i*50,y:32}}));
const before=JSON.stringify(rows);
const crop={x:0,y:0,w:240,h:92};
const baseline=place(rows,crop,r=>Number(r.key.split(".")[1])*3+5);
a.deepEqual(JSON.parse(JSON.stringify(baseline.map(q=>q.i))),[5,8,11,14]);
const edited=place(rows,crop,null,new Set(["synthetic.0","synthetic.2"]),10);
a.deepEqual(edited.map(q=>q.i),[11,12]);a.deepEqual(edited.map(q=>q.row.key),["synthetic.1","synthetic.3"]);
a.equal(edited[0].at,rows[1].point);a.equal(JSON.stringify(rows),before);
a.equal(place(Array.from({length:38},(_,i)=>({key:i,point:{x:15+(i%13)*16,y:10+Math.floor(i/13)*28}})),crop,null).length,12);
console.log("GuideStops exact display planner: default chronology, selected continuous numbering, original anchors, and 12 marker cap passed.");
