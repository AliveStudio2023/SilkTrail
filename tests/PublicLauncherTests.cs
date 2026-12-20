using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using SilkTrailLive;
class PublicLauncherTests {
  static void Assert(bool pass,string msg){if(!pass)throw new Exception(msg);Console.WriteLine("PASS "+msg);}
  static void Click(Button b){typeof(Button).GetMethod("OnClick",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(b,new object[]{EventArgs.Empty});}
  [STAThread] static void Main(string[] argv){
    string home=Path.GetFullPath(argv[0]),tmp=Path.GetFullPath(argv[1]);Directory.CreateDirectory(tmp);
    var clone=Path.Combine(tmp,"empty-public-app");Directory.CreateDirectory(clone);
    foreach(string n in new[]{"CommunityHD.html","CommunityHD-Calibrate.html","打开足迹图.html"})File.Copy(Path.Combine(home,n),Path.Combine(clone,n));
    string url=null;bool copied=false;
    using(var window=new RecorderWindow(clone,x=>url=x,Path.Combine(tmp,"synthetic-not-present"),x=>copied=true)){
      var handle=window.Handle;
      Click((Button)window.Controls.Find("communityHd",false)[0]);
      var watch=Stopwatch.StartNew();while(url==null&&watch.ElapsedMilliseconds<5000){Application.DoEvents();Thread.Sleep(10);}
      Assert(url!=null&&new Uri(url).IsFile&&!copied,"public entry point opens local file with no game, map assets, clipboard or automatic file reads");
      string path=new Uri(url).LocalPath;
      var s=File.ReadAllText(path);
      Assert(s.Contains("silktrail-calibration-tool\" content=\"available\"")&&s.Contains("v0.2.45 公开源码版"),"public latest viewer and companion resolved");
      Assert(s.Contains("nativeOriginalAsset\">null</script>")&&s.Contains("nativeHdOverviewAsset\">null</script>")&&s.Contains("nativePoiIconAsset\">null</script>"),"asset-free callback keeps proprietary payload slots absent");
    }
  }
}
