using System;using System.IO;using System.Linq;using System.Reflection;using System.Windows.Forms;using SilkTrailLive;
class TrailFolderTests{
 static int n;
 static void C(bool v,string s){if(!v)throw new Exception(s);Console.WriteLine("PASS "+s);n++;}
 static void Click(Button b){b.GetType().GetMethod("OnClick",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(b,new object[]{EventArgs.Empty});}
 [STAThread]static void Main(string[] a){
  string home=a[0], temp=a[1];Directory.CreateDirectory(temp);
  string empty=Path.Combine(temp,"logfolder"),bad=Path.Combine(temp,"not-a-dir");
  File.WriteAllText(bad,"synthetic");
  string clipboard="existing clipboard";int copied=0,opened=0;Action<string> write=p=>{copied++;clipboard=p;};
  C(!LatestTrailPath.CopyFolder(null,write)&&!LatestTrailPath.CopyFolder("\0",write)&&!LatestTrailPath.CopyFolder(bad,write),"reject malformed and file paths without copying");
  C(!LatestTrailPath.CopyFolder(empty,write)&&copied==0&&clipboard=="existing clipboard"&&!Directory.Exists(empty),"missing recorder folder never created or copied");
  Directory.CreateDirectory(empty);
  C(!LatestTrailPath.CopyFolder(empty,null)&&copied==0,"no callback means no action");
  C(LatestTrailPath.CopyFolder(empty+Path.DirectorySeparatorChar,write)&&clipboard==empty&&copied==1,"empty folder copies normalized specific directory, no contents");
  C(Directory.GetFileSystemEntries(empty).Length==0,"never mutates folder entries");
  string raw=Path.Combine(empty,"20261219-181305-123_slot2_000000000001.jsonl");
  using(var lockFile=new FileStream(raw,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
    lockFile.WriteByte(33);
    C(LatestTrailPath.CopyFolder(empty,write)&&clipboard==empty&&copied==2,"locked record does not prevent folder metadata copy");
  }
  using(var win=new RecorderWindow(home,s=>opened++,empty,write)){
    var handle=win.Handle;var folder=(Button)win.Controls.Find("copyTrailFolder",false).Single();
    var view=win.Controls.OfType<Button>().Single(x=>x.Text=="普通足迹图（手动导入）");
    C(!win.Visible&&folder.Text=="复制足迹文件夹"&&win.Text.Contains("v0.2.45 · 公开源码版")&&((Label)win.Controls.Find("mapHint",false).Single()).Text.Contains("「选择足迹」")&&copied==2&&opened==0,"hidden startup, no clipboard or browser call");
    Click(view);C(opened==1&&copied==2,"other viewer action does not copy");
    Click(folder);C(clipboard==empty&&copied==3&&opened==1,"only explicit folder button copies, and does not open another app");
  }
  using(var f=new RecorderWindow(home,s=>opened++,Path.Combine(temp,"absent"),write)){
    var handle=f.Handle;Click((Button)f.Controls.Find("copyTrailFolder",false).Single());
    C(copied==3&&clipboard==empty&&opened==1&&((Label)f.Controls.Find("mapHint",false).Single()).Text.Contains("没有改变剪贴板"),"missing folder click reports exact failure without clearing clipboard");
  }
  using(var f=new RecorderWindow(home,s=>opened++,empty,s=>{throw new IOException("synthetic clipboard busy");})){
    var handle=f.Handle;Click((Button)f.Controls.Find("copyTrailFolder",false).Single());
    C(copied==3&&opened==1&&((Label)f.Controls.Find("mapHint",false).Single()).Text.Contains("手动选择"),"clipboard failure is bounded to the explicit action");
  }
  Console.WriteLine("PASS TRAIL FOLDER "+n);
 }
}
