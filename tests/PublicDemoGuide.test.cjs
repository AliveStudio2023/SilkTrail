"use strict";
const a=require("node:assert/strict"),cp=require("node:child_process"),fs=require("node:fs"),os=require("node:os"),p=require("node:path");
const root=p.resolve(__dirname,".."),out=fs.mkdtempSync(p.join(os.tmpdir(),"SilkTrail-Public-Demo-"));
try{
 const run=cp.spawnSync(process.execPath,[p.join(root,"fixtures","make-demo.cjs"),out],{encoding:"utf8"});
 a.equal(run.status,0,run.stderr);
 const h=fs.readFileSync(p.join(root,"视频攻略路线.html"),"utf8");
 const s=h.indexOf("const kinds="),e=h.indexOf("function stamp(",s),a0=h.indexOf("const safeText=",s);
 a(s>=0&&e>a0&&a0>s);
 const first=h.slice(s,h.indexOf("let loaded=",s));
 const parse=new Function(first+"\n"+h.slice(a0,e)+"\nreturn readGuide;")();
 a.equal(parse(JSON.parse(fs.readFileSync(p.join(out,"demo-guide.synthetic.json"),"utf8"))).nodes.length,2);
 for(const d of ["a","b"]){const rows=fs.readFileSync(p.join(out,"demo-"+d+".synthetic.jsonl"),"utf8").trim().split("\n").map(l=>JSON.parse(l));
   a.equal(rows.length,8);a.equal(rows[0].kind,"session");a.equal(rows.at(-1).kind,"stop");
   a(rows.every((r,i)=>r.schema===1&&r.n===i+1&&r.run.startsWith("synthetic-")));
 }
 console.log("Public demo generator: both mock recordings and guide pass the actual current v1 guide parser.");
}finally{
 for(const n of ["demo-a.synthetic.jsonl","demo-b.synthetic.jsonl","demo-guide.synthetic.json"])try{fs.unlinkSync(p.join(out,n));}catch{}
 try{fs.rmdirSync(out);}catch{}
}
