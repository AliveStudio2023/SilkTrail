const assert=require("node:assert/strict"),path=require("node:path"),fs=require("node:fs"),crypto=require("node:crypto");
const dir=path.resolve(__dirname,".."),file=fs.readFileSync(path.join(dir,"CommunityHD.html"));
const src=fs.readFileSync(path.join(dir,"src","PrivateOriginalViewer.cs"),"utf8");
const matches=[...src.matchAll(/\bSeedSha="([0-9A-F]{64})"/g)];
assert.equal(matches.length,1);
assert.equal(crypto.createHash("sha256").update(file).digest("hex").toUpperCase(),matches[0][1]);
assert.equal(file.toString("utf8").split('<script type="application/json" id="nativeOriginalAsset">null</script>').length,2);
assert(file.length>128&&file.length<=650*1024);
console.log("Native map packaged seed pin, unique original-map insertion token and HTML bounds match.");
