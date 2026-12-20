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
    internal static CommunityMapPlan Prepare(string baseFolder){return Prepare(baseFolder,PrivateOriginalViewer.SeedSha);}
    // Explicit digest parameter is used by isolated integration tests only; the WinForms path always uses the fixed build pin.
    internal static CommunityMapPlan PrepareRecent(string baseFolder){return PrepareCore(baseFolder,PrivateOriginalViewer.SeedSha,true);}
    internal static CommunityMapPlan Prepare(string baseFolder,string expectedTemplateSha) {return PrepareCore(baseFolder,expectedTemplateSha,false);}
    static CommunityMapPlan PrepareCore(string baseFolder,string expectedTemplateSha,bool recent) {
       var ownPath=Path.GetFullPath(baseFolder);
       var viewer=Path.Combine(ownPath,ViewerName);
       if(!File.Exists(viewer))return new CommunityMapPlan(null,"没有找到路线／高清查看器。请保留解压目录完整。",false);
       string template=PrivateOriginalViewer.ReadTemplate(ownPath,expectedTemplateSha);
       if(template==null)return new CommunityMapPlan(null,"查看器校验未通过，未打开。请使用完整的本版本；普通手动查看器仍可用。",false);
       const string calToolUnknown="<meta name=\"silktrail-calibration-tool\" content=\"unknown\">";
       var calTool=Path.Combine(ownPath,"CommunityHD-Calibrate.html");
       bool calToolMarked=template.IndexOf(calToolUnknown,StringComparison.Ordinal)>=0&&template.IndexOf(calToolUnknown,StringComparison.Ordinal)==template.LastIndexOf(calToolUnknown,StringComparison.Ordinal);
       if(calToolMarked)
       {
           bool calToolAvailable=false;
           try{calToolAvailable=OriginalMapPreview.PlainFile(calTool);}
           catch(IOException){}catch(UnauthorizedAccessException){}catch(System.Security.SecurityException){}
           template=template.Replace(calToolUnknown,calToolUnknown.Replace("unknown",calToolAvailable?"available":"missing"));
       }
       var cache=CacheHome(ownPath);
       var suffix=cache==null?"":String.Equals(cache,ownPath,StringComparison.OrdinalIgnoreCase)?NativeSuffix:PreviousSuffix;
       var pack=OriginalMapPreview.Read(ownPath);
       bool hd=false;template=PrivateOriginalViewer.WithVerifiedHd(template,cache,out hd);
       template=PrivateOriginalViewer.WithVerifiedDetail(template,ownPath,cache,hd);
       template=PrivateOriginalViewer.WithPoi(ownPath,template);
       bool icons;template=NativePoiIconPack.Embed(ownPath,template,out icons);
       if(recent){
          const string plain="connect-src 'none';";
          int i=template.IndexOf(plain,StringComparison.Ordinal);
          if(i<0||i!=template.LastIndexOf(plain,StringComparison.Ordinal))return new CommunityMapPlan(null,"最近足迹查看器未通过核对；请手动选择文件。",false);
          // Keep the ordinary page's CSP unchanged. This content-addressed variant contains verified map material only, no log or nonce.
          template=template.Replace(plain,"connect-src http://127.0.0.1:*;");
       }
       var generated=PrivateOriginalViewer.TryCreate(ownPath,template,pack,hd,recent||icons||calToolMarked);
       if(recent)return generated==null
          ?new CommunityMapPlan(null,"无法打开最近足迹查看器；请改用手动选择。",false)
          :new CommunityMapPlan(new Uri(generated).AbsoluteUri+suffix,"正在浏览器中读取一次最近足迹。也可点「选择足迹」手动导入。",cache!=null);
       if(generated!=null)
           return new CommunityMapPlan(new Uri(generated).AbsoluteUri+suffix,
             (pack!=null||hd)?"已准备本机地图。导入足迹后切换高清可在自动核对的速览查看可定位路线；本机高清细节就绪时，放大会自动按需核验。":"没有可自动核对的本机地图；可以先导入足迹查看列表或示意图。",cache!=null);
       return new CommunityMapPlan(new Uri(viewer).AbsoluteUri+suffix,
         "暂时不能自动使用原版地图。先显示足迹清单和可校准的路线示意，不需要等地图核对。",cache!=null);
    }
    internal const string NativeSuffix="?native-map=v4-tiles",PreviousSuffix="?native-map=v4-tiles&cache=previous";
    internal const string OriginalSuffix="?original=preview",OriginalTail="&original=preview";
    static System.Collections.Generic.IEnumerable<string> ChromiumPaths(){
       string[] roots={Environment.GetEnvironmentVariable("ProgramW6432"),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)};
       foreach(string name in new[]{@"Google\Chrome\Application\chrome.exe",@"Microsoft\Edge\Application\msedge.exe"})foreach(var root in roots)
          if(!String.IsNullOrEmpty(root))yield return Path.Combine(root,name);
    }
    static readonly string[] PreviewQueries={PreviousSuffix+OriginalTail,NativeSuffix+OriginalTail,PreviousSuffix,NativeSuffix,OriginalSuffix};
    internal static ProcessStartInfo StartInfo(string target) {
      bool recent=false;
      if(target!=null){
         int hash=target.IndexOf("#recent=",StringComparison.Ordinal);
         if(hash>=0&&target.StartsWith("file:///",StringComparison.OrdinalIgnoreCase)&&
            System.Text.RegularExpressions.Regex.IsMatch(target.Substring(hash),@"^#recent=[0-9]{1,5},[0-9a-f]{32}$",System.Text.RegularExpressions.RegexOptions.CultureInvariant)&&
            target.IndexOf('#')==hash&&target.IndexOf('"')<0&&target.IndexOf('\r')<0&&target.IndexOf('\n')<0)recent=true;
      }
      if(recent){
         foreach(var q in ChromiumPaths())if(File.Exists(q))return new ProcessStartInfo(q,"\""+target+"\""){UseShellExecute=false};
         throw new InvalidOperationException("The recent-view browser could not be found");
      }
      string suffix=null;
      if(target!=null)foreach(var q in PreviewQueries)if(target.EndsWith(q,StringComparison.Ordinal)){suffix=q;break;}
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