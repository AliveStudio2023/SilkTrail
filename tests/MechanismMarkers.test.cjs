
const fs=require("node:fs"),a=require("node:assert/strict"),crypto=require("node:crypto"),vm=require("node:vm"),path=require("node:path");
const h=fs.readFileSync(path.join(__dirname,"..","CommunityHD.html"),"utf8");
const d=h.match(/<symbol id="st-icon-licensed-lever" viewBox="0 0 512 512"><path fill="#fff" d="([MmAaCcHhLlQqSsTtVvZz0-9eE. ,+-]+)"\/><\/symbol>/u)?.[1];
a.equal(crypto.createHash("sha256").update(d).digest("hex"),"4400b6c2757410ebc32ed5f7a49d9897ac23be3ad239c33dab56b35f99aa93fc");
const src=h.match(/function verifiedLegacyLeverScene[\s\S]+?\n\}\n(?=function oldParse)/)?.[0];a.ok(src);
const type=vm.runInThisContext("(()=>{"+src+"return verifiedLegacyLeverScene;})()");
const q={name:"Lever",iconUrl:"lever.png",uid:632,flag:"@bool,demo_a,Song_lever_side,true"};
a.equal(type("permFlags",q),"demo_a");
for(const simple of [{flag:"@bool,demo_b,propeller,true"},{flag:"@,playerData.foo,true"},{name:"One Way Shortcut"},{uid:"632"}])a.equal(type("permFlags",{...q,...simple}),null);
a.equal(type("shortcut",q),null);
const n=JSON.parse(h.match(/const nativeLeverInputs=(\[.*?\]),nativeLeverMemo/u)[1]);
a.deepEqual(n,[]);
console.log("Mechanism classification and original CC-BY icon verified; private actor catalogue absent.");
