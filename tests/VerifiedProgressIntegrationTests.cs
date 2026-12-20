using System;using System.Collections.Generic;using System.IO;using System.Linq;using System.Threading;using System.Web.Script.Serialization;using SilkTrailLive;

// Full .NET Framework project integration. No real GameSample.Read(), ProcessRead, game launch or user paths.
class VerifiedProgressIntegrationTests{
 static readonly string[] Keys={"defeatedKelpPirateCrew","defeatedCoralDrillerSolo","UnlockedBaySubmersible","hasNeedolin","HasMelodyArchitect","HasMelodyConductor","tamedGiantFlea"};
 static readonly JavaScriptSerializer Json=new JavaScriptSerializer();
 static int n;
 static void C(bool pass,string msg){if(!pass){Console.WriteLine("FAIL "+msg);throw new Exception(msg);}Console.WriteLine("PASS "+msg);n++;}
 static Sample Shot(string room="Fixture_A",float time=1,long run=99,int slot=1,long native=450,bool? dead=false){
  var a=new Sample{State=4,Slot=slot,RunObject=run,Time=time,Room=room,RawRoom=room,RoomNativeIdentity=native,Ending=0,Region="TEST_REGION",X=7,Y=8,Dead=dead};
  foreach(var k in Keys)a.VerifiedProgress[k]=false;
  a.Boss["defeatedMossMother"]=false;
  a.Inventory["hasNeedleThrow"]=0;
  return a;
 }
 static void Send(Recorder r,Sample a){Thread.Sleep(16);r.Sample(a);}
 static List<Dictionary<string,object>> Events(string f){
  return Directory.GetFiles(f,"*.jsonl",SearchOption.TopDirectoryOnly)
    .SelectMany(x=>File.ReadAllLines(x)).Select(s=>Json.Deserialize<Dictionary<string,object>>(s)).ToList();
 }
 static object V(Dictionary<string,object> d,string k){object x;return d.TryGetValue(k,out x)?x:null;}
 static string S(Dictionary<string,object> d,string k){return Convert.ToString(V(d,k));}
 static IEnumerable<Dictionary<string,object>> Pick(List<Dictionary<string,object>> d,string k){
  return d.Where(e=>String.Equals(S(e,"id"),k,StringComparison.Ordinal));
 }
 static string Evidence(Dictionary<string,object> row,string k){
  var m=V(row,"evidence") as Dictionary<string,object>;return m==null?"":S(m,k);
 }
 static bool Unlocated(Dictionary<string,object> e){return !e.ContainsKey("room")&&!e.ContainsKey("region")&&!e.ContainsKey("x")&&!e.ContainsKey("y");}
 static void Main(string[] args){
  string root=Path.GetFullPath(args[0]);
  C(!Directory.Exists(root),"fixture starts empty; no existing data accessed");
  C(MilestoneCatalog.Boss.Count==22&&VerifiedProgressCatalog.Specs.Count==7&&
    VerifiedProgressCatalog.Specs.Keys.All(k=>Keys.Contains(k)&&!MilestoneCatalog.Boss.ContainsKey(k)),"legacy 22 unchanged and exact 7 nonoverlapping native keys");
  C(Keys.All(k=>!GameSample.Labels.ContainsKey(k)),"new flag bank cannot duplicate generic label/inventory milestone detection");
  string f=Path.Combine(root,"normal");
  using(var r=new Recorder(f)){
   Send(r,Shot());
   var b=Shot(time:1.3f);foreach(var k in Keys)b.VerifiedProgress[k]=true;
   b.Boss["defeatedMossMother"]=true;b.Inventory["hasNeedleThrow"]=1;Send(r,b);
   Send(r,b);
  }
  var e=Events(f);var added=e.Where(x=>Keys.Contains(S(x,"id"))).ToList();
  C(added.Count==7&&Keys.All(k=>Pick(e,k).Count()==1),"one real recorder JSONL row per verified adjacent edge; repeats suppressed");
  C(added.Count(x=>S(x,"kind")=="boss")==2&&added.Count(x=>S(x,"category")=="skill")==3
    &&added.Count(x=>S(x,"category")=="transport")==1&&added.Count(x=>S(x,"category")=="quest")==1,"two boss/three skill/one transport/one quest are typed, not synthesized");
  C(added.All(x=>S(x,"room")=="Fixture_A"&&S(x,"region")=="TEST_REGION"&&!x.ContainsKey("x")&&!x.ContainsKey("y")),"continuous same native room may be named but no fabricated coordinates");
  C(added.Select(x=>Evidence(x,"observedAtUtc")).Distinct().Count()==1&&
    added.All(x=>DateTime.Parse(S(x,"observedAfterUtc")).CompareTo(DateTime.Parse(Evidence(x,"observedAtUtc")))<=0),"one shared upper observation timestamp after the preceding sample");
  C(Pick(e,"defeatedMossMother").Count()==1&&S(Pick(e,"defeatedMossMother").Single(),"kind")=="boss","legacy boss transition still recorded once");
  C(Pick(e,"hasNeedleThrow").Count()==1&&S(Pick(e,"hasNeedleThrow").Single(),"category")=="skill","legacy acquisition still recorded through separate inventory path");

  f=Path.Combine(root,"discontinuity");
  using(var r=new Recorder(f)){
   Send(r,Shot());
   var t=Shot("Fixture_B",1.5f,native:740);t.VerifiedProgress[Keys[0]]=true;Send(r,t);
   var u=Shot("Fixture_B",1.6f,native:740,dead:null);u.VerifiedProgress[Keys[1]]=true;Send(r,u);
  }
  e=Events(f);
  C(Pick(e,Keys[0]).Count()==1&&Unlocated(Pick(e,Keys[0]).Single()),"cross-room win retained without fabricated location");
  C(Pick(e,Keys[1]).Count()==1&&Unlocated(Pick(e,Keys[1]).Single()),"ambiguous death state never provides a location");

  f=Path.Combine(root,"history-and-gaps");
  using(var r=new Recorder(f)){
   var h=Shot(time:0.1f);h.VerifiedProgress[Keys[3]]=true;Send(r,h);
   Send(r,null);Send(r,Shot(time:0.2f));
   var m=Shot(time:0.3f);m.VerifiedProgress[Keys[3]]=true;Send(r,m);
   var pause=new Sample{State=5,Slot=1,RunObject=99,Time=.4f};pause.VerifiedProgress[Keys[4]]=true;Send(r,pause);
   var wake=Shot(time:.5f);wake.VerifiedProgress[Keys[4]]=true;wake.VerifiedProgress.Remove(Keys[5]);Send(r,wake);
   var missingToTrue=Shot(time:.6f);missingToTrue.VerifiedProgress[Keys[5]]=true;
   missingToTrue.VerifiedProgress["defeatedKelpPiratecrew"]=true;Send(r,missingToTrue);
  }
  e=Events(f);
  C(!Pick(e,Keys[3]).Any(),"initial progress and same-run false/true around read-gap are never backfilled");
  C(!Pick(e,Keys[4]).Any(),"synthetic active flag during pause and wake do not count");
  C(!Pick(e,Keys[5]).Any(),"missing read followed by true is not a sampled edge");
  C(!Pick(e,"defeatedKelpPiratecrew").Any(),"case-variant unbound fields never emitted");

  f=Path.Combine(root,"identity-reset");
  using(var r=new Recorder(f)){
   Send(r,Shot());
   var b=Shot(time:1.2f);b.VerifiedProgress[Keys[6]]=true;Send(r,b);
   Send(r,Shot(time:1.3f,run:200,slot:2));
   var c=Shot(time:1.4f,run:200,slot:2);c.VerifiedProgress[Keys[6]]=true;Send(r,c);
   r.End("game-quit");
   var oldProcessNew=Shot(time:1f,run:200,slot:2);oldProcessNew.VerifiedProgress[Keys[6]]=true;Send(r,oldProcessNew);
  }
  e=Events(f);
  C(Pick(e,Keys[6]).Count()==2,"new run may observe a new edge; new process initial true stays historical");
  C(Pick(e,Keys[6]).Select(x=>S(x,"session")).Distinct().Count()==2,"new detections are scoped to different verified run segments");
  Console.WriteLine("PASS FULL .NET FRAMEWORK INTEGRATION "+n);
 }
}
