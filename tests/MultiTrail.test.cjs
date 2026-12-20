"use strict";
const fs=require("node:fs"),vm=require("node:vm"),path=require("node:path"),a=require("node:assert/strict");
const h=fs.readFileSync(path.resolve(__dirname,"../CommunityHD.html"),"utf8");
const source=h.slice(h.indexOf("function cmpGeom("),h.indexOf("function cmpLayerVisible("));
const scope={}; vm.createContext(scope);
vm.runInContext("const cmpHd=new WeakMap(),cmpNative=new WeakMap(),routeLayer='pharloom',b={layer:'pharloom'},frameVerified=true;function routeRegistered(v,r){return {b,size:[100,100]};} function routePoint(q){return q[0]>=0?{x:q[0],y:q[1]}:null;} function visitCalibration(v,r){return v.cal;} function world(q,c){return q[0]>=0?{x:q[0]*2,y:q[1]*2}:null;}"+source,scope);
function geom(mode,pts,patch="1.1.33404"){scope.r={patch};scope.v={points:pts,cal:{draw:true,grade:"rough"}}; return vm.runInContext("cmpGeom(r,v,"+JSON.stringify(mode)+")",scope);}
for(const mode of ["route","hd"]){const pts=[[1,1,false,false],[2,2,true,true],[9,9,false,false],[10,9,true,true],[-1,0,true,true],[12,9,true,true],[14,9,false,false]];const g=geom(mode,pts);a.equal(g.count,6);a.equal(g.edges,2);a.equal((g.d.match(/M/g)||[]).length,2);a.equal((g.d.match(/L/g)||[]).length,2);a.equal((g.single.match(/M/g)||[]).length,2);a.equal(geom(mode,pts,"other"),null);a.equal(geom(mode,[],null),null);}
console.log("PASS MultiTrail per-segment geometry: explicit breaks, clipped gaps, isolated observed samples, wrong patch closed, native/HD counts");
