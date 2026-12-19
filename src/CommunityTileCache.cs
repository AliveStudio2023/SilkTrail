using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
namespace SilkTrailLive {
internal static class CommunityTileCache {
 internal const string DirectoryName="community-hd-tiles-v4", ReadyFile="ready.json";
 internal const int TileSize=512,Levels=5;
 internal const long Limit=800L*1024*1024,MinFree=Limit+300L*1024*1024;
 internal static string At(string home){return Path.GetFullPath(Path.Combine(home,DirectoryName));}
 static int Div(int a,int b){return (a+b-1)/b;}
 static bool IsInside(string child,string root){return string.Equals(Path.GetDirectoryName(Path.GetFullPath(child)),Path.GetFullPath(root),StringComparison.OrdinalIgnoreCase);}
 static bool Pinned(string path,string expected="5C7E61389D8D17F1C65A9868D0F6294F567EC330A72F1A361850D8112C115F3B",long? exactLength=null) {
   if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)return false;
   using(var f=File.OpenRead(path))using(var sha=SHA256.Create()){
      if(exactLength.HasValue?f.Length!=exactLength.Value:(f.Length<100||f.Length>512*1024))return false;
      return BitConverter.ToString(sha.ComputeHash(f)).Replace("-","")==expected;
   }
 }

 internal static bool Ready(string home){
   try{
     var at=At(home);
     for(var d=new DirectoryInfo(at);d!=null;d=d.Parent){
        if(!d.Exists||(d.Attributes&FileAttributes.ReparsePoint)!=0)return false;
     }
     var marker=new FileInfo(Path.Combine(at,ReadyFile));var overview=new FileInfo(Path.Combine(at,"overview.png"));
     if(!marker.Exists||!overview.Exists||marker.Length<100||marker.Length>512*1024||overview.Length<25)return false;
     // The user-selected browser path pins this entire file and lazily checks each displayed tile.
     // The quick native readiness check deliberately does not re-read hundreds of tile files.
     return Pinned(marker.FullName)&&Pinned(overview.FullName,"27FED4484CA7E77C838034CB1E5B24752966E36D5FB13819A7FE7518A48D44D6",792047);
   }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}catch(System.Security.SecurityException){return false;}
 }
 internal static void Build(string home,Action<int> progress,Func<bool> cancel){
    var root=Path.GetFullPath(home).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
    var dest=At(root);
    if(!IsInside(dest,root))throw new InvalidOperationException("缓存目录解析异常");
    using(var mutex=new Mutex(false,@"Local\SilkTrail.CommunityHdTiles.9069fea5")){
       bool held;try{held=mutex.WaitOne(0);}catch(AbandonedMutexException){held=true;}
       if(!held)throw new IOException("已有一个轻量图准备任务在运行。");
       try{
        if(Ready(root))return;
        if(Directory.Exists(dest)||File.Exists(dest))throw new IOException("此处已有非完整缓存，为保护原文件未覆盖。");
        var drive=new DriveInfo(Path.GetPathRoot(root));
        if(drive.AvailableFreeSpace<MinFree)throw new IOException("磁盘需要至少 1.1 GiB 可用空间。");
        var map=CommunityMapLauncher.KnownMap(root);
        if(!File.Exists(map))throw new IOException("没有找到相邻的作者原 PNG。");
        string staging=Path.Combine(root,"community-hd-tiles-v4-partial-"+Guid.NewGuid().ToString("N"));
        if(!IsInside(staging,root))throw new InvalidOperationException("临时目录解析异常");
        using(var f=new FileStream(map,FileMode.Open,FileAccess.Read,FileShare.Read,65536)){
           if(!CommunityMapLauncher.VerifyStream(f))throw new InvalidDataException("原图不符合已核验 v4 版本。");
           try{
             Directory.CreateDirectory(staging);Generate(f,staging,new TileBudget(Limit),progress,cancel,CommunityMapLauncher.Sha);
             if(cancel!=null&&cancel())throw new OperationCanceledException();
             if(Directory.Exists(dest)||File.Exists(dest))throw new IOException("已有缓存，未覆盖。");
             if(!Pinned(Path.Combine(staging,ReadyFile)))throw new InvalidDataException("本地生成结果与已核验瓦片指纹不同。不会发布不匹配的底图。");
             Directory.Move(staging,dest);
           }catch{Cleanup(staging,root);throw;}
        }
       }finally{mutex.ReleaseMutex();}
    }
 }
 static void Cleanup(string staging,string root){
   try{
      if(!IsInside(staging,root)||!Path.GetFileName(staging).StartsWith("community-hd-tiles-v4-partial-",StringComparison.Ordinal)||!Directory.Exists(staging)||(File.GetAttributes(staging)&FileAttributes.ReparsePoint)!=0)return;
      for(int l=0;l<Levels;l++){var dir=Path.Combine(staging,l.ToString(CultureInfo.InvariantCulture));
         if(!Directory.Exists(dir)||(File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)continue;
         foreach(var f in Directory.GetFiles(dir,"*.png",SearchOption.TopDirectoryOnly))if(IsInside(f,dir))File.Delete(f);
         if(!Directory.EnumerateFileSystemEntries(dir).Any())Directory.Delete(dir,false);
      }
      foreach(var name in new[]{"overview.png",ReadyFile}){var f=Path.Combine(staging,name);if(IsInside(f,staging)&&File.Exists(f))File.Delete(f);}
      if(!Directory.EnumerateFileSystemEntries(staging).Any())Directory.Delete(staging,false);
   }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 internal static void Generate(Stream source,string output,TileBudget budget,Action<int> progress,Func<bool> cancel,string originalSha){
   using(var rows=new PngScanlines(source)){
      using(var level=new PyramidLevel(output,0,rows.Width,rows.Height,budget)){
         for(int y=0;y<rows.Height;y++){
           if(cancel!=null&&cancel())throw new OperationCanceledException();
           level.Push(rows.Read());
           if(progress!=null&&(y%128==0||y+1==rows.Height))progress((y+1)*96/rows.Height);
         }
      }
      if(progress!=null)progress(97);
      Manifest(output,rows.Width,rows.Height,originalSha,cancel);
   }
   if(progress!=null)progress(100);
 }
 static void Manifest(string output,int w,int h,string originalSha,Func<bool> cancel){
   var names=new List<string>();names.Add("overview.png");
   for(int l=0;l<Levels;l++){
      int lw=Div(w,1<<l),lh=Div(h,1<<l);
      for(int y=0;y<Div(lh,TileSize);y++)for(int x=0;x<Div(lw,TileSize);x++)
        names.Add(l.ToString(CultureInfo.InvariantCulture)+"/"+x.ToString(CultureInfo.InvariantCulture)+"-"+y.ToString(CultureInfo.InvariantCulture)+".png");
   }
   names.Sort(StringComparer.Ordinal);
   string head=String.Format(CultureInfo.InvariantCulture,"{{\"schema\":\"silktrail-tiles-v4\",\"source_sha256\":\"{0}\",\"width\":{1},\"height\":{2},\"tile_size\":512,\"levels\":5,\"tiles\":{{",originalSha.ToLowerInvariant(),w,h);
   var data=new StringBuilder(head);
   using(var sha=SHA256.Create())for(int i=0;i<names.Count;i++){
       if(cancel!=null&&cancel())throw new OperationCanceledException();
       var n=names[i];using(var f=File.OpenRead(Path.Combine(output,n.Replace('/',Path.DirectorySeparatorChar)))){
          if(i>0)data.Append(',');
          var hash=BitConverter.ToString(sha.ComputeHash(f)).Replace("-","").ToLowerInvariant();
          data.Append('"').Append(n).Append("\":\"").Append(hash).Append('"');
       }
   }
   data.Append("}}");var bytes=new UTF8Encoding(false).GetBytes(data.ToString());if(bytes.Length>512*1024)throw new IOException("缓存校验清单超过安全上限");
   using(var f=new FileStream(Path.Combine(output,ReadyFile),FileMode.CreateNew,FileAccess.Write,FileShare.None))f.Write(bytes,0,bytes.Length);
 }
 sealed class PyramidLevel : IDisposable {
    readonly string dir;readonly int w,h,level;int y;
    readonly PngRgbWriter[] writers;readonly TileBudget budget;PngRgbWriter overview;readonly PyramidLevel next;
    byte[] held,half;bool hasHalf;
    public PyramidLevel(string root,int level,int width,int height,TileBudget budget){
      w=width;h=height;this.level=level;this.budget=budget;
      dir=Path.Combine(root,level.ToString(CultureInfo.InvariantCulture));Directory.CreateDirectory(dir);writers=new PngRgbWriter[Div(w,TileSize)];
      if(level+1<Levels){next=new PyramidLevel(root,level+1,Div(w,2),Div(h,2),budget);held=new byte[w*3+1];half=new byte[Div(w,2)*3+1];}
      else overview=new PngRgbWriter(Path.Combine(root,"overview.png"),w,h,budget);
    }
    public void Push(byte[] line){
       if(y>=h)throw new InvalidDataException("瓦片行数异常");
       if(y%TileSize==0)for(int x=0;x<writers.Length;x++)writers[x]=new PngRgbWriter(Path.Combine(dir, String.Format(CultureInfo.InvariantCulture,"{0}-{1}.png",x,y/TileSize)),Math.Min(TileSize,w-x*TileSize),Math.Min(TileSize,h-y),budget);
       for(int x=0;x<writers.Length;x++)writers[x].Push(line,1+x*TileSize*3);
       if(overview!=null)overview.Push(line,1);
       if(next!=null){
          if(hasHalf||y+1==h){
             byte[] above=hasHalf?held:line;
             for(int x=0,j=1;x<w;x+=2,j+=3){
                int a=1+3*x,b=x+1<w?a+3:a;
                for(int k=0;k<3;k++)half[j+k]=(byte)((above[a+k]+above[b+k]+line[a+k]+line[b+k]+2)>>2);
             }
             next.Push(half);hasHalf=false;
          }else{Buffer.BlockCopy(line,0,held,0,held.Length);hasHalf=true;}
       }
       y++;
       if(y%TileSize==0||y==h)FinishRow();
    }
    void FinishRow(){
       Exception first=null;
       for(int k=0;k<writers.Length;k++){
          var f=writers[k];writers[k]=null;if(f==null)continue;
          try{f.Dispose();}catch(Exception e){if(first==null)first=e;}
       }
       if(first!=null)throw first;
    }
    public void Dispose(){try{FinishRow();}finally{try{if(next!=null)next.Dispose();}finally{if(overview!=null){overview.Dispose();overview=null;}}}}
 }
}
}