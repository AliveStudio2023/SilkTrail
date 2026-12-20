using System;using System.IO;using System.Security.Cryptography;using System.Text;
namespace SilkTrailLive {
// Only the included immutable HTML template may be combined with the fixed approved two-layer local original pack.
// The browser does not trust this filename, a URL parameter, or native validation: it verifies the separate pinned bytes again.
internal static class PrivateOriginalViewer {
 internal const string SeedSha="F9DBFAD0B50E32795635C63718B7ADC78412BD0D079229997FA24AEBB3603E2A";
 internal const string Token="<script type=\"application/json\" id=\"nativeOriginalAsset\">null</script>";
 internal const string LocalNamePrefix="CommunityHD-LocalOriginal-";
 static readonly UTF8Encoding StrictUtf8=new UTF8Encoding(false,true);
 const int MaxTemplate=650*1024,MaxLocalView=4*1024*1024;
 internal static string ReadTemplate(string home,string expectedSha){
   try{
     if(!OriginalMapPreview.PlainDirectory(home))return null;
     string f=Path.Combine(home,CommunityMapLauncher.ViewerName);
     if(!OriginalMapPreview.PlainFile(f))return null;
     using(var s=new FileStream(f,FileMode.Open,FileAccess.Read,FileShare.Read)){
       if(s.Length<128||s.Length>MaxTemplate)return null;
       var b=new byte[(int)s.Length];PngBin.ReadExact(s,b,b.Length);
       if(!String.Equals(OriginalMapPreview.Digest(b),expectedSha,StringComparison.OrdinalIgnoreCase))return null;
       var html=StrictUtf8.GetString(b);
       int at=html.IndexOf(Token,StringComparison.Ordinal);
       return at>=0&&html.IndexOf(Token,at+Token.Length,StringComparison.Ordinal)<0?html:null;
     }
   }catch(IOException){return null;}catch(UnauthorizedAccessException){return null;}
    catch(ArgumentException){return null;}catch(System.Security.SecurityException){return null;}
 }
 static bool IsExactFile(string f,int size,string sha){
   if(!OriginalMapPreview.PlainFile(f))return false;
   using(var s=new FileStream(f,FileMode.Open,FileAccess.Read,FileShare.Read))using(var h=SHA256.Create()){
      return s.Length==size&&BitConverter.ToString(h.ComputeHash(s)).Replace("-","")==sha;
   }
 }
 internal static string WithVerifiedHd(string template,string cache,out bool embedded){
   embedded=false;const string key="<script type=\"application/json\" id=\"nativeHdOverviewAsset\">null</script>";
   if(template==null||cache==null||template.IndexOf(key,StringComparison.Ordinal)<0||template.IndexOf(key,StringComparison.Ordinal)!=template.LastIndexOf(key,StringComparison.Ordinal))return template;
   try{
    string dir=CommunityTileCache.At(cache), f=Path.Combine(dir,"overview.png");
    if(!OriginalMapPreview.PlainDirectory(dir)||!OriginalMapPreview.PlainFile(f))return template;
    byte[] b=new byte[792047];
    using(var fs=new FileStream(f,FileMode.Open,FileAccess.Read,FileShare.Read)){if(fs.Length!=b.Length)return template;PngBin.ReadExact(fs,b,b.Length);}
    if(OriginalMapPreview.Digest(b)!="27FED4484CA7E77C838034CB1E5B24752966E36D5FB13819A7FE7518A48D44D6")return template;
    embedded=true;return template.Replace(key,key.Replace(">null<",">\""+Convert.ToBase64String(b)+"\"<"));
   }catch(IOException){return template;}catch(UnauthorizedAccessException){return template;}catch(System.Security.SecurityException){return template;}
 }
 internal static string WithVerifiedDetail(string template,string home,string cache,bool hd){
   const string key="<script type=\"application/json\" id=\"nativeHdDetailManifest\">null</script>";
   if(!hd||cache==null||template==null||template.IndexOf(key,StringComparison.Ordinal)<0||template.IndexOf(key,StringComparison.Ordinal)!=template.LastIndexOf(key,StringComparison.Ordinal))return template;
   try{
     string root=Path.Combine(home,"HDDetailCache-v4"),stamp=Path.Combine(root,"ready.txt");
     if(!OriginalMapPreview.PlainDirectory(root)||!OriginalMapPreview.PlainFile(stamp))return template;
     const string manifest="5C7E61389D8D17F1C65A9868D0F6294F567EC330A72F1A361850D8112C115F3B";
     byte[] mark=Encoding.ASCII.GetBytes("silktrail-detail-v1\n"+manifest.ToLowerInvariant()+"\n1663\n");
     if(!IsExactFile(stamp,mark.Length,OriginalMapPreview.Digest(mark)))return template;
     string mf=Path.Combine(CommunityTileCache.At(cache),"ready.json");
     if(!OriginalMapPreview.PlainFile(mf))return template;
     byte[] data=new byte[133667];
     using(var fs=new FileStream(mf,FileMode.Open,FileAccess.Read,FileShare.Read)){if(fs.Length!=data.Length)return template;PngBin.ReadExact(fs,data,data.Length);}
     if(OriginalMapPreview.Digest(data)!=manifest)return template;
     return template.Replace(key,key.Replace(">null<",">\""+Convert.ToBase64String(data)+"\"<"));
   }catch(IOException){return template;}catch(UnauthorizedAccessException){return template;}catch(System.Security.SecurityException){return template;}
 }
 internal static string WithPoi(string home,string template){
   const string token="<script type=\"application/json\" id=\"nativePoiAsset\">null</script>";
   try{
     if(template==null||template.IndexOf(token,StringComparison.Ordinal)<0||template.IndexOf(token,StringComparison.Ordinal)!=template.LastIndexOf(token,StringComparison.Ordinal))return template;
     string dir=Path.GetFullPath(Path.Combine(home,"..",CommunityMapLauncher.FolderName)),f=Path.Combine(dir,"silksong_map_data-1813229.json");
     if(!OriginalMapPreview.PlainDirectory(dir)||!OriginalMapPreview.PlainFile(f))return template;
     byte[] b=new byte[401195];using(var fs=new FileStream(f,FileMode.Open,FileAccess.Read,FileShare.Read)){if(fs.Length!=b.Length)return template;PngBin.ReadExact(fs,b,b.Length);}
     if(OriginalMapPreview.Digest(b)!="7B88E7812D2C36030130CFC5645B7A09DEC0E3D6E76A3C0AAB3980CE160E0FD1")return template;
     return template.Replace(token,token.Replace(">null<",">\""+Convert.ToBase64String(b)+"\"<"));
   }catch(IOException){return template;}catch(UnauthorizedAccessException){return template;}catch(System.Security.SecurityException){return template;}
 }
 internal static string TryCreate(string home,string template,OriginalMapPreview.Pack pack,bool hd=false,bool allowBare=false){
   if(template==null||(pack==null&&!hd&&!allowBare))return null;
   string pending=null,root=null;
   try{
      root=Path.GetFullPath(home).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
      if(!OriginalMapPreview.PlainDirectory(root))return null;
      int at=template.IndexOf(Token,StringComparison.Ordinal);
      if(at<0||template.IndexOf(Token,at+Token.Length,StringComparison.Ordinal)>=0)return null;
      // Exactly three approved byte arrays; Base64 cannot contain markup delimiters. Nothing is evaluated as source.
      string json=pack==null?"null":"{\"schema\":\"silktrail-native-original-v1\",\"manifest\":\""+Convert.ToBase64String(pack.Manifest)+
       "\",\"pharloom\":\""+Convert.ToBase64String(pack.Pharloom)+"\",\"undersea\":\""+Convert.ToBase64String(pack.Undersea)+"\"}";
      string inert=Token.Replace(">null<",">"+json+"<");
      byte[] data=StrictUtf8.GetBytes(template.Substring(0,at)+inert+template.Substring(at+Token.Length));
      if(data.Length>MaxLocalView)return null;
      string sha=OriginalMapPreview.Digest(data);
      string target=Path.Combine(root,LocalNamePrefix+sha.ToLowerInvariant()+".html");
      if(File.Exists(target))return IsExactFile(target,data.Length,sha)?target:null;
      string staging=Path.Combine(root,".silktrail-original-"+Guid.NewGuid().ToString("N")+".tmp");
      using(var f=new FileStream(staging,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
        pending=staging;f.Write(data,0,data.Length);f.Flush(true);
      }
      try{File.Move(staging,target);pending=null;}
      catch(IOException){if(!File.Exists(target)||!IsExactFile(target,data.Length,sha))return null;}
      return IsExactFile(target,data.Length,sha)?target:null;
   }catch(IOException){return null;}catch(UnauthorizedAccessException){return null;}
    catch(ArgumentException){return null;}catch(System.Security.SecurityException){return null;}
    finally{
      if(pending!=null)try{
        if(String.Equals(Path.GetDirectoryName(pending),root,StringComparison.OrdinalIgnoreCase)&&File.Exists(pending)&&OriginalMapPreview.PlainFile(pending))File.Delete(pending);
      }catch(IOException){}catch(UnauthorizedAccessException){}catch(System.Security.SecurityException){}
    }
 }
}}
