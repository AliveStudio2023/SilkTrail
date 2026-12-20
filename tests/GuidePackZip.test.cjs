'use strict';
const fs=require('node:fs'),path=require('node:path'),vm=require('node:vm'),assert=require('node:assert/strict'),zlib=require('node:zlib');
const file=path.resolve(process.argv[2]||path.join(__dirname,'..','CommunityHD.html'));let src=fs.readFileSync(file,'utf8');
const start=src.indexOf('const guidePackPngMax='),end=src.indexOf('/* End ST-GUIDE-ZIP-01 pure payload');
assert(start>=0&&end>start);src=src.slice(start,end);
const g=vm.runInNewContext(src+'\n({crc:guidePackCrc32,zip:guidePackMakeZip,idx:guidePackMakeIndex,build:guidePackBuild})',{TextEncoder,Uint8Array,DataView,Blob});
assert.equal(g.crc(new TextEncoder().encode('123456789')),0xCBF43926);
assert.equal(g.crc(new Uint8Array()),0);
function crcSlow(u){let c=-1;for(const b of u){c^=b;for(let k=0;k<8;k++)c=c&1?(c>>>1)^0xedb88320:c>>>1}return (c^-1)>>>0;}
function png(kind){const w=2560,h=1600,head=Buffer.alloc(13);head.writeUInt32BE(w);head.writeUInt32BE(h,4);head[8]=8;head[9]=2;
 const raw=Buffer.alloc((w*3+1)*h);
 for(let y=0;y<h;y++)for(let x=0;x<w;x++){const i=y*(w*3+1)+x*3+1,scalar=(x>320&&x<2130&&((y>450&&y<468)||(y>750&&y<772))||(x>980&&x<1008&&y>420&&y<805))?1:0;raw[i]=scalar?240:16;raw[i+1]=scalar?200:28;raw[i+2]=scalar?55+kind:29;}
 const c=(tag,data)=>{const n=Buffer.alloc(4),c=Buffer.alloc(4),b=Buffer.from(tag);n.writeUInt32BE(data.length);c.writeUInt32BE(crcSlow(Buffer.concat([b,data])));return Buffer.concat([n,b,data,c])};
 return new Uint8Array(Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),c('IHDR',head),c('IDAT',zlib.deflateSync(raw)),c('IEND',Buffer.alloc(0))]));
}
function parse(buffer){const d=Buffer.from(buffer),tail=d.length-22,n=d.readUInt16LE(tail+10);assert.equal(d.readUInt32LE(tail),0x06054b50);let central=d.readUInt32LE(tail+16),height=0;const got={};
 for(let k=0;k<n;k++){assert.equal(d.readUInt32LE(central),0x02014b50);assert.equal(d.readUInt16LE(central+10),0);const crc=d.readUInt32LE(central+16),sz=d.readUInt32LE(central+20),len=d.readUInt16LE(central+28),offset=d.readUInt32LE(central+42);
  assert.equal(sz,d.readUInt32LE(central+24));assert.equal(d.readUInt32LE(offset),0x04034b50);assert.equal(d.readUInt16LE(offset+26),len);const name=d.subarray(central+46,central+46+len).toString();assert.equal(d.subarray(offset+30,offset+30+len).toString(),name);const b=d.subarray(offset+30+len,offset+30+len+sz);assert.equal(crc,crcSlow(b));assert.equal(crc,d.readUInt32LE(offset+14));
  got[name]=b;if(name.endsWith('.png')){assert.equal(b.readUInt32BE(16),2560);assert.equal(b.readUInt32BE(20),1600);}
  central+=46+len;
 }assert.equal(central,tail);return got;}
(async()=>{const a=png(1),b=png(2),rows=[{ordinal:1,result:'image',labeled:4,unplaced:2,excluded:1},{ordinal:2,result:'timeline',unplaced:3},{ordinal:3,result:'image',labeled:9,noteClipped:true},{ordinal:4,result:'limit'}];
 const first=g.zip([{ordinal:1,bytes:a},{ordinal:3,bytes:b}],rows,{grouped:true}),second=g.zip([{ordinal:1,bytes:a},{ordinal:3,bytes:b}],rows,{grouped:true});
 const f=await first.blob.arrayBuffer(),sec=await second.blob.arrayBuffer();assert.deepEqual(Buffer.from(f),Buffer.from(sec));const entries=parse(f);assert.deepEqual(Object.keys(entries),['INDEX.txt','01.png','03.png']);const index=entries['INDEX.txt'].toString('utf8');
 assert(index.includes('仅时间线')&&index.includes('20 张')&&index.includes('4 章')&&index.includes('手动确认')&&index.includes('手动不纳入'));
 assert.throws(()=>g.zip([{ordinal:3,bytes:b},{ordinal:1,bytes:a}],rows));
 assert.throws(()=>g.zip([{ordinal:1,bytes:new Uint8Array(80)},{ordinal:3,bytes:b}],rows));
 assert.throws(()=>g.idx(Array.from({length:21},(_,i)=>({ordinal:i+1,result:'image'}))));
 assert.throws(()=>g.idx([{ordinal:1,result:'../../evil.exe'}]));
 const wrong=a.slice();new DataView(wrong.buffer).setUint32(16,800);assert.throws(()=>g.zip([{ordinal:1,bytes:wrong},{ordinal:3,bytes:b}],rows));
 let active=true,rendered=[],pulses=[];
 const output=await g.build([{ordinal:1,drawable:true},{ordinal:2,drawable:false,unplaced:8},{ordinal:3,drawable:true}],{current:()=>active,render:async c=>(rendered.push(c.ordinal),{bytes:a,labeled:1}),report:r=>pulses.push(r.stage),maxPages:1});
 assert.deepEqual(rendered,[1]);assert.deepEqual(pulses,['render','pack']);assert.equal(output.counts.limit,1);assert.equal(output.counts.timeline,1);
 const bytesCap=await g.build([{ordinal:1,drawable:true},{ordinal:2,drawable:true}],{current:()=>true,render:async()=>({bytes:a,labeled:1}),maxBytes:a.length});assert.equal(bytesCap.counts.image,1);assert.equal(bytesCap.counts.limit,1);
 await assert.rejects(g.build([{ordinal:1,drawable:true}],{current:()=>active,render:async()=>{active=false;return {bytes:a,labeled:1}}}),e=>e.name==='AbortError');
 await assert.rejects(g.build([{ordinal:1,drawable:true}],{current:()=>true,render:async()=>{throw Error('synthetic PNG failed')}}),/failed/);
 const o=process.argv[3];if(o)fs.writeFileSync(path.resolve(o),Buffer.from(f),{flag:'wx'});
 console.log('PASS independent ZIP framing/CRC/IHDR, deterministic, omitted-chapter index, count/byte caps, malformed rejection, sequential audited batch and abort');
})().catch(e=>{console.error(e);process.exitCode=1;});