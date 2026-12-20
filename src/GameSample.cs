using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
namespace SilkTrailLive {
internal sealed class Sample {
 public int Slot,State,Ending;public long RoomNativeIdentity;public float? NativeWidth,NativeHeight;public string RawRoom;public DoorTicket PendingDoor,CompletedDoor;public bool ItemsFull,ToolsFull;public long RunObject;public float Time;public string Room;public float? X,Y;public string Region;public bool? Bench,Dead;public int Permadeath=-1;public bool CorpseKnown;public string CorpseToken;
 public readonly Dictionary<string,bool> Boss=new Dictionary<string,bool>();
 public readonly Dictionary<string,bool> VerifiedProgress=new Dictionary<string,bool>(StringComparer.Ordinal);
 public readonly Dictionary<string,int> Inventory=new Dictionary<string,int>();
}
internal sealed class GameSample {
 readonly ProcessRead p;long image,manager,player,cams,camera,heroClass,stateClass,sceneClass;
 Dictionary<string,int> gm,pd,cam,target,hero,heroState,sm;
 readonly Dictionary<string,int> BossFields=new Dictionary<string,int>();
 long loadClass,doorClass;int loadInfoOffset;Dictionary<string,int> doorFields;readonly PositionWitness positionWitness=new PositionWitness();
 int retryCamera;static readonly Regex InventoryId=new Regex(@"^[A-Za-z0-9][A-Za-z0-9 _./'-]{0,63}$",RegexOptions.CultureInvariant);
 static readonly Regex RoomId=new Regex(@"^[A-Za-z][A-Za-z0-9 _'./-]{0,63}$",RegexOptions.CultureInvariant);
 internal static readonly Dictionary<string,string> Labels=new Dictionary<string,string>{
 {"hasNeedleThrow","丝之矛"},{"hasThreadSphere","灵丝风暴"},{"hasParry","十字绣"},{"hasSilkCharge","丝刃冲刺"},{"hasSilkBomb","符文之怒"},{"hasSilkBossNeedle","苍白之爪"},{"hasDash","冲刺"},{"hasWalljump","蹬墙跳"},{"hasDoubleJump","二段跳"},{"hasHarpoonDash","飞针抓握"},{"hasChargeSlash","蓄力斩"},{"hasSuperJump","超级跳"},{"hasBrolly","漂浮能力"},{"geo","念珠"},{"ShellShards","碎片"},{"heartPieces","面具碎片"},{"maxHealthBase","生命上限"},{"silkSpoolParts","丝轴碎片"},{"silkMax","丝量上限"},{"ToolPouchUpgrades","工具袋升级"},{"ToolKitUpgrades","工具包升级"}
 };
 static readonly HashSet<string> Counters=new HashSet<string>(new string[]{"geo","ShellShards","heartPieces","maxHealthBase","silkSpoolParts","silkMax","ToolPouchUpgrades","ToolKitUpgrades"});
 static bool Valid(int n,int max){return n>=0&&n<=max;}
 static bool On(string s){return s!=null&&RoomId.IsMatch(s)&&!s.StartsWith("Menu_",StringComparison.Ordinal)&&!s.StartsWith("Cinematic",StringComparison.OrdinalIgnoreCase)&&s!="Quit_To_Menu"&&s!="PermaDeath"&&s!="Opening_Sequence";}
 public GameSample(ProcessRead p){this.p=p;}
 long Image(){long l=p.Ptr(p.AssemblyList);for(int i=0;l!=0&&i<300;i++,l=p.Ptr(l+8)){long a=p.Ptr(l);if(a!=0&&p.MetaName(p.Ptr(a+0x10))=="Assembly-CSharp")return p.Ptr(a+0x60);}throw new IOException("未加载游戏程序集");}
 void Discover(){
   image=Image();long table=p.Ptr(image+0x4f0);int size=p.Int(image+0x4e8);
   if(table==0||size<1||size>60000)throw new IOException("Mono 类索引尚未就绪");
   var bt=p.Bytes(table,size*8);var seen=new HashSet<long>();int budget=0;
   for(int i=0;i<size && !(manager!=0&&player!=0&&cams!=0&&camera!=0&&heroClass!=0&&stateClass!=0&&sceneClass!=0);i++){
     long c=BitConverter.ToInt64(bt,i*8);
     while(c!=0&&seen.Add(c)&&++budget<=75000){
      if(p.Ptr(c+0x40)==image){string name=p.MetaName(p.Ptr(c+0x48));
       if(name=="GameManager")manager=c;else if(name=="PlayerData")player=c;else if(name=="GameCameras")cams=c;else if(name=="CameraTarget")camera=c;else if(name=="HeroController")heroClass=c;else if(name=="HeroControllerStates")stateClass=c;else if(name=="CustomSceneManager")sceneClass=c;}
      c=p.Ptr(c+0x108);
     }
   }
   if(manager==0||player==0)throw new IOException("游戏对象尚未就绪");
   gm=Fields(manager,t=>t=="_instance"||t=="playerData"||t=="profileID"||t=="sceneName"||t=="hasFinishedEnteringScene"||t=="<GameState>k__BackingField"||t=="<IsInSceneTransition>k__BackingField"||t=="gameCams"||t=="sceneWidth"||t=="sceneHeight"||t=="timeInScene"||t=="<hero_ctrl>k__BackingField"||t=="<sm>k__BackingField"||t=="rawSceneName"||t=="sceneLoad"||t=="<LastSceneLoad>k__BackingField"||t=="entryGateName");
   pd=Fields(player,t=>t=="Tools"||t=="Collectables"||t=="profileID"||t=="playTime"||t=="CompletedEndings"||t=="atBench"||t=="HeroCorpseMarkerGuid"||t=="permadeathMode"||MilestoneCatalog.Boss.ContainsKey(t)||VerifiedProgressCatalog.Specs.ContainsKey(t)||Labels.ContainsKey(t)||t.StartsWith("SavedFlea_")||(t.StartsWith("Has")&&t.EndsWith("Map")));
   BossFields.Clear();foreach(var kv in pd)if(MilestoneCatalog.Boss.ContainsKey(kv.Key))BossFields[kv.Key]=kv.Value;
   if(heroClass!=0&&stateClass!=0)try{hero=Fields(heroClass,t=>t=="cState");heroState=Fields(stateClass,t=>t=="dead");}catch(IOException){hero=null;heroState=null;}
   if(sceneClass!=0)try{sm=Fields(sceneClass,t=>t=="mapZone");}catch(IOException){sm=null;}
   if(cams!=0&&camera!=0)try{cam=Fields(cams,t=>t=="cameraTarget");target=Fields(camera,t=>t=="heroPrevPosition");}catch(IOException){cam=null;target=null;}
 }
 Dictionary<string,int> Fields(long c,Func<string,bool> use){
   var d=new Dictionary<string,int>();int size=p.Int(c+0x100);long head=p.Ptr(c+0x98);
   if(head==0||size<=0||size>10000)throw new IOException("无法确认字段表");
   for(int i=0;i<size;i++){long a=head+0x20*i;string name=p.MetaName(p.Ptr(a+8));if(!use(name))continue; int off=p.Int(a+0x18);if(off>=0&&off<=0x20000)d[name]=off;}
   return d;
 }
 long Instance(){int n=p.Int(manager+0x5c);if(!Valid(n,16384))throw new IOException("invalid vtable");
   long i=p.Ptr(manager+0xd0),v=p.Ptr(i+8),s=p.Ptr(v+0x48+n*8L);return p.Ptr(s+gm["_instance"]);}
 bool IsClass(long obj,long cls){return obj!=0&&p.Ptr(p.Ptr(obj))==cls;}
 bool Gameplay(long m){return p.Int(m+gm["<GameState>k__BackingField"])==4&&p.Bool(m+gm["hasFinishedEnteringScene"])&&!p.Bool(m+gm["<IsInSceneTransition>k__BackingField"]);}
 void ReadInventory(long owner,Sample a,string field,bool tool){
   try{
     int off;if(!pd.TryGetValue(field,out off))return;
     long obj=p.Ptr(owner+off), map=p.Ptr(obj+0x18), entries=p.Ptr(map+0x18);
     int version=p.Int(map+0x4c);
     if(map==0||entries==0)return;
     int len=p.Int(entries+0x18);if(len<0||len>244)return;
     int stride=tool?0x18:0x20;
     var data=new Dictionary<string,int>();var entriesRaw=len==0?new byte[0]:p.Bytes(entries+0x20,len*stride);
     for(int i=0;i<len;i++){
       int j=i*stride;
       if(BitConverter.ToInt32(entriesRaw,j)<0)continue;
       long key=BitConverter.ToInt64(entriesRaw,j+8);if(key==0)continue;
       string k=p.ManagedString(key,64);
       if(k==null||!InventoryId.IsMatch(k))return;
       int n=tool?entriesRaw[j+16]:BitConverter.ToInt32(entriesRaw,j+16);
       if(!(tool?Valid(n,1):Valid(n,1000000)))return;
       data[(tool?"tool/":"item/")+k]=n;
     }
     if(p.Ptr(map+0x18)!=entries||p.Int(map+0x4c)!=version||p.Ptr(obj+0x18)!=map||p.Ptr(owner+off)!=obj)return;
     foreach(var kv in data)a.Inventory[kv.Key]=kv.Value;
     if(tool)a.ToolsFull=true;else a.ItemsFull=true;
  }catch(IOException){}
 }
 int Ending(long d){
    int off;if(pd.TryGetValue("CompletedEndings",out off)){int e=p.Int(d+off);if(Valid(e,31))return e;}return -1;
 }
 void ReadMilestones(long m,long d,Sample a,bool ready){
    foreach(var kv in BossFields)try{a.Boss[kv.Key]=p.Bool(d+kv.Value);}catch(IOException){}
    // The existing attachment already pins the runtime; nonplay and ill-formed values are absent.
    if(ready)foreach(string id in VerifiedProgressCatalog.Specs.Keys)try{
       int field;if(!pd.TryGetValue(id,out field))continue;
       byte[] bit=p.Bytes(d+field,1);
       if(bit.Length==1&&bit[0]<=1)a.VerifiedProgress[id]=bit[0]==1;
    }catch(IOException){}
    int off;if(pd.TryGetValue("permadeathMode",out off))try{int v=p.Int(d+off);if(Valid(v,2))a.Permadeath=v;}catch(IOException){}
    if(ready&&pd.TryGetValue("atBench",out off))try{a.Bench=p.Bool(d+off);}catch(IOException){}
    if(hero!=null&&heroState!=null)try{
      long h=p.Ptr(m+gm["<hero_ctrl>k__BackingField"]);
      if(IsClass(h,heroClass)){long st=p.Ptr(h+hero["cState"]);
        if(IsClass(st,stateClass)){
           bool v=p.Bool(st+heroState["dead"]);
           if(p.Ptr(m+gm["<hero_ctrl>k__BackingField"])==h&&p.Ptr(h+hero["cState"])==st)a.Dead=v;
        }
      }
    }catch(IOException){}catch(KeyNotFoundException){}
    if(pd.TryGetValue("HeroCorpseMarkerGuid",out off))try{long c=p.Ptr(d+off);if(c==0)a.CorpseKnown=true;else if(p.Int(c+0x18)==16){string token=Convert.ToBase64String(p.Bytes(c+0x20,16));if(p.Ptr(d+off)==c){a.CorpseKnown=true;a.CorpseToken=token;}}}catch(IOException){}
    if(ready&&sm!=null)try{
      long z=p.Ptr(m+gm["<sm>k__BackingField"]);
      if(IsClass(z,sceneClass)){int area=p.Int(z+sm["mapZone"]);
        if(p.Ptr(m+gm["<sm>k__BackingField"])==z)a.Region=MilestoneCatalog.Area(area);}
    }catch(IOException){}catch(KeyNotFoundException){}
 }

 void ReadRoomEvidence(long m,Sample a){
    try{
      int off;if(!gm.TryGetValue("<sm>k__BackingField",out off))return;
      long s=p.Ptr(m+off);if(sm==null||sceneClass==0||!IsClass(s,sceneClass))return;
      string raw=p.ManagedString(p.Ptr(m+gm["rawSceneName"]),64);
      if(!RoomWitness.IsName(raw))return;
      float w=p.Single(m+gm["sceneWidth"]),h=p.Single(m+gm["sceneHeight"]);
      if(p.Ptr(m+off)!=s)return;
      a.RoomNativeIdentity=s;a.RawRoom=raw;
      if(RoomWitness.Bounded(w))a.NativeWidth=w;if(RoomWitness.Bounded(h))a.NativeHeight=h;
      var ticket=ReadDoor(m,"<LastSceneLoad>k__BackingField");
      if(ticket!=null&&raw.Equals(ticket.Destination,StringComparison.OrdinalIgnoreCase)){
         string entry=p.ManagedString(p.Ptr(m+gm["entryGateName"]),12);
         if(entry==ticket.Gate)a.CompletedDoor=ticket;
      }
    }catch(IOException){}catch(KeyNotFoundException){}
 }
 DoorTicket ReadDoor(long m,string field){
    try{
      int off;if(!gm.TryGetValue(field,out off))return null;
      long sl=p.Ptr(m+off);if(sl==0)return null;long cls=p.Ptr(p.Ptr(sl));
      if(loadClass!=cls){
         if(p.Ptr(cls+0x40)!=image||p.MetaName(p.Ptr(cls+0x48))!="SceneLoad")return null;
         var at=Fields(cls,t=>t=="SceneLoadInfo");loadInfoOffset=at["SceneLoadInfo"];loadClass=cls;
      }
      long inf=p.Ptr(sl+loadInfoOffset);if(inf==0)return null;
      long c=p.Ptr(p.Ptr(inf));
      // Only TransitionPoint.DoSceneTransition constructs the native SceneLoadInfo subclass.
      // The base GameManager.SceneLoadInfo is also used by fast travel, reloads, respawns and FSMs.
      if(doorClass!=c){
         if(p.Ptr(c+0x40)!=image||p.MetaName(p.Ptr(c+0x48))!="SceneLoadInfo")return null;
         long b=p.Ptr(c+0x30);if(b==0||p.Ptr(b+0x40)!=image||p.MetaName(p.Ptr(b+0x48))!="SceneLoadInfo")return null;
         var signatures=Fields(c,t=>t=="FadedOut"||t=="CanActivateFunc");
         if(signatures.Count!=2)return null;
         var f=Fields(b,t=>t=="TransitionID"||t=="IsFirstLevelForPlayer"||t=="EntrySkip"||t=="EntryGateName"||t=="SceneName");
         if(f.Count!=5)return null;
         doorFields=f;doorClass=c;
      }
      int id=p.Int(inf+doorFields["TransitionID"]);
      if(p.Bool(inf+doorFields["IsFirstLevelForPlayer"])||p.Bool(inf+doorFields["EntrySkip"]))return null;
      string name=p.ManagedString(p.Ptr(inf+doorFields["SceneName"]),64),gate=p.ManagedString(p.Ptr(inf+doorFields["EntryGateName"]),12);
      var d=new DoorTicket(id,name,gate);
      return d.Valid&&p.Ptr(m+off)==sl&&p.Ptr(sl+loadInfoOffset)==inf&&p.Int(inf+doorFields["TransitionID"])==id?d:null;
    }catch(IOException){return null;}catch(KeyNotFoundException){return null;}
 }

 Sample NonPlay(long m,int state){
    var a=new Sample{State=state==4?3:state,Slot=-1,Ending=-1};
    if(state==7||state==2||state==6||state==1||state==3||state==4||state==5)try{
      long d=p.Ptr(m+gm["playerData"]);int slot=p.Int(m+gm["profileID"]);
      if(slot>=1&&slot<=4&&IsClass(d,player)){
       int e=Ending(d); ReadMilestones(m,d,a,false);
       DoorTicket door=null;if((state==2||state==3||state==4||state==6)&&p.Bool(m+gm["<IsInSceneTransition>k__BackingField"]))door=ReadDoor(m,"sceneLoad");
       if(p.Ptr(m+gm["playerData"])==d&&p.Int(m+gm["profileID"])==slot&&p.Int(m+gm["<GameState>k__BackingField"])==state){a.Slot=slot;a.RunObject=d;a.Ending=e;a.PendingDoor=door;}
      }
    }catch(IOException){}
    return a;
 }
 public Sample Read(){try{var result=ReadCoherent();if(result==null)positionWitness.Reset();return result;}catch{positionWitness.Reset();throw;}}
 Sample ReadCoherent(){
   if(!p.Alive)return null;
   if(gm==null||pd==null)Discover();
   long m=Instance();if(!IsClass(m,manager))return null;
   int state=p.Int(m+gm["<GameState>k__BackingField"]);
   if(!Gameplay(m)){positionWitness.Reset();return NonPlay(m,state);}
   long d=p.Ptr(m+gm["playerData"]);if(!IsClass(d,player))return null;
   int slot=p.Int(m+gm["profileID"]),ds=p.Int(d+pd["profileID"]);if(slot<1||slot>4||(ds>=1&&ds<=4&&ds!=slot))return null;


   long scenep=p.Ptr(m+gm["sceneName"]);string scene=p.ManagedString(scenep,64);if(!On(scene))return null;
   float time=p.Single(d+pd["playTime"]);if(float.IsNaN(time)||float.IsInfinity(time)||time<0||time>1e8f)return null;
   var a=new Sample{Slot=slot,State=4,Room=scene,RunObject=d,Time=time,Ending=-1};
   a.Ending=Ending(d);
   foreach(var f in pd){string n=f.Key;if(!Labels.ContainsKey(n)&&!n.StartsWith("SavedFlea_")&&!(n.StartsWith("Has")&&n.EndsWith("Map")))continue;
     try{int x=Counters.Contains(n)?p.Int(d+f.Value):(p.Bool(d+f.Value)?1:0);if(Valid(x,10000000))a.Inventory[n]=x;}catch(IOException){}
   }
   ReadInventory(d,a,"Tools",true); ReadInventory(d,a,"Collectables",false);
   if((cam==null||target==null||hero==null||heroState==null||sm==null)&&retryCamera++%60==0)try{Discover();}catch(IOException){}
   ReadMilestones(m,d,a,true);ReadRoomEvidence(m,a);
   if(cam!=null&&target!=null)try{
      long c=p.Ptr(m+gm["gameCams"]);if(!IsClass(c,cams))throw new IOException();
      long q=p.Ptr(c+cam["cameraTarget"]);if(!IsClass(q,camera))throw new IOException();if(!(p.Single(m+gm["timeInScene"])>=.6f))throw new IOException();
      long loc=q+target["heroPrevPosition"];
      float x=p.Single(loc),y=p.Single(loc+4),w=p.Single(m+gm["sceneWidth"]),h=p.Single(m+gm["sceneHeight"]);
      if(x>-5&&y>-5&&w>=1&&h>=1&&x<=w+5&&y<=h+5&&w<100000&&h<100000){a.X=x;a.Y=y;}
   }catch(IOException){}catch(KeyNotFoundException){}
   if(p.Ptr(m+gm["playerData"])!=d||p.Ptr(m+gm["sceneName"])!=scenep||p.Int(m+gm["profileID"])!=slot||!Gameplay(m)||Instance()!=m||!p.Alive||(a.RoomNativeIdentity!=0&&p.Ptr(m+gm["<sm>k__BackingField"])!=a.RoomNativeIdentity)){positionWitness.Reset();return null;}
   if(!RoomWitness.Position(a)){positionWitness.Reset();a.X=a.Y=null;}
   else if(!positionWitness.Accept(a.RoomNativeIdentity,a.RawRoom,a.X.Value,a.Y.Value)){a.X=a.Y=null;}
   return a;
 }
}
}