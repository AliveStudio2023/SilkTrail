using System;using System.IO;using System.Diagnostics;using System.Globalization;using System.Linq;using SilkTrailLive;
class TileCacheTests{
 static int n;static void Check(bool x,string s){if(!x)throw new Exception(s);Console.WriteLine("PASS "+s);n++;}
 static byte Value(int x,int y,int i){return (byte)(i==0?x:i==1?y:x+y);}
 static int Main(string[] a){
   if(a.Length==2&&a[0]=="--local"){var clock=Stopwatch.StartNew();int prev=-1;using(var proc=Process.GetCurrentProcess()){
      CommunityTileCache.Build(a[1],p=>{if(p/10!=prev){prev=p/10;Console.WriteLine("Local cache "+p.ToString(CultureInfo.InvariantCulture)+"%");}},()=>false);
      string dir=CommunityTileCache.At(a[1]);Console.WriteLine("Runtime=" + clock.Elapsed.TotalSeconds.ToString("0.00",CultureInfo.InvariantCulture)+" s; process peak bytes="+proc.PeakWorkingSet64+"; png="+Directory.GetFiles(dir,"*.png",SearchOption.AllDirectories).Length+"; bytes="+new DirectoryInfo(dir).EnumerateFiles("*",SearchOption.AllDirectories).Sum(p=>p.Length));
      return CommunityTileCache.Ready(a[1])?0:8;
   }}
   string root=a[0];Directory.CreateDirectory(root);
   const int w=517,h=515;string orig=Path.Combine(root,"fixture.png");var line=new byte[w*3];
   using(var p=new PngRgbWriter(orig,w,h,new TileBudget(16*1024*1024)))for(int y=0;y<h;y++){for(int x=0;x<w;x++)for(int k=0;k<3;k++)line[x*3+k]=Value(x,y,k);p.Push(line,0);}
   string to=Path.Combine(root,"results");Directory.CreateDirectory(to);
   using(var f=File.OpenRead(orig))CommunityTileCache.Generate(f,to,new TileBudget(16*1024*1024),null,()=>false,new string('0',64));
   using(var f=File.OpenRead(Path.Combine(to,"0","1-1.png")))using(var dec=new PngScanlines(f)){
      Check(dec.Width==5&&dec.Height==3,"rightmost bottom tile dimensions");
      for(int y=0;y<3;y++){var r=dec.Read();for(int x=0;x<5;x++)for(int k=0;k<3;k++)if(r[1+x*3+k]!=Value(512+x,512+y,k))throw new Exception("lossless pixels");}
      Check(true,"L0 native pixels are bit-identical even at edge");
   }
   using(var f=File.OpenRead(Path.Combine(to,"1","0-0.png")))using(var dec=new PngScanlines(f)){
      Check(dec.Width==259&&dec.Height==258,"L1 odd dimensions round up");
      var r=dec.Read();Check(r[1]==1&&r[2]==1&&r[3]==1&&r[4]==3&&r[5]==1&&r[6]==3,"L1 box downsample RGB rounding");
   }
   using(var f=File.OpenRead(Path.Combine(to,"overview.png")))using(var dec=new PngScanlines(f))Check(dec.Width==33&&dec.Height==33,"overview exact ceil-16 geometry");
   var manifest=File.ReadAllText(Path.Combine(to,"ready.json"));Check(manifest.Contains("\"0/1-1.png\"")&&manifest.Contains("\"overview.png\"")&&manifest.Contains("\"width\":517,\"height\":515"),"deterministic width and every tile in checksum manifest");
   string alt=Path.Combine(root,"alt");Directory.CreateDirectory(alt);using(var f=File.OpenRead(orig))CommunityTileCache.Generate(f,alt,new TileBudget(16*1024*1024),null,()=>false,new string('0',64));
   Check(File.ReadAllText(Path.Combine(alt,"ready.json"))==manifest,"independent regeneration identical manifest hashes");
   string too=Path.Combine(root,"tiny-limit");Directory.CreateDirectory(too);try{using(var s=File.OpenRead(orig))CommunityTileCache.Generate(s,too,new TileBudget(2048),null,()=>false,new string('0',64));throw new Exception("cap not enforced");}catch(IOException){}
   Check(!File.Exists(Path.Combine(too,"ready.json")),"disk cap never writes ready manifest");
   string stop=Path.Combine(root,"cancel-stop");Directory.CreateDirectory(stop);try{using(var s=File.OpenRead(orig))CommunityTileCache.Generate(s,stop,new TileBudget(16*1024*1024),null,()=>true,new string('0',64));throw new Exception("not cancelled");}catch(OperationCanceledException){}
   Check(!File.Exists(Path.Combine(stop,"ready.json")),"cancelled generation is not marked ready");
   Console.WriteLine("PASS STREAMING TILES "+n);return 0;
 }
}