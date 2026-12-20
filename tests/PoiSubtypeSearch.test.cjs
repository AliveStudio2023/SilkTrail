
"use strict";
const fs=require("node:fs"),vm=require("node:vm"),a=require("node:assert/strict"),path=require("node:path");
const raw=fs.readFileSync(path.join(__dirname,"..","CommunityHD.html"),"utf8");
const src=raw.match(/function poiFindRosaryAlias\([\s\S]+?\n\s*\}(?=\n\s*function poiFindIndex)/)?.[0];a.ok(src);
const alias=vm.runInNewContext("(()=>{"+src+"return poiFindRosaryAlias;})()");
a.match(alias("rosary","Rosary Chest"),/念珠宝箱/);
a.doesNotMatch(alias("rosary","Rosaries"),/宝箱/);
a.match(alias("rosaryString","Rosary String Dispenser"),/分配器/);
a.doesNotMatch(alias("rosaryString","Rosary String"),/分配器|项链/);
a.match(alias("rosaryString","Heavy Rosary Necklace"),/项链/);
a.equal(alias("lever","Rosary Chest"),"");
a.equal(alias("rosary","Rusty Box"),"");
console.log("Exact pinned subtype aliases do not leak through broader category search.");
