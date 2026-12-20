
"use strict";
const fs=require("node:fs"),p=require("node:path"),a=require("node:assert/strict");
const src=fs.readFileSync(process.argv[2]||p.join(__dirname,"..","CommunityHD.html"),"utf8");
function part(first,last){const i=src.indexOf(first),j=src.indexOf(last,i+1);a(i>=0&&j>i);return src.slice(i,j);}
const gate=part("function compareEventOverlayEnabled","function compareEventSelect");
const make=new Function("compareOn","runs","privacyView","document",gate+"\nreturn {enabled:compareEventOverlayEnabled,clear:compareEventOverlayClear};");
for(const [on,n,privateView,expected] of [[false,4,false,false],[true,1,false,false],[true,4,false,true],[true,4,true,false],[true,0,false,false]]){
 let nuke=0;const t=make(on,Array(n).fill(null),{enabled:privateView},{querySelectorAll(sel){a(sel===".compare-event-map-layer");return [{remove:()=>nuke++}];}});
 a.equal(t.enabled(),expected);t.clear();a.equal(nuke,1);
}
a.match(src,/function compareEventPaint\(mode,parent,s\)\{\s+if\(!compareEventOverlayEnabled\(\)/u);
a.match(src,/function compareEventSelect\(sourceN\)\{\s+if\(!compareEventOverlayEnabled\(\)/u);
a.match(src,/if\(!compareOn\)\{compareEventOverlayClear\(\);return;\}/u);
a.match(src,/for\(const e of er.events\)\{if\(!e.xy\|\|!e.n\|\|!visibleEvent\(e,ef\)\)continue;/u,"old HD pins still available");
a.doesNotMatch(src,/if\(compareEventKind\(e\)\)continue;/u,"old native milestones still available");
const display=part("function legacyMilestoneLabel","function paintRouteMilestones");
const t=new Function("milestoneText","compareEventDescription",display+"\nreturn legacyMilestoneLabel;")({bench:"长椅"},e=>e.proof);
a.equal(t({critical:"boss",proof:{confirmedBoss:true,label:"苔藓之母"}},{}),"击败首领 · 苔藓之母");
a.equal(t({critical:"boss",proof:{confirmedBoss:false,label:"击败伪造"}},{}),"首领记录（未核对击败）");
a.equal(t({critical:"boss",proof:{confirmedBoss:false,label:"沼翼"}},{}),"首领记录（未核对击败） · 沼翼");
a.equal(t({critical:"bench",label:"真实长椅"},{}),"长椅 · 真实长椅");
a.match(src,/safeVisitLabel\(legacyMilestoneLabel\(e,r\)\)/u,"visited-only legacy label uses current recorded owner");
console.log("PASS R5 numbered overlay eligibility and cleanup, independent old map markers, and canonical/neutral legacy boss presentation.");
