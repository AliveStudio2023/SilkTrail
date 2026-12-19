using System;
using System.Globalization;
using System.IO;
using System.Security;
using System.Text.RegularExpressions;
namespace SilkTrailLive {
 internal static class LatestTrailPath {
    static readonly Regex Canonical=new Regex(@"^(?<time>[0-9]{8}-[0-9]{6}-[0-9]{3})_slot[1-4]_[0-9a-f]{12}\.jsonl$",RegexOptions.CultureInvariant);
    static bool DirectoryOk(string path) {
       try{
        var cur=new DirectoryInfo(path);
        if(!cur.Exists)return false;
        for(var p=cur;p!=null;p=p.Parent){
           if((p.Attributes&(FileAttributes.Directory|FileAttributes.ReparsePoint))!=FileAttributes.Directory)return false;
        }
        return true;
       }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}catch(SecurityException){return false;}
    }
    static bool Candidate(string path,string root,DateTime now,out DateTime stamp) {
       stamp=DateTime.MinValue;
       try{
        var full=Path.GetFullPath(path);
        if(!string.Equals(Path.GetDirectoryName(full),root,StringComparison.OrdinalIgnoreCase))return false;
        var name=Path.GetFileName(full);
        var match=Canonical.Match(name);
        if(!match.Success||!DateTime.TryParseExact(match.Groups["time"].Value,"yyyyMMdd-HHmmss-fff",CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal|DateTimeStyles.AdjustToUniversal,out stamp)||stamp>now.AddMinutes(5))return false;
        var info=new FileInfo(full); info.Refresh();
        if(!info.Exists||(info.Attributes&(FileAttributes.Directory|FileAttributes.ReparsePoint|FileAttributes.Device))!=0)return false;
        return info.Length>0;
       }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}catch(SecurityException){return false;}
    }
    static string Root(string directory) {
       if(String.IsNullOrWhiteSpace(directory))return null;
       try {
          var f=Path.GetFullPath(directory);
          var root=f.TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
          return root.Length<Path.GetPathRoot(f).Length?null:root;
       }catch(ArgumentException){return null;}catch(NotSupportedException){return null;}catch(IOException){return null;}catch(SecurityException){return null;}
    }
    internal static string Pick(string directory,DateTime now) {
       string root=Root(directory);if(root==null||!DirectoryOk(root))return null;
       string selected=null;DateTime best=DateTime.MinValue;
       try{
        foreach(var file in Directory.EnumerateFiles(root,"*.jsonl",SearchOption.TopDirectoryOnly)){
          DateTime stamp;
          if(!Candidate(file,root,now,out stamp))continue;
          if(selected==null||stamp>best||(stamp==best&&StringComparer.Ordinal.Compare(file,selected)>0)){selected=file;best=stamp;}
        }
       }catch(IOException){return null;}catch(UnauthorizedAccessException){return null;}catch(SecurityException){return null;}
       return selected;
    }
    internal static bool CopyIfStillEligible(string directory,string selected,DateTime now,Action<string> copy) {
       string root=Root(directory);DateTime stamp;
       if(root==null||selected==null||copy==null||!DirectoryOk(root)||!Candidate(selected,root,now,out stamp))return false;
       copy(Path.GetFullPath(selected));return true;
    }
    internal static bool TryCopy(string directory,DateTime now,Action<string> copy){
       return copy!=null&&CopyIfStillEligible(directory,Pick(directory,now),now,copy);
    }
 }
}