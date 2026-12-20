using System;
using System.IO;
using System.Text;
namespace SilkTrailLive {
 internal static class NativePoiIconPack {
    internal const string Token="<script type=\"application/json\" id=\"nativePoiIconAsset\">null</script>";
    internal const string AssetFolder="LocalGamePoiIcons";
    static readonly string[][] Approved={
              new[]{"mask-shard","791212777dfe5b0c73315264c708042040a7644b8611f994e53179693ce76444","4494","40","48"},
       new[]{"rosary-bead","686774a6c94ca6a237b424ae32f888a131c08fd61580854c9c34cce1406a3979","1514","27","27"},
       new[]{"shell-shard","7b635e6dd130c52ff45f4fb9f63b422fc35a377d5887bee475191b3a3e2c71b4","1763","36","33"},
       new[]{"bench","e3e9617dabc2469a7b7b97a533cb198414e766697dbbb88ff94243a68686ad66","4212","46","48"},
       new[]{"flea-category","1d59acce09810b4fe7303cf8dd1acb8d5a9397d4466ae9c40c6105620f93b4bd","4628","47","48"},
       new[]{"silk-spool","d8eea9096a356c08f9a992ca5d53b2b347a5292d9c1b006076e047336234877d","4475","47","48"},
       new[]{"craftmetal","0ffa2cf479326fa7b0586cd1a9d27d6e8678b7b02c8402a2419dbf9c7d43e8f5","5812","45","48"},
       new[]{"tool-sting-shard","8c1da1755d72e5f2ac6b00cc2bc54931ed64f0f9b634f8e809ebad24c562c707","3531","48","48"},
       new[]{"boss-bell-beast","d9b4502328e055591d2b13a79e5377c26e1769356be94fc5b9333f862772bba2","4071","48","48"},
       new[]{"boss-moss-mother","85979f013a2e494eeca5b2ad9d17a1deedfc8e16181e2af175e2f5eb8594ae24","4534","47","48"}
    };
    internal static string Embed(string home,string template,out bool any){
       any=false;
       if(template==null)return template;
       int at=template.IndexOf(Token,StringComparison.Ordinal);
       if(at<0||at!=template.LastIndexOf(Token,StringComparison.Ordinal))return template;
       try{
          string directory=Path.Combine(home,AssetFolder);
          if(!OriginalMapPreview.PlainDirectory(directory))return template;
          int count=0,used=0;
          var pack=new StringBuilder("{\"schema\":\"silktrail-private-icons-v1\",\"png\":{");
          foreach(var spec in Approved){
            string file=Path.Combine(directory,spec[0]+".png");
            try{
              if(!OriginalMapPreview.PlainFile(file))continue;
              int n=int.Parse(spec[2],System.Globalization.CultureInfo.InvariantCulture);
              if(n<24||n>32768||used+n>192*1024)continue;
              var b=new byte[n];
              using(var s=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read)){
                 if(s.Length!=n)continue;
                 PngBin.ReadExact(s,b,b.Length);
              }
              if(!String.Equals(OriginalMapPreview.Digest(b),spec[1],StringComparison.OrdinalIgnoreCase))continue;
              int w=(b[16]<<24)|(b[17]<<16)|(b[18]<<8)|b[19],h=(b[20]<<24)|(b[21]<<16)|(b[22]<<8)|b[23];
              if(b[0]!=137||b[1]!=80||b[2]!=78||b[3]!=71||b[4]!=13||b[5]!=10||b[6]!=26||b[7]!=10||w!=int.Parse(spec[3])||h!=int.Parse(spec[4]))continue;
              if(count++>0)pack.Append(',');
              pack.Append('"').Append(spec[0]).Append("\":\"").Append(Convert.ToBase64String(b)).Append('"');
              used+=n;
            }catch(IOException){}catch(UnauthorizedAccessException){}catch(System.Security.SecurityException){}
          }
          if(count==0)return template;
          pack.Append("}}");any=true;
          return template.Substring(0,at)+Token.Replace(">null<",">"+pack.ToString()+"<")+template.Substring(at+Token.Length);
       }catch(IOException){return template;}catch(UnauthorizedAccessException){return template;}catch(System.Security.SecurityException){return template;}
    }
 }
}
