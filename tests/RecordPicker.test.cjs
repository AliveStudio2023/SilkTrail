const fs=require("node:fs"),a=require("node:assert/strict"),path=require("node:path");
const s=fs.readFileSync(path.join(__dirname,"..","CommunityHD.html"),"utf8");
a.equal((s.match(/<select id="run"/g)||[]).length,1);
a.match(s,/simpleMeta"\)\.insertBefore\(\$\("runSelector"\),\$\("observedFilterBar"\)\)/);
a.doesNotMatch(s,/simpleDirect"\)\.append\(\$\("runSelector"\)\)/);
a.match(s,/id="run" aria-label="当前记录段" aria-describedby="activeRecordHint"/);
a.match(s,/\$\("runSelector"\)\.hidden=runs\.length<2/);
console.log("Active record picker: one real native select, primary host and accessible instructions, no copied menu.");