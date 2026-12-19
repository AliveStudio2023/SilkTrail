using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

namespace SilkTrailLive {
internal static class PngBin {
 internal static readonly byte[] Signature={137,80,78,71,13,10,26,10};
 static readonly uint[] Crc=Table();
 static uint[] Table(){var t=new uint[256];for(uint i=0;i<256;i++){uint c=i;for(int j=0;j<8;j++)c=(c&1)!=0?0xedb88320u^(c>>1):c>>1;t[i]=c;}return t;}
 internal static void ReadExact(Stream s,byte[] b,int n){for(int p=0;p<n;){int r=s.Read(b,p,n-p);if(r==0)throw new InvalidDataException("PNG 数据不完整");p+=r;}}
 internal static uint Get(byte[] b,int i){return ((uint)b[i]<<24)|((uint)b[i+1]<<16)|((uint)b[i+2]<<8)|b[i+3];}
 internal static void Put(byte[] b,int i,uint n){b[i]=(byte)(n>>24);b[i+1]=(byte)(n>>16);b[i+2]=(byte)(n>>8);b[i+3]=(byte)n;}
 internal static void Chunk(Stream s,string name,byte[] data,int n,TileBudget guard){
   if(guard!=null)guard.Bytes(n+12);
   var h=new byte[8];Put(h,0,(uint)n);uint c=0xffffffffu;
   for(int i=0;i<4;i++){h[i+4]=(byte)name[i];c=Crc[(c^h[i+4])&255]^(c>>8);}
   for(int i=0;i<n;i++)c=Crc[(c^data[i])&255]^(c>>8);
   s.Write(h,0,8);s.Write(data,0,n);Put(h,0,~c);s.Write(h,0,4);
 }
}
internal sealed class TileBudget {
 long used;readonly long cap;
 public TileBudget(long cap){this.cap=cap;}
 public long Used{get{return used;}}
 public void Bytes(int n){if(n<0||used+n>cap)throw new IOException("轻量图缓存超过大小上限，原图未改变。");used+=n;}
}
internal sealed class PngIdatInput : Stream {
 readonly Stream file;
 readonly List<long> positions=new List<long>();readonly List<int> sizes=new List<int>();
 int i,st; long left; public int Width{get;private set;} public int Height{get;private set;}
 internal PngIdatInput(Stream f){
   file=f;file.Position=0;var h=new byte[13];PngBin.ReadExact(f,h,8);
   for(int j=0;j<8;j++)if(h[j]!=PngBin.Signature[j])throw new InvalidDataException("不是 PNG");
   long encoded=0;bool sawHeader=false,finished=false;
   while(f.Position+12<=f.Length){
     PngBin.ReadExact(f,h,8);uint n=PngBin.Get(h,0);string tag=new string(new[]{(char)h[4],(char)h[5],(char)h[6],(char)h[7]});
     long at=f.Position;
     if(n>int.MaxValue||at+(long)n+4>f.Length)throw new InvalidDataException("PNG 区块不完整");
     if(!sawHeader){
       if(tag!="IHDR"||n!=13)throw new InvalidDataException("PNG 缺少尺寸");PngBin.ReadExact(f,h,13);
       uint w=PngBin.Get(h,0),v=PngBin.Get(h,4);
       if(w==0||v==0||w>24576||v>24576||(ulong)w*v>330000000||h[8]!=8||h[9]!=2||h[10]!=0||h[11]!=0||h[12]!=0)
         throw new InvalidDataException("不支持的 RGB8 PNG 编码");
       Width=(int)w;Height=(int)v;sawHeader=true;
     }else if(tag=="IDAT"){
       if(n>0){positions.Add(at);sizes.Add((int)n);encoded+=n;if(positions.Count>200000)throw new InvalidDataException("PNG 分块过多");}
     }else if(tag=="IEND"){finished=true;break;}
     f.Position=at+n+4;
   }
   if(!finished||encoded<6)throw new InvalidDataException("PNG 缺少图像数据");
   left=encoded;
   var z=new byte[2];PngBin.ReadExact(this,z,2);
   if((z[0]&15)!=8||((z[0]<<8)+z[1])%31!=0||(z[1]&32)!=0)throw new InvalidDataException("PNG zlib 编码无效");
   left-=4; // strip zlib wrapper's Adler checksum; exact source bytes verified before decoding
 }
 public override int Read(byte[] b,int offset,int count){
   int got=0;
   while(count>0&&left>0&&i<positions.Count){
     int n=(int)Math.Min(Math.Min(count,left),sizes[i]-st);if(n==0){i++;st=0;continue;}
     file.Position=positions[i]+st;int r=file.Read(b,offset,n);if(r==0)throw new EndOfStreamException();
     st+=r;left-=r;count-=r;offset+=r;got+=r;
   }
   return got;
 }
 public override bool CanRead{get{return true;}} public override bool CanSeek{get{return false;}} public override bool CanWrite{get{return false;}}
 public override long Length{get{throw new NotSupportedException();}} public override long Position{get{throw new NotSupportedException();}set{throw new NotSupportedException();}}
 public override void Flush(){}public override long Seek(long p,SeekOrigin o){throw new NotSupportedException();}public override void SetLength(long x){throw new NotSupportedException();}
 public override void Write(byte[] b,int i,int n){throw new NotSupportedException();}
}
internal sealed class PngScanlines:IDisposable {
 readonly PngIdatInput payload;readonly DeflateStream inflate;byte[] prior,scan;
 public int Width{get{return payload.Width;}}public int Height{get{return payload.Height;}}
 public PngScanlines(Stream source){payload=new PngIdatInput(source);inflate=new DeflateStream(payload,CompressionMode.Decompress,true);prior=new byte[Width*3+1];scan=new byte[Width*3+1];}
 static int Paeth(int a,int b,int c) {int n=a+b-c,pa=Math.Abs(n-a),pb=Math.Abs(n-b),pc=Math.Abs(n-c);return pa<=pb&&pa<=pc?a:pb<=pc?b:c;}
 // The returned buffer lives only until the next row. RGB pixels start at index one.
 public byte[] Read(){
   PngBin.ReadExact(inflate,scan,scan.Length);int f=scan[0];
   if(f==1){for(int x=4;x<scan.Length;x++)scan[x]=unchecked((byte)(scan[x]+scan[x-3]));}
   else if(f==2){for(int x=1;x<scan.Length;x++)scan[x]=unchecked((byte)(scan[x]+prior[x]));}
   else if(f==3){for(int x=1;x<scan.Length;x++)scan[x]=unchecked((byte)(scan[x]+(((x>=4?scan[x-3]:0)+prior[x])>>1)));}
   else if(f==4){for(int x=1;x<scan.Length;x++)scan[x]=unchecked((byte)(scan[x]+Paeth(x>=4?scan[x-3]:0,prior[x],x>=4?prior[x-3]:0)));}
   else if(f!=0)throw new InvalidDataException("PNG 滤波编码无效");
   var r=scan;scan=prior;prior=r;return r;
 }
 public void Dispose(){inflate.Dispose();payload.Dispose();}
}
internal sealed class PngIdatOutput:Stream {
 readonly Stream target;readonly TileBudget budget;readonly byte[] buffer=new byte[16384];int used;
 public PngIdatOutput(Stream f,TileBudget b){target=f;budget=b;}
 public override void Flush(){if(used!=0){PngBin.Chunk(target,"IDAT",buffer,used,budget);used=0;}}
 public override void Write(byte[] b,int i,int n){while(n>0){int c=Math.Min(n,buffer.Length-used);Buffer.BlockCopy(b,i,buffer,used,c);used+=c;i+=c;n-=c;if(used==buffer.Length)Flush();}}
 public override bool CanRead{get{return false;}}public override bool CanSeek{get{return false;}}public override bool CanWrite{get{return true;}}
 public override int Read(byte[] a,int b,int c){throw new NotSupportedException();}public override long Seek(long a,SeekOrigin b){throw new NotSupportedException();}public override void SetLength(long a){throw new NotSupportedException();}
 public override long Length{get{throw new NotSupportedException();}}public override long Position{get{throw new NotSupportedException();}set{throw new NotSupportedException();}}
}
internal sealed class PngRgbWriter : IDisposable {
 FileStream file;PngIdatOutput idat;DeflateStream deflate;readonly TileBudget budget;
 readonly byte[] row,prev;readonly int h;int count;uint a=1,b;
 public PngRgbWriter(string path,int w,int height,TileBudget cap){
   h=height;row=new byte[1+w*3];prev=new byte[1+w*3];budget=cap;
   file=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None,8192);
   try{
    budget.Bytes(8);file.Write(PngBin.Signature,0,8);var head=new byte[13];PngBin.Put(head,0,(uint)w);PngBin.Put(head,4,(uint)height);head[8]=8;head[9]=2;
    PngBin.Chunk(file,"IHDR",head,13,budget);
    idat=new PngIdatOutput(file,budget);idat.Write(new byte[]{0x78,0x01},0,2);deflate=new DeflateStream(idat,CompressionLevel.Fastest,true);
   }catch{file.Dispose();file=null;throw;}
 }
 public void Push(byte[] pixels,int off){
    if(count>=h)throw new InvalidOperationException();
    row[0]=(byte)(count==0?0:2);
    uint aa=a,bb=b;aa+=row[0];bb+=aa;
    for(int z=1;z<row.Length;z++){byte n=pixels[off+z-1];byte x=unchecked((byte)(n-prev[z]));row[z]=x;prev[z]=n;aa+=x;bb+=aa;}
    a=aa%65521;b=bb%65521;deflate.Write(row,0,row.Length);count++;
 }
 public void Dispose(){
   if(file==null)return;
   try{
     if(deflate!=null){deflate.Dispose();deflate=null;}
     if(count==h){var ar=new byte[4];PngBin.Put(ar,0,(b<<16)|a);idat.Write(ar,0,4);idat.Flush();PngBin.Chunk(file,"IEND",new byte[0],0,budget);}
   }finally{file.Dispose();file=null;}
 }
}
}