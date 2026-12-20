using System;using System.IO;using System.Security.Cryptography;
namespace SilkTrailLive {
internal static class OriginalMapPreview {
  const string Folder="原版地图-1.1.33404";
  internal sealed class Pack {
     internal readonly byte[] Manifest,Pharloom,Undersea;
     Pack(byte[] m,byte[] p,byte[] u){Manifest=m;Pharloom=p;Undersea=u;}
     internal static Pack Open(string original){
        var m=Pinned(Path.Combine(original,"manifest.json"),245,"B285C8964245BAB9052AC10FF121C877A16A9D49EC2F3A7D74439492CF9B3A41");
        if(m==null)return null;
        var p=Pinned(Path.Combine(original,"pharloom.png"),945398,"BB2C7A254A736EB1DF5236DF2E44793F20DC781A73CDF45BC106DCCBD8F3C3B3");
        if(!IsPng(p,2565,2292))return null;
        var u=Pinned(Path.Combine(original,"undersea.png"),198165,"D631ED4EBF04B1B2799E523E2AE52ECDDA322A3B183B025AF55E4A400B0EED3B");
        return IsPng(u,1352,1908)?new Pack(m,p,u):null;
     }
  }
  internal static bool PlainDirectory(string path){
    for(var d=new DirectoryInfo(path);d!=null;d=d.Parent){
       if(!d.Exists||(d.Attributes&(FileAttributes.Directory|FileAttributes.ReparsePoint))!=FileAttributes.Directory)return false;
    }
    return true;
  }
  internal static bool PlainFile(string path){
    return (File.GetAttributes(path)&(FileAttributes.Directory|FileAttributes.ReparsePoint|FileAttributes.Device))==0;
  }
  internal static string Digest(byte[] bytes){
    using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
  }
  static byte[] Pinned(string path,int bytes,string fingerprint){
    if(!PlainFile(path))return null;
    using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
      if(f.Length!=bytes)return null;
      var b=new byte[bytes];PngBin.ReadExact(f,b,bytes);
      return Digest(b)==fingerprint?b:null;
    }
  }
  static int Big32(byte[] b,int p){return b[p]<<24|b[p+1]<<16|b[p+2]<<8|b[p+3];}
  static bool IsPng(byte[] b,int w,int h){
    if(b==null||b.Length<24)return false;
    byte[] png={137,80,78,71,13,10,26,10,0,0,0,13,73,72,68,82};
    for(int i=0;i<png.Length;i++)if(b[i]!=png[i])return false;
    return Big32(b,16)==w&&Big32(b,20)==h;
  }
  internal static Pack Read(string home){
    try{
      string dir=Path.GetFullPath(Path.Combine(home,"..",Folder));
      if(!PlainDirectory(dir))return null;
      return Pack.Open(dir);
    }catch(IOException){return null;}catch(UnauthorizedAccessException){return null;}catch(ArgumentException){return null;}
     catch(System.Security.SecurityException){return null;}catch(NotSupportedException){return null;}
  }
  internal static bool Ready(string home){return Read(home)!=null;}
}}
