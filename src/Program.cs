using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;
namespace SilkTrailLive {
static class Program {
 internal static readonly string LogDir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SilkTrail","standalone");
 [STAThread]static int Main(string[] args){
    if(args.Length==1&&args[0]=="--observe"){
      string s;using(var p=ProcessRead.TryAttach(out s)){if(p==null){Console.WriteLine("No verified process");return 10;}
       var watch=Stopwatch.StartNew();var g=new GameSample(p);int playable=0,non=0,fail=0,visits=0,coords=0,moves=0,fields=0,tools=0,items=0;string room=null;float? x=null,y=null;
       while(p.Alive&&watch.Elapsed.TotalSeconds<70){try{var a=g.Read();if(a==null){fail++;x=null;y=null;}else if(a.Room==null){non++;x=null;y=null;}
         else {playable++;if(room!=a.Room){visits++;x=null;y=null;room=a.Room;Console.WriteLine("Observed room visit "+visits+"; XY "+a.X.HasValue);}
          if(a.X.HasValue){coords++;if(x.HasValue&&(Math.Abs(x.Value-a.X.Value)+Math.Abs(y.Value-a.Y.Value))>.01)moves++;x=a.X;y=a.Y;}else{x=null;y=null;}
          fields=Math.Max(fields,a.Inventory.Count);if(a.ToolsFull)tools++;if(a.ItemsFull)items++;}
       }catch(IOException){fail++;}catch(KeyNotFoundException){fail++;}
       if(visits>=2&&moves>=1&&playable>6)break;Thread.Sleep(330);}
       Console.WriteLine("SUMMARY playable="+playable+" menus/transitions="+non+" invalid="+fail+" visits="+visits+" coordinates="+coords+" movements="+moves+" allowedFields="+fields+" completeToolsSamples="+tools+" completeItemSamples="+items);
       return playable>0?0:11;
      }
    }
    if(args.Length==1&&args[0]=="--check"){
      string s;using(var p=ProcessRead.TryAttach(out s)){Console.WriteLine(s);if(p==null)return 10;
        try{var g=new GameSample(p);var a=g.Read();if(a==null){Console.WriteLine("No coherent sample");return 11;}
         if(a.Room==null){Console.WriteLine("Coherent non-playable state = "+a.State);return 12;}
         Console.WriteLine("Coherent playable sample; readable room stamp "+(a.RawRoom!=null)+"; dimensions "+(a.NativeWidth.HasValue&&a.NativeHeight.HasValue)+"; old snapshot not counted as arrival");return 0;
        }catch(Exception e){Console.WriteLine(e.GetType().Name+" "+e.Message);return 13;}
      }
    }
    Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new RecorderWindow());return 0;
 }
}
sealed class RecorderWindow:Form{
 Label state,desc,mapHint;Button start,hdView,cacheBuild;volatile bool cacheCancel,cacheWorking;bool closeWhenReady; readonly string home,logHome; readonly Action<string> launch,copy;
 Thread worker;volatile bool stop;bool active; Button recentView; RecentTrailRelay recentRelay;
 public RecorderWindow():this(AppDomain.CurrentDomain.BaseDirectory,null){}
 internal RecorderWindow(string baseFolder,Action<string> launchOverride):this(baseFolder,launchOverride,Program.LogDir,null){}
 internal RecorderWindow(string baseFolder,Action<string> launchOverride,string logFolder,Action<string> copyOverride){
   home=baseFolder;logHome=logFolder;copy=copyOverride??(p=>Clipboard.SetText(p));launch=launchOverride??(target=>Process.Start(CommunityMapLauncher.StartInfo(target)));
   Text="丝迹 · 丝之歌足迹手记 · v0.2.45 · 公开源码版";ClientSize=new Size(730,394);MinimumSize=new Size(733,427);StartPosition=FormStartPosition.CenterScreen;
   BackColor=Color.FromArgb(22,43,46);ForeColor=Color.FromArgb(240,237,218);Font=new Font("Microsoft YaHei UI",10);
   var heading=new Label{Text="丝迹  /  足迹手记",Font=new Font("Microsoft YaHei UI",22),AutoSize=true,Location=new Point(26,23),ForeColor=Color.FromArgb(246,219,178)};
   state=new Label{Text="未开始。按下「开始记录」后才检查游戏。",Location=new Point(31,87),AutoSize=true};
   desc=new Label{Text="只读观察本机 1.1.33404 游戏进程，不改游戏或存档。\r\n首次读取只作基线；漏采的路段或拾取不会补造。",Location=new Point(31,133),AutoSize=true};
   start=new Button{Text="开始记录",Bounds=new Rectangle(30,229,127,42)};
   recentView=new Button{Name="openLatestTrail",Text="打开最近足迹",AccessibleName="打开最近足迹",Bounds=new Rectangle(30,182,182,37)};
   var view=new Button{Name="manualViewer",Text="普通足迹图（手动导入）",Bounds=new Rectangle(385,229,174,42)};
   hdView=new Button{Name="communityHd",Text="打开地图与足迹",Bounds=new Rectangle(174,229,192,42)};
   var logs=new Button{Text="打开日志目录",Bounds=new Rectangle(576,229,135,42)};
   var copyHd=new Button{Text="复制高清原图路径",Bounds=new Rectangle(30,332,169,33)};
   var logFolderPath=new Button{Name="copyTrailFolder",Text="复制足迹文件夹",Bounds=new Rectangle(30,285,148,33)};
   var copyTrail=new Button{Name="copyLatestTrail",Text="复制最近足迹路径",Bounds=new Rectangle(190,285,164,33)};
   cacheBuild=new Button{Name="buildFastCache",Text="生成轻量底图",Bounds=new Rectangle(366,285,148,33)};
   var cachePath=new Button{Name="copyFastCache",Text="复制轻量图目录",Bounds=new Rectangle(526,285,152,33)};
   mapHint=new Label{Name="mapHint",Location=new Point(217,327),Width=487,Height=55,Text="地图页点「选择足迹」查看房内轨迹、时间线和里程碑。此源码版不含实际底图和房间坐标库。"};
   foreach(var b in new []{start,view,hdView,recentView,logs,copyHd,copyTrail,cacheBuild,cachePath,logFolderPath}){b.FlatStyle=FlatStyle.Flat;b.BackColor=Color.FromArgb(42,73,72);}
   hdView.BackColor=Color.FromArgb(71,105,89);hdView.Font=new Font(Font,FontStyle.Bold);
   start.Click+=(o,e)=>{if(active){stop=true;start.Enabled=false;state.Text="正在停止…";return;} Begin();};
   view.Click+=(o,e)=>Open(Path.Combine(home,"打开足迹图.html"));
   hdView.Click+=(o,e)=>OpenCommunityMap();
   recentView.BackColor=Color.FromArgb(71,105,89);recentView.Font=new Font(Font,FontStyle.Bold);
   recentView.Click+=(o,e)=>OpenRecentTrail();
   copyHd.Click+=(o,e)=>{string p=CommunityMapLauncher.KnownMap(home);if(!File.Exists(p)){mapHint.Text="未找到相邻的原图。可在网页手动选择本机 PNG。";return;}try{copy(p);mapHint.Text="路径已复制。去网页打开 PNG 选择框，把路径粘贴到文件名。";}catch{mapHint.Text="暂时无法写入剪贴板。请使用网页的 PNG 选择框。";}};
   copyTrail.Click+=(o,e)=>CopyLatestTrail();
   logFolderPath.Click+=(o,e)=>CopyTrailFolder();
   cacheBuild.Click+=(o,e)=>PrepareFastCache();
   cachePath.Click+=(o,e)=>{var cache=CommunityMapLauncher.CacheHome(home);if(cache==null){mapHint.Text="请先生成轻量图。未改变剪贴板。";return;}try{copy(CommunityTileCache.At(cache));mapHint.Text="已复制轻量图目录。去网页点「选择高清缓存并校验」，选这个文件夹。";}catch{mapHint.Text="无法写入剪贴板，请手动选择轻量图缓存目录。";}};
   logs.Click+=(o,e)=>{if(Directory.Exists(logHome))Open(logHome);else MessageBox.Show("尚未生成可验证的日志。");};
   Controls.AddRange(new Control[]{heading,state,desc,recentView,start,view,hdView,logs,copyHd,copyTrail,cacheBuild,cachePath,logFolderPath,mapHint});FormClosing+=(o,e)=>{if(recentRelay!=null)recentRelay.Dispose();stop=true;cacheCancel=true;if(cacheWorking){e.Cancel=true;closeWhenReady=true;mapHint.Text="正在安全取消准备…";}};
 }
 void Open(string path){try{launch(path);}catch{MessageBox.Show("没有找到该文件或目录。");}}
 void CopyTrailFolder(){
   try{
      if(LatestTrailPath.CopyFolder(logHome,copy))mapHint.Text="足迹文件夹路径已复制。可粘贴到网页目录选择框的地址栏。";
      else mapHint.Text="足迹文件夹尚未创建或不可用。没有改变剪贴板。";
   }catch{mapHint.Text="暂时无法复制文件夹路径，请在网页手动选择。";}
 }
 void CopyLatestTrail(){
   try{if(LatestTrailPath.TryCopy(logHome,DateTime.UtcNow,copy))mapHint.Text="已复制最近足迹的路径。到高清图的日志选择框，在文件名栏粘贴。";
     else mapHint.Text="还没有可选的足迹，或日志目录目前不可读。没有改变剪贴板。";
   }catch{mapHint.Text="暂时无法写入剪贴板。请使用「打开日志目录」选择。";}
 }
 void PrepareFastCache(){
   if(CommunityMapLauncher.CacheHome(home)!=null){mapHint.Text="已找到可用的轻量图，无需重新生成；可复制缓存目录到网页校验。";return;}
   cacheBuild.Enabled=false;cacheCancel=false;cacheWorking=true;mapHint.Text="正在本机生成轻量图。原图和已导入的日志保持不变…";
   ThreadPool.QueueUserWorkItem(_=>{
      string msg;
      try{
        CommunityTileCache.Build(home,n=>FastStatus("正在准备本地轻量图 "+n+"%…",false),()=>cacheCancel);
        msg="轻量图已就绪。在新版网页点「选择高清缓存并校验」；已导入的日志不用重选。";
      }catch(OperationCanceledException){msg="已取消；未覆盖原图或已有缓存。";}
       catch(Exception e){msg="未生成轻量图："+e.Message;}
      cacheWorking=false;FastStatus(msg,true);
   });
 }
 void FastStatus(string msg,bool finished){
    if(IsDisposed||!IsHandleCreated)return;
    try{BeginInvoke(new Action(()=>{mapHint.Text=msg;if(finished){cacheBuild.Enabled=true;if(closeWhenReady)Close();}}));}catch(InvalidOperationException){}
 }

 void OpenRecentTrail(){
   recentView.Enabled=false;mapHint.Text="正在本机查找一份最近的足迹…";
   ThreadPool.QueueUserWorkItem(_=>{
      string answer=null,url=null;byte[] data=null;RecentTrailRelay transfer=null;
      try{
         var utc=DateTime.UtcNow;var picked=LatestTrailPath.Pick(logHome,utc);
         if(picked==null)answer="还没有可打开的最近足迹。点「打开地图与足迹」可以手动选择 JSONL。";
         else {
            data=LatestTrailPath.ReadSelected(logHome,picked,utc);
            if(data==null)answer="最近足迹暂时打不开（文件忙、损坏或超过 50 MiB）。请稍等重试，或进入地图手动选择。";
            else {
               var prep=CommunityMapLauncher.PrepareRecent(home);answer=prep.Message;
               if(prep.Url!=null){transfer=new RecentTrailRelay(data);data=null;url=prep.Url+transfer.Fragment;}
            }
         }
      }catch{answer="无法打开最近足迹。请点「打开地图与足迹」手动选择。";}
      finally{if(data!=null)Array.Clear(data,0,data.Length);}
      if(IsDisposed||!IsHandleCreated){if(transfer!=null)transfer.Dispose();return;}
      try{BeginInvoke(new Action(()=>{
         if(IsDisposed){if(transfer!=null)transfer.Dispose();return;}
         recentView.Enabled=true;mapHint.Text=answer;
         if(url==null){if(transfer!=null)transfer.Dispose();return;}
         if(recentRelay!=null)recentRelay.Dispose();recentRelay=transfer;
         try{launch(url);}catch{
            recentRelay.Dispose();recentRelay=null;
            mapHint.Text="浏览器没能打开最近足迹。请点「打开地图与足迹」手动导入。";
         }
      }));}catch(InvalidOperationException){if(transfer!=null)transfer.Dispose();}
   });
 }
 void OpenCommunityMap(){
   hdView.Enabled=false;mapHint.Text="正在打开路线图和高清底图…";
   ThreadPool.QueueUserWorkItem(_=>{CommunityMapPlan p;try{p=CommunityMapLauncher.Prepare(home);}catch{p=new CommunityMapPlan(null,"无法打开高清图，请检查解压目录。",false);}
      if(IsDisposed||!IsHandleCreated)return;try{BeginInvoke(new Action(()=>{hdView.Enabled=true;mapHint.Text=p.Message;if(p.Url!=null)Open(p.Url);}));}catch(InvalidOperationException){}
   });
 }
 void Set(string msg,bool finished){if(IsDisposed||!IsHandleCreated)return;try{BeginInvoke(new Action(()=>{state.Text=msg;if(finished){active=false;start.Text="开始记录";start.Enabled=true;}}));}catch(InvalidOperationException){}}
 void Begin(){stop=false;active=true;start.Text="停止";worker=new Thread(Record);worker.IsBackground=true;worker.Start();}
 void Record(){
    ProcessRead p=null;GameSample g=null;int fails=0;var r=new Recorder(Program.LogDir);string stopMsg="已停止，保留已记录路线。";string lastStatus=null;
    try{
       while(!stop){
          string s;
          if(p!=null&&!p.Alive){r.End("game-quit");p.Dispose();p=null;g=null;fails=0;}
          if(p==null){p=ProcessRead.TryAttach(out s);if(p!=null)g=new GameSample(p);}
          else {
            Sample a=null;try{a=g.Read();fails=0;}catch(IOException){if(++fails>=8){g=new GameSample(p);fails=0;}}catch(KeyNotFoundException){g=new GameSample(p);}
            r.Sample(a);
            if(a==null)s="等待可验证的游戏数据，未记入本次采样";
            else if(a.Room==null)s="已核验连接，等待进入可玩的房间";
            else s="录制中 · "+a.Room+" · "+r.Visits+" 次进房 / "+r.Changes+" 项变化 / "+r.MilestoneCount+" 个里程碑"+(a.X.HasValue?"":" · 暂无坐标");
          }
          if(s!=lastStatus){lastStatus=s;Set(s,false);}
          Thread.Sleep(p==null?1200:330);
       }
    }catch(Exception e){stopMsg="记录已停止："+e.GetType().Name+"（保留已写日志）";}
    finally{try{r.Dispose();}catch{stopMsg="写入中断，请检查日志目录剩余空间。";}if(p!=null)p.Dispose();Set(stopMsg,true);}
 }
}
}