using System;using System.IO;using System.Linq;using SilkTrailLive;
class MilestoneTests{
 static int n;static void Check(bool v,string name){if(!v)throw new Exception(name);Console.WriteLine("PASS "+name);n++;}
 static Sample S(string room,bool? bench=false,bool? dead=false,int perm=0,string region="MOSS_CAVE"){return new Sample{Slot=1,State=4,Room=room,RunObject=44,Time=10,Ending=0,Region=region,Bench=bench,Dead=dead,Permadeath=perm};}
 static string[] Events(Recorder r,string kind){using(var t=new StreamReader(new FileStream(r.FileName,FileMode.Open,FileAccess.Read,FileShare.ReadWrite)))return t.ReadToEnd().Split('\n').Where(e=>e.Contains("\"kind\":\""+kind+"\"")).ToArray();}
 static void Main(string[] args){
  using(var r=new Recorder(args[0])){
    var a=S("A",true);a.Boss["defeatedBellBeast"]=true;a.Boss["defeatedMossMother"]=false;a.CorpseKnown=true;r.Sample(a);
    Check(Events(r,"boss").Length==0&&Events(r,"bench").Length==0,"legacy boss and initial sitting silent");
    Check(Events(r,"area").Length==1&&Events(r,"area")[0].Contains("first-observed-in-segment"),"area clearly observed, not lifetime-first");
    var b=S("A");b.Boss["defeatedBellBeast"]=true;b.Boss["defeatedMossMother"]=false;b.CorpseKnown=true;b.Inventory["hasDash"]=0;r.Sample(b);
    var c=S("A",true);c.Boss["defeatedBellBeast"]=true;c.Boss["defeatedMossMother"]=true;c.CorpseKnown=true;c.Inventory["hasDash"]=1;r.Sample(c);
    Check(Events(r,"boss").Length==1&&Events(r,"boss")[0].Contains("defeatedMossMother")&&Events(r,"boss")[0].Contains("\"room\":\"A\""),"fresh confirmed boss with observed room");
    Check(Events(r,"bench").Length==1,"standing to bench");
    Check(Events(r,"progress").Length==1&&Events(r,"progress")[0].Contains("\"category\":\"skill\""),"skill tag compatible with old progress");
    r.Sample(c);Check(Events(r,"boss").Length==1&&Events(r,"bench").Length==1,"stable true no duplicate");
    b.Boss["defeatedLastJudge"]=false;b.Boss["encounteredBogus"]=false;r.Sample(b);
    var e=S("B",false,false,0,"GLOOM");e.Boss["defeatedLastJudge"]=true;e.Boss["defeatedPhantom"]=true;e.Boss["encounteredBogus"]=true;r.Sample(e);
    Check(Events(r,"boss").Length==2&&!Events(r,"boss").Last().Contains("\"room\""),"revealed field, encounter and cross-room attribution excluded");
    Check(Events(r,"area").Length==2&&Events(r,"area").Last().Contains("GLOOM"),"new area in segment");
    var cave=S("A");cave.CorpseKnown=true;r.Sample(cave);
    Check(Events(r,"area").Length==2,"region revisit not new area");
    var down=S("A",false,true);down.CorpseKnown=true;r.Sample(down);r.Sample(cave);
    Check(Events(r,"death").Length==0,"nonlethal fall not death");
    r.Sample(down);var fatal=S("A",false,true);fatal.CorpseKnown=true;fatal.CorpseToken="do-not-log-marker";r.Sample(fatal);
    Check(Events(r,"death").Length==1&&Events(r,"death")[0].Contains("observed-new-corpse")&&!Events(r,"death")[0].Contains("do-not-log-marker"),"new corpse in death window, no raw token");
    r.Sample(fatal);Check(Events(r,"death").Length==1,"same confirmed death once");
    r.Sample(S("A",false,false,1));var lost=new Sample{Slot=1,State=7,RunObject=44,Permadeath=2,Ending=8,Dead=true};r.Sample(lost);r.Sample(lost);
    Check(Events(r,"death").Length==2&&Events(r,"death").Last().Contains("steel-soul")&&!Events(r,"death").Last().Contains("\"room\""),"steel death cutscene confirmed, location unknown");
    Check(Events(r,"ending").Length==1&&Events(r,"ending")[0].Contains("ending-8"),"cutscene ending separately retains type");
    r.Sample(null);r.Sample(c);Check(Events(r,"death").Length==0&&Events(r,"boss").Length==0&&Events(r,"bench").Length==0,"after gap snapshots no history invented");
  }Console.WriteLine("PASS MILESTONES "+n);
 }
}