using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using SilkTrailLive;
class LatestTrailPathTests{
 static int n;static readonly DateTime Now=new DateTime(2041,12,19,14,20,30,DateTimeKind.Utc);
 static void P(bool ok,string what){if(!ok)throw new Exception(what);Console.WriteLine("PASS "+what);n++;}
 static string F(string r,string f,string content){string p=Path.Combine(r,f);File.WriteAllText(p,content);return p;}
 static void Click(Button b){b.GetType().GetMethod("OnClick",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(b,new object[]{EventArgs.Empty});}
 [STAThread]static void Main(string[] args){
   string root=args[0],alias=args[1],foreign=args[2];
   int writes=0;string clipboard="existing clipboard";Action<string> copy=p=>{writes++;clipboard=p;};
   P(!LatestTrailPath.TryCopy(root,Now,copy)&&writes==0&&clipboard=="existing clipboard","missing folder never overwrites clipboard");
   P(!LatestTrailPath.TryCopy("",Now,copy)&&!LatestTrailPath.TryCopy("\0",Now,copy)&&writes==0,"bad root is fail closed");
   Directory.CreateDirectory(root);
   P(!LatestTrailPath.TryCopy(root,Now,copy)&&writes==0,"empty folder never overwrites clipboard");
   string older=F(root,"20411218-151345-400_slot1_000000000003.jsonl","{synthetic old}");
   string fresh=F(root,"20411219-141900-100_slot2_000000000001.jsonl","{synthetic newer}");
   File.SetLastWriteTimeUtc(older,Now.AddMinutes(30));File.SetLastWriteTimeUtc(fresh,Now.AddHours(-2));
   F(root,"20411219-141901-100_slot9_000000000003.jsonl","invalid slot");
   F(root,"20411519-141902-100_slot1_000000000012.jsonl","invalid calendar");
   F(root,"20411219-141905-100_slot1_000000000011.JSONL","uppercase extension");
   F(root,"20411219-141905-100_slot1_0000000000Aa.jsonl","noncanonical id");
   F(root,"20411219-141903-100_slot1_000000000014.jsonl.exe","wrong extension");
   F(root,"２０４１1219-141904-100_slot1_000000000015.jsonl","non-ASCII date");
   F(root,"20411219-141906-100_slot1_000000000013.jsonl","");
   F(root,"20411219-142531-100_slot1_000000000016.jsonl","future beyond tolerance");
   Directory.CreateDirectory(Path.Combine(root,"20411219-141908-100_slot1_000000000014.jsonl"));
   string nested=Path.Combine(root,"Nested");Directory.CreateDirectory(nested);
   F(nested,"20411219-141910-100_slot1_000000000019.jsonl","nested must not be accessed");
   P(LatestTrailPath.Pick(root,Now)==fresh,"UTC filename order beats newer modified time and invalid neighbors");
   P(LatestTrailPath.TryCopy(root,Now,copy)&&writes==1&&clipboard==fresh,"clipboard receives only the full eligible file path once");
   string tie=F(root,"20411219-141900-100_slot3_000000000002.jsonl","same timestamp ordinal wins");
   P(LatestTrailPath.Pick(root,Now)==tie,"deterministic ordinal tie");
   P(LatestTrailPath.Pick(root,Now.ToUniversalTime())==tie,"stable UTC order");
   // The winner is allowed even while the actual recorder or another app has the file open exclusively.
   using(var owned=new FileStream(tie,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){
      P(LatestTrailPath.Pick(root,Now)==tie,"open nonempty writer remains eligible without a content read");
   }
   P(!LatestTrailPath.CopyIfStillEligible(root,Path.Combine(foreign,"20411219-141901-100_slot1_000000000008.jsonl"),Now,copy)&&writes==1,"reject sibling/path outside fixed root");
   P(!LatestTrailPath.TryCopy(alias,Now,copy)&&writes==1,"reject reparse root even when target contains an eligible file");
   var selected=LatestTrailPath.Pick(root,Now);File.WriteAllBytes(selected,new byte[0]);
   P(!LatestTrailPath.CopyIfStillEligible(root,selected,Now,copy)&&writes==1,"zeroed before second check cannot change clipboard");
   selected=LatestTrailPath.Pick(root,Now);File.Delete(selected);
   P(!LatestTrailPath.CopyIfStillEligible(root,selected,Now,copy)&&writes==1&&clipboard==fresh,"removed before second check keeps old clipboard");
   var active=F(root,"20411219-142000-000_slot2_000000000020.jsonl","{\"schema\":1}\n{\"incomplete\":");
   P(LatestTrailPath.Pick(root,Now)==active,"partial final record does not force a different capture");
   using(var win=new RecorderWindow(args[3],ignored=>{},root,copy)){
      var w=win.Handle;var b=(Button)win.Controls.Find("copyLatestTrail",false).Single();var ordinary=win.Controls.OfType<Button>().First(x=>x.Text=="普通足迹图（手动导入）");
      P(b.Text=="复制最近足迹路径"&&writes==1&&!win.Visible,"real hidden button starts without copying");
      Click(ordinary);P(writes==1,"opening another view never copies anything");
      // Button uses actual UTC time, so test its click with the present year and an emptied fixture independent of fixed-2041 tests.
   }
   string live=Path.Combine(root,"Present");Directory.CreateDirectory(live);
   string timely=F(live,DateTime.UtcNow.AddSeconds(-1).ToString("yyyyMMdd-HHmmss-fff",CultureInfo.InvariantCulture)+"_slot1_000000000006.jsonl","synthetic");
   using(var win=new RecorderWindow(args[3],ignored=>{},live,copy)){
      var w=win.Handle;var b=(Button)win.Controls.Find("copyLatestTrail",false).Single();
      Click(b);P(writes==2&&clipboard==timely&&!win.Visible,"actual explicit hidden WinForms click copies exactly one path");
      File.Delete(timely);Click(b);P(clipboard==timely&&writes==2,"click without eligible file never clears prior clipboard contents");
   }
   F(live,DateTime.UtcNow.AddSeconds(-1).ToString("yyyyMMdd-HHmmss-fff",CultureInfo.InvariantCulture)+"_slot1_000000000006.jsonl","synthetic");
   using(var win=new RecorderWindow(args[3],ignored=>{},live,p=>{throw new IOException("synthetic clipboard busy");})){
      var w=win.Handle;Click((Button)win.Controls.Find("copyLatestTrail",false).Single());P(clipboard==timely&&writes==2,"native clipboard failure surfaces fallback without a second write");
   }
   Console.WriteLine("PASS LATEST TRAIL PATH "+n);
 }
}