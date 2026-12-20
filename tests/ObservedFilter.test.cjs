'use strict';
const assert=require('node:assert/strict'), fs=require('node:fs'), path=require('node:path'), vm=require('node:vm');
const src=fs.readFileSync(path.resolve(process.argv[2]||path.join(__dirname,'..','CommunityHD.html')),'utf8');
function between(a,b){const i=src.indexOf(a),j=src.indexOf(b,i);assert(i>=0&&j>i,a);return src.slice(i,j)}
const material=between('const material=','function parseInput');
const milestone=between('const milestoneMemo=','function milestonePlacement(');
const evaluate=vm.runInNewContext(material+'\n'+milestone+'\n(r,f)=>filteredMilestoneRows(r,f).map(x=>[x.idx,x.e.label])',{milestoneText:{boss:'B',bench:'C',area:'A',skill:'S'}});
const r={events:[['boss','B1','boss'],['collectable','T',null],['area','Region','area'],['progress','Skill','skill'],['bench','Rest','bench'],['boss','B2','boss']].map(([kind,label,critical])=>({kind,label,critical}))};
const validate=(f,expected)=>assert.equal(JSON.stringify(evaluate(r,f)),JSON.stringify(expected),f);
validate('boss',[[0,'B1'],[4,'B2']]);validate('area',[[1,'Region']]);validate('bench',[[3,'Rest']]);validate('material',[[2,'Skill']]);validate('ending',[]);validate('off',[]);validate('',[[0,'B1'],[1,'Region'],[2,'Skill'],[3,'Rest'],[4,'B2']]);
assert.equal((src.match(/id="eventFilter"/g)||[]).length,1);assert(!src.includes('id="eventPins"'));assert(src.includes('id="ref-boss"'));assert(src.includes('id="observedFilterBar"'));assert(src.includes('if(drawnEvents++>=400)break'));assert(/\bif\s*\(\s*compareOn\s*\)\s*\{\s*const\s+note\s*=\s*cmpDraw\s*\(\s*"hd"\s*,/u.test(src));
console.log('PASS observed-filter: stable evidence numbering and independent categories in 7 states + old pin toggle removed + reference/comparison/viewport guards');