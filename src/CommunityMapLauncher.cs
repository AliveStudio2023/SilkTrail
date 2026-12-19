using System;
using System.IO;
using System.Security.Cryptography;
using System.Diagnostics;
namespace SilkTrailLive {
 internal sealed class CommunityMapPlan {
   public readonly string Url,Message; public readonly bool Verified;
   public CommunityMapPlan(string url,string message,bool verified){Url=url;Message=message;Verified=verified;}
 }
 internal static class CommunityMapLauncher {
    internal const string FileName="Silksong Map by RainingChain and IdoManti Zoom 25.png";
    internal const string FolderName="社区高清地图-原档";
    internal const string ViewerName="CommunityHD.html";
    internal const string PreviousFastFolder="SilkTrail-Standalone-v0.1.6-Fast";
    internal static string CacheHome(string home){
       if(CommunityTileCache.Ready(home))return Path.GetFullPath(home);
       var old=Path.GetFullPath(Path.Combine(home,"..",PreviousFastFolder));
       return CommunityTileCache.Ready(old)?old:null;
    }
    internal const string Sha="9069FEA5ED4CD540273D0BC0CE92C3C742711E3370435781A25CF1EC179E5207";
    internal const int Width=20500,Height=15000;
    internal const long Length=118784835;
    internal static string KnownMap(string baseFolder){return Path.GetFullPath(Path.Combine(baseFolder,"..",FolderName,FileName));}
    static uint Big32(byte[] x,int p){return ((uint)x[p]<<24)|((uint)x[p+1]<<16)|((uint)x[p+2]<<8)|x[p+3];}
    internal static bool Verify(string f) {
       try{
        using(var fs=new FileStream(f,FileMode.Open,FileAccess.Read,FileShare.Read))return VerifyStream(fs);
       }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}catch(System.Security.SecurityException){return false;}
    }
    internal static bool VerifyStream(Stream fs){
       fs.Position=0;if(fs.Length!=Length)return false;
       var head=new byte[24];PngBin.ReadExact(fs,head,24);
       byte[] sig={137,80,78,71,13,10,26,10,0,0,0,13,73,72,68,82};
       for(int i=0;i<sig.Length;i++)if(head[i]!=sig[i])return false;
       if(Big32(head,16)!=Width||Big32(head,20)!=Height)return false;
       fs.Position=0;
       using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-","")==Sha;
    }
    internal static CommunityMapPlan Prepare(string baseFolder) {
       var viewer=Path.GetFullPath(Path.Combine(baseFolder,ViewerName));
       if(!File.Exists(viewer))return new CommunityMapPlan(null,"没有找到路线／高清查看器。请保留解压目录完整。",false);
       var uri=new Uri(viewer).AbsoluteUri;
       var ownPath=Path.GetFullPath(baseFolder);
       var cache=CacheHome(ownPath);
       if(cache==null)return new CommunityMapPlan(uri,"路线图不需要高清缓存；如需高清图，可在这里准备轻量底图。",false);
       bool own=String.Equals(cache,ownPath,StringComparison.OrdinalIgnoreCase); return new CommunityMapPlan(uri+(own?NativeSuffix:PreviousSuffix),
          own?"路线图和高清底图已打开；高清需先在网页核对缓存。":
          "路线图和高清底图已打开，并沿用上一版缓存；无需重新生成。",true);
    }

    internal const string NativeSuffix="?native-map=v4-tiles",PreviousSuffix="?native-map=v4-tiles&cache=previous";
    internal static ProcessStartInfo StartInfo(string target) {
      string suffix=target!=null&&target.EndsWith(PreviousSuffix,StringComparison.Ordinal)?PreviousSuffix:
         target!=null&&target.EndsWith(NativeSuffix,StringComparison.Ordinal)?NativeSuffix:null;
      if(suffix!=null&&target.StartsWith("file:///",StringComparison.OrdinalIgnoreCase)&&
         target.IndexOf('?')==target.Length-suffix.Length&&
         target.IndexOf('"')<0&&target.IndexOf('\r')<0&&target.IndexOf('\n')<0) {
        string[] roots={Environment.GetEnvironmentVariable("ProgramW6432"),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)};
        foreach(string name in new[]{@"Google\Chrome\Application\chrome.exe",@"Microsoft\Edge\Application\msedge.exe"})foreach(var root in roots){
           if(String.IsNullOrEmpty(root))continue;var candidate=Path.Combine(root,name);
           if(File.Exists(candidate))return new ProcessStartInfo(candidate,"\""+target+"\""){UseShellExecute=false};
        }
        var plain=target.Substring(0,target.Length-suffix.Length);
        return new ProcessStartInfo(new Uri(plain).LocalPath){UseShellExecute=true};
      }
      return new ProcessStartInfo(target){UseShellExecute=true};
    }
 }
}