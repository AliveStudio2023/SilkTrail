'use strict';
const fs=require('node:fs'),path=require('node:path'),vm=require('node:vm'),assert=require('node:assert/strict');
const html=fs.readFileSync(path.join(__dirname,'..','CommunityHD.html'),'utf8');
function slice(a,b){const i=html.indexOf(a),j=html.indexOf(b,i+1);assert(i>=0&&j>i);return html.slice(i,j);}
const book=slice('const independentDraft=Symbol','function undoPlan()')+html.match(/function undoPlan\(\)\{[^\n]+\}/)[0];
const add=slice('function addPlanned(id,label){','async function pickOriginalPack');
const scope={assert};vm.createContext(scope);
vm.runInContext("let plannedSerial=0,selected=null;const route=()=>selected||{};const routeBBox=id=>id!=='unknown';const controls=new Map();const $=id=>{if(!controls.has(id))controls.set(id,{});return controls.get(id)};const renderRoute=()=>{};"+book+add+
"const set=(run,session)=>selected={mergeKey:JSON.stringify([run,session])};"+
"addPlanned('T','draft');set('slot4','a');assert.equal(planSteps().length,0);addPlanned('T','Room');addPlanned('T','Room');const ids=planSteps().map(x=>x.serial);assert.notEqual(ids[0],ids[1]);"+
"editPlan(rows=>rows.reverse());assert.deepEqual(planSteps().map(x=>x.serial),ids.slice().reverse());undoPlan();assert.deepEqual(planSteps().map(x=>x.serial),ids);"+
"set('slot4','b');assert.equal(planSteps().length,0);addPlanned('T','B');set('slot4','a');assert.deepEqual(planSteps().map(x=>x.serial),ids);"+
"set('other','a');assert.equal(planSteps().length,0);addPlanned('unknown','No');assert.equal(planSteps().length,0);selected=null;assert.equal(planSteps()[0].label,'draft');"+
"set('slot4','a');editPlan(rows=>rows.splice(0));assert.equal(planSteps().length,0);set('slot4','b');undoPlan();assert.equal(planSteps().length,0);set('slot4','a');undoPlan();assert.deepEqual(planSteps().map(x=>x.serial),ids);"+
"set('size','guard');for(let i=0;i<101;i++)addPlanned('T','N');assert.equal(planSteps().length,100);",scope);
console.log('PASS ST-PLAN-01: composite-key isolation, standalone draft, repeated room IDs, stable step IDs, independent reorder/undo, clear/undo, unknown-room rejection, row cap.');
