using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Globalization;
using System.Web.Script.Serialization;
namespace SilkTrailLive {
sealed class Recorder:IDisposable {
 readonly string dir;readonly JavaScriptSerializer json=new JavaScriptSerializer();readonly Stopwatch watch=Stopwatch.StartNew();
 StreamWriter outFile;string segment;int n,visit,stroke;bool paused,interrupted;Sample last;
 DateTime? previousUtc,milestoneUtc;long lastMs;float? lastX,lastY;
 readonly HashSet<string> areas=new HashSet<string>(StringComparer.Ordinal),bossWritten=new HashSet<string>(StringComparer.Ordinal);
 Dictionary<string,bool> bossBefore;bool? benchBefore,deadBefore;int permBefore=-1,endingBefore=-1,endingWritten;
 bool inFall,fallWritten,corpseKnown;string corpseBefore,fallRoom;DateTime? fallUtc;
 public int Visits{get;private set;} public int Changes{get;private set;} public int MilestoneCount{get;private set;}
 public string Room{get;private set;} public string FileName{get;private set;}
 DoorTicket pendingDoor;long pendingDoorMs;bool cleanDoorSource;
 readonly VerifiedProgressBank verifiedProgress=new VerifiedProgressBank();
 void ClearDoor(){pendingDoor=null;pendingDoorMs=0;cleanDoorSource=false;}
 void WatchDoor(Sample a,long ms){
    // Only an observed game-driven physical TransitionPoint ticket can witness arrival.
    if(!cleanDoorSource||last==null||a.Slot!=last.Slot||a.RunObject!=last.RunObject||a.Dead!=false||a.Permadeath==2||
       !(a.State==2||a.State==3||a.State==6)||last.RoomNativeIdentity==0||!RoomWitness.IsName(last.RawRoom)){ClearDoor();return;}
    var d=a.PendingDoor;
    if(d==null)return; // last scene load may be held a frame longer; never manufacture a ticket.
    if(!d.Valid||d.Destination.Equals(last.RawRoom,StringComparison.OrdinalIgnoreCase)||
       (last.CompletedDoor!=null&&last.CompletedDoor.Id==d.Id)){ClearDoor();return;}
    if(pendingDoor!=null&&!pendingDoor.Matches(d)){ClearDoor();return;}
    if(pendingDoor==null){pendingDoor=d;pendingDoorMs=ms;}
 }
 string VerifiedArrival(Sample a,long ms,bool had){
    if(!had||pendingDoor==null||!cleanDoorSource||ms-pendingDoorMs>3000||
       a.Dead!=false||a.Permadeath==2||a.RoomNativeIdentity==0||last.RoomNativeIdentity==a.RoomNativeIdentity||
       !RoomWitness.IsName(a.RawRoom)||a.RawRoom.Equals(last.RawRoom,StringComparison.OrdinalIgnoreCase)||
       !a.RawRoom.Equals(pendingDoor.Destination,StringComparison.OrdinalIgnoreCase)||!pendingDoor.Matches(a.CompletedDoor))return null;
    return pendingDoor.Gate;
 }

 public Recorder(string dir){this.dir=dir;}
 void Emit(string kind,string id,string label,string room,int? count,DateTime? since,float? x,float? y,string region=null,string category=null,string confidence=null,Dictionary<string,object> evidence=null){
    if(outFile==null)return;
    var d=new Dictionary<string,object>{
       {"schema",1},{"utc",DateTime.UtcNow.ToString("o",CultureInfo.InvariantCulture)},{"elapsedMs",watch.ElapsedMilliseconds},
       {"n",++n},{"session",segment},{"run",segment},{"slot",last.Slot},{"game","1.1.33404"},{"kind",kind},{"id",id},
       {"source","external-sample"},{"visit",visit},{"stroke",stroke}
    };
    if(label!=null)d["label"]=label;if(room!=null)d["room"]=room;if(count.HasValue)d["count"]=count.Value;
    if(region!=null)d["region"]=region;if(category!=null)d["category"]=category;if(confidence!=null)d["confidence"]=confidence;
    if(x.HasValue&&y.HasValue){d["x"]=Math.Round(x.Value,2);d["y"]=Math.Round(y.Value,2);}
    if(since.HasValue)d["observedAfterUtc"]=since.Value.ToString("o",CultureInfo.InvariantCulture);
    if(evidence!=null)d["evidence"]=evidence;
    outFile.WriteLine(json.Serialize(d));
 }
 void Open(Sample a){Directory.CreateDirectory(dir);segment=Guid.NewGuid().ToString("N");n=visit=stroke=0;
   FileName=Path.Combine(dir,DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff",CultureInfo.InvariantCulture)+"_slot"+a.Slot+"_"+segment.Substring(0,12)+".jsonl");
   outFile=new StreamWriter(new FileStream(FileName,FileMode.CreateNew,FileAccess.Write,FileShare.ReadWrite),new UTF8Encoding(false));outFile.AutoFlush=true;last=a;
   Emit("session","existing-or-unknown","从当前进度开始观察",null,null,null,null,null);
 }
 void Milestone(string kind,string key,string label,string room,DateTime? since,string region,string evidence){
    Emit(kind,key,label,room,1,since,null,null,region,null,evidence);MilestoneCount++;
 }
 void Milestones(Sample a,bool sameRoom,DateTime now){
    string room=sameRoom?a.Room:null,region=room!=null?a.Region:null;
    if(milestoneUtc.HasValue) {
       if(a.Ending>=0&&endingBefore>=0){
          int mask=a.Ending&~endingBefore&~endingWritten;
          string[] tags={"第二幕普通结局","第二幕诅咒结局","第二幕缚魂结局","第三幕结局","悲恸之海结局"};
          for(int i=0;i<5;i++)if((mask&(1<<i))!=0){endingWritten|=1<<i;Milestone("ending","ending-"+(1<<i),tags[i],room,milestoneUtc,region,"observed-ending-flag");}
       }
       foreach(var kv in a.Boss){
          bool old;string name;
          if(kv.Value&&bossBefore!=null&&bossBefore.TryGetValue(kv.Key,out old)&&!old&&MilestoneCatalog.Boss.TryGetValue(kv.Key,out name)&&bossWritten.Add(kv.Key))
             Milestone("boss",kv.Key,name,room,milestoneUtc,region,"observed-victory-flag");
       }
       if(benchBefore==false&&a.Bench==true)Milestone("bench","atBench","在长椅休息",room,milestoneUtc,region,"observed-bench-state");
       if(deadBefore==false&&a.Dead==true){inFall=true;fallWritten=false;fallRoom=room;fallUtc=milestoneUtc;}
       if(a.Permadeath==2&&permBefore==1&&(!inFall||!fallWritten)){
          Milestone("death","steel-soul","钢魂阵亡",room,milestoneUtc,region,"observed-permadeath-flag");fallWritten=true;
       }else if(inFall&&!fallWritten&&a.Dead==true&&fallUtc.HasValue&&now-fallUtc.Value<TimeSpan.FromSeconds(10)&&a.CorpseKnown&&corpseKnown&&a.CorpseToken!=null&&corpseBefore!=a.CorpseToken){
          string known=(fallRoom!=null&&fallRoom==room)?room:null;
          Milestone("death","corpse-confirmed","阵亡",known,fallUtc,known!=null?region:null,"observed-new-corpse");fallWritten=true;
       }
    }
    if(a.Dead==false||a.Dead==null){inFall=false;fallRoom=null;fallUtc=null;}
    benchBefore=a.Bench;deadBefore=a.Dead;permBefore=a.Permadeath;endingBefore=a.Ending;bossBefore=a.Boss;
    corpseKnown=a.CorpseKnown;corpseBefore=a.CorpseToken;milestoneUtc=now;
 }
 public void Sample(Sample a){
    var now=DateTime.UtcNow;long ms=watch.ElapsedMilliseconds;
    if(a==null){End("read-gap");return;}
    if(a.State!=4||a.Room==null){
       verifiedProgress.Gap();
       WatchDoor(a,ms);
       if(last!=null&&a.Slot==last.Slot&&a.RunObject==last.RunObject&&ms-lastMs<3500){Milestones(a,false,now);}
       else { // Not evidence of a milestone change; next valid state is only a new baseline.
          milestoneUtc=null;benchBefore=deadBefore=null;endingBefore=permBefore=-1;bossBefore=null;inFall=false;corpseKnown=false;corpseBefore=null;
       }
       if(a.State==0||a.State==1||a.State==8){End("menu");return;}
       if(a.State==5){if(!paused){stroke++;lastX=lastY=null;paused=true;}lastMs=ms;previousUtc=now;return;}
       if(a.State==7){if(!interrupted){Emit("gap","cutscene","过场，位置暂停观察",null,null,null,null,null);interrupted=true;stroke++;}lastMs=ms;lastX=lastY=null;previousUtc=now;return;}
       if(last!=null&&!interrupted){Emit("gap","transition","此处观察中断",null,null,null,null,null);interrupted=true;}
       Room=null;lastX=lastY=null;if(last!=null&&ms-lastMs>3000)End("transition-gap");
       return;
    }
    if(last!=null&&(last.Slot!=a.Slot||last.RunObject!=a.RunObject||last.Time>a.Time+.15f||ms-lastMs>3500))End("context-change");
    bool had=last!=null,entering=!had||interrupted||last.Room!=a.Room||(last.RoomNativeIdentity!=0&&a.RoomNativeIdentity!=0&&last.RoomNativeIdentity!=a.RoomNativeIdentity),roomCertain=had&&!entering;
    if(!had)Open(a);
    if(entering){visit++;stroke++;Visits++;Room=a.Room;Emit("room",a.Room,had?null:"从此房间开始观察",a.Room,null,null,null,null,a.Region,null,null,RoomWitness.Metadata(a,VerifiedArrival(a,ms,had)));lastX=lastY=null;}
    if(a.Region!=null&&areas.Add(a.Region))Milestone("area",a.Region,null,a.Room,null,a.Region,"first-observed-in-segment");
    Milestones(a,roomCertain,now);
    verifiedProgress.Observe(a,ms,now,(id,since,room,region)=>{
       var spec=VerifiedProgressCatalog.Specs[id];
       Emit(spec.Kind,id,spec.Label,room,1,since,null,null,region,spec.Category,spec.Confidence,
          new Dictionary<string,object>{{"observedAtUtc",now.ToString("o",CultureInfo.InvariantCulture)}});
       MilestoneCount++;
    });
    if(had)foreach(var e in a.Inventory){
       int before;if(!last.Inventory.TryGetValue(e.Key,out before)){if(!(e.Key.StartsWith("tool/")&&last.ToolsFull)&&!(e.Key.StartsWith("item/")&&last.ItemsFull))continue;before=0;}if(e.Value<=before)continue;
       string label;bool known=GameSample.Labels.TryGetValue(e.Key,out label);string kind="progress",category=null;
       if(e.Key.StartsWith("tool/")){label=e.Key.Substring(5);kind="tool";}
       else if(e.Key.StartsWith("item/")){label=e.Key.Substring(5)+" · 库存净增";kind="collectable";}
       else if(e.Key.StartsWith("SavedFlea_"))label="救出跳蚤 · "+e.Key.Substring(10);
       else if(e.Key.StartsWith("Has")&&e.Key.EndsWith("Map"))label="区域地图 · "+e.Key.Substring(3,e.Key.Length-6);
       else if(!known)continue;
       if(e.Key=="geo"||e.Key=="ShellShards"){kind="currency";label+=" · 余额净增";}
       if(MilestoneCatalog.Skills.Contains(e.Key)){category="skill";MilestoneCount++;}
       Emit(kind,e.Key,label,roomCertain?a.Room:null,e.Value-before,previousUtc,null,null,roomCertain?a.Region:null,category);Changes++;
    }
    pendingDoor=null;pendingDoorMs=0;cleanDoorSource=a.Dead==false&&a.Permadeath!=2;paused=false;
    if(!a.X.HasValue&&lastX.HasValue){stroke++;lastX=lastY=null;}
    if(a.X.HasValue&&a.Y.HasValue){
       float dy=a.Y.GetValueOrDefault()-lastY.GetValueOrDefault(),dx=a.X.GetValueOrDefault()-lastX.GetValueOrDefault();
       if(!lastX.HasValue||dx*dx+dy*dy>=1){Emit("point","hero",null,a.Room,null,null,a.X,a.Y);lastX=a.X;lastY=a.Y;}
    }
    last=a;lastMs=ms;previousUtc=now;interrupted=false;Room=a.Room;if(n>=60000)End("log-rotation");
 }
 public void End(string why){
    try{if(outFile!=null)Emit("stop",why,null,null,null,null,null,null);}
    finally{
       ClearDoor();var f=outFile;outFile=null;last=null;lastX=lastY=null;Room=null;paused=interrupted=false;previousUtc=milestoneUtc=fallUtc=null;
       if(why=="game-quit"||why=="recorder-quit")verifiedProgress.Reset();
       else verifiedProgress.Gap();
       benchBefore=deadBefore=null;permBefore=endingBefore=-1;endingWritten=0;bossBefore=null;fallRoom=null;inFall=fallWritten=corpseKnown=false;corpseBefore=null;bossWritten.Clear();areas.Clear();
       if(f!=null)f.Dispose();
    }
 }
 public void Dispose(){End("recorder-quit");}
}
}