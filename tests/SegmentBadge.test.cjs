'use strict';
const fs=require('node:fs'),p=require('node:path'),vm=require('node:vm'),assert=require('node:assert/strict');
const h=fs.readFileSync(p.join(__dirname,'..','CommunityHD.html'),'utf8');
const a=h.indexOf('function segmentRoomName('),b=h.indexOf('function loadRuns(',a);assert(a>0&&b>a);const ctx={assert,lower:v=>String(v).toLowerCase(),runDay:t=>t.slice(0,10),time:t=>t.slice(11,19)};
vm.runInNewContext(h.slice(a,b)+[
'const e=(session,vs,slot=null)=>({mergeKey:JSON.stringify(["r",session]),slot,visits:vs.map(([id,name])=>({id,name})),start:"2026-12-20T01:58:30Z",end:"2026-12-20T01:58:31Z"});',
'const one=e("A",[["Tut_01","初始洞室"]],2),two=e("B",[["Tut_01","初始洞室"]],2),many=e("C",[["Tut_01","初始洞室"],["Bone_04","髓骨洞窟"]]),empty=e("D",[]);assert.notEqual(segmentTag(one),segmentTag(two));assert.equal(segmentTag({...one}),segmentTag(one));assert.match(segmentBadge(one),/档 2.*初始洞室.*1 站.*#[A-Z0-9]{7}/);assert.match(segmentBadge(many),/初始洞室 → 髓骨洞窟/);assert.match(segmentBadge(empty),/无进房记录.*0 站/);assert.doesNotMatch(segmentBadge(empty),/档 /);',
'assert.match(segmentRoomRange(e("D",[["a","甲"],["a","甲"]])),/首尾同房/);assert.equal(segmentRoomName({name:"<svg onload=alert(1)>"}),"未命名房间");assert.equal(segmentRoomName({name:"C:\\\\Users\\\\foo"}),"未命名房间");assert.equal([...segmentRoomName({name:"城".repeat(90)})].length,26);'].join('\n'),ctx);
console.log('ST-SEG-ID-01 synthetic badge regressions passed');
