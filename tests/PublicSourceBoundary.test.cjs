"use strict";
const a=require("node:assert/strict"),f=require("node:fs"),p=require("node:path");
const root=p.resolve(__dirname,".."),r=n=>f.readFileSync(p.join(root,n),"utf8");
const html=r("CommunityHD.html"),video=r("视频攻略路线.html");
const d=(s,id)=>JSON.parse(s.match(new RegExp('<script\\b(?=[^>]*\\bid="'+id+'")[^>]*>([\\s\\S]*?)</script>'))[1]);
a.deepEqual(d(html,"payload"),{width:20500,height:15000,matches:{},nativeSizes:{demo_a:[120,50],demo_b:[150,70],demo_c:[100,60]}});
const g=d(html,"routeGeometry");a.deepEqual(Object.values(g).flatMap(l=>l.rooms.map(s=>s[0])),["demo_a","demo_b","demo_c"]);
a(Object.values(g).every(l=>l.refs.length===0));
for(const tag of ["nativeOriginalAsset","nativeHdOverviewAsset","nativePoiIconAsset","nativePoiAsset","nativeHdDetailManifest"])a.equal(d(html,tag),null);
a.match(html,/const nativeLeverInputs=\[\]/u);
a.match(html,/const knownDirections=new Map\(\)/u);
a.deepEqual(d(video,"guideResources"),{original:{},hd:{localTiles:false},preset:null});
a.deepEqual(Object.values(d(video,"coverage")).flatMap(l=>l.rooms.map(s=>s[0])),["demo_a","demo_b","demo_c"]);
for(const h of [html,video,r("CommunityHD-Calibrate.html")]){
 a.doesNotMatch(h,/iVBORw0KGgo[A-Za-z0-9+/=]{20}|[A-Za-z]:[\\/](?:Users|Documents and Settings)[\\/][0-9]{5,}|\/(?:Users|home)\/[0-9]{5,}|(?:desktop|laptop)-[a-z0-9]{6,}|assets-input-plan|native-proof/iu);
 a.doesNotMatch(h,/<script\b[^>]*src\s*=\s*["']https?:/iu);
}
a.match(r("src/ProcessRead.cs"),/SILKTRAIL_GAME_DIR/u);
a.doesNotMatch(r("src/ProcessRead.cs"),/\bconst string SteamPath/u);
a.match(r(".gitattributes"),/^\* -text$/mu);
a.match(r("THIRD-PARTY-LEVER.txt"),/Lever icon by Lorc[\s\S]+?CC BY 3\.0/);
console.log("PASS public source boundary: no private map payloads/icons/direction/actor rows, portable sandbox, canonical hash bytes.");
