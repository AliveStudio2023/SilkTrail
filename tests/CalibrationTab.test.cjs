const fs=require("node:fs"),path=require("node:path"),a=require("node:assert/strict");
const s=fs.readFileSync(path.join(__dirname,"../CommunityHD.html"),"utf8"),h=s.match(/<a\b[^>]*id="calibrationToolLink"[^>]*>/g)||[];
a.equal(h.length,1);
a.match(h[0],/href="CommunityHD-Calibrate\.html"/);
a.match(h[0],/target="_blank"/);
a.match(h[0],/rel="noopener noreferrer"/);
a.doesNotMatch(h[0],/download\b|onclick\b/);
a.match(s,/<input\b[^>]*id="calFile"[^>]*type="file"/);
console.log("Calibration helper: exactly one opener-isolated local link; user import remains a file picker.");
