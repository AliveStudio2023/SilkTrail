using System;using System.IO;using System.Linq;using System.Collections.Generic;using SilkTrailLive;
class RoomWitnessTests {
 static int n;static void Check(bool v,string name){if(!v)throw new Exception(name);Console.WriteLine("PASS "+name);n++;}
 static Sample Room(string name,long scene=100,long run=555){return new Sample{State=4,Slot=1,Dead=false,RunObject=run,Room=name,RawRoom=name,RoomNativeIdentity=scene,NativeWidth=150,NativeHeight=59,Time=5,X=0,Y=0};}
 static Sample Load(Sample from,DoorTicket d,int state=3){return new Sample{State=state,Slot=from.Slot,Dead=false,RunObject=from.RunObject,PendingDoor=d,Ending=-1};}
 static string Events(Recorder r){using(var t=new StreamReader(new FileStream(r.FileName,FileMode.Open,FileAccess.Read,FileShare.ReadWrite)))return t.ReadToEnd().Split('\n').Where(e=>e.Contains("\"kind\":\"room\"")).Last();}
 static bool HasGate(Recorder r,string gate){return Events(r).Contains("\"entryGateName\":\""+gate+"\"");}
 static void Main(string[] args){
  var direction=new DoorTicket(0,"Tut_01","left2");
  var wrong=new DoorTicket(3,"Tut_01","left2");
  var w=new PositionWitness();
  Check(!w.Accept(1,"Tut_02",10,11)&&!w.Accept(1,"Tut_02",10,11)&&w.Accept(1,"Tut_02",11,12),"position cannot be accepted until first within-room update");
  Check(!w.Accept(2,"Tut_01",11,12)&&!w.Accept(2,"Tut_01",11,12)&&w.Accept(2,"Tut_01",0,0),"stale coordinate inside both room sizes not promoted");
  w.Reset();Check(!w.Accept(2,"Tut_01",0,0),"read gap clears position witness");
  Check(RoomWitness.IsDoor("bot1")&&!RoomWitness.IsDoor("door1 firstExit"),"native bot directional gate; unsupported compound name omitted");
  var a=Room("Tut_02",123);var b=Room("Tut_01",456);b.CompletedDoor=direction;
  using(var r=new Recorder(args[0])){
    r.Sample(a);var initial=Events(r);Check(initial.Contains("\"firstSample\":{\"x\":0,\"y\":0}")&&initial.Contains("\"sceneWidth\":150")&&!initial.Contains("entryGateName"),"baseline scene dimensions plus valid zero coordinate; no gate");
    r.Sample(Load(a,direction));r.Sample(b);Check(HasGate(r,"left2")&&Events(r).Contains("\"rawSceneId\":\"Tut_01\""),"typed settled arrival matches new ticket including native ID zero");
    r.End("fixture");r.Sample(b);Check(!HasGate(r,"left2"),"attach into a room with previous native entry not marked");
    r.End("fixture");r.Sample(a);r.Sample(b);Check(!HasGate(r,"left2"),"unobserved active ticket or teleport not marked");
    r.End("fixture");r.Sample(a);r.Sample(Load(a,direction));var c=Room("Tut_01",456);c.CompletedDoor=wrong;r.Sample(c);Check(!HasGate(r,"left2"),"same doorway label with wrong generation not marked");
    r.End("fixture");r.Sample(a);var unsure=Load(a,direction);unsure.Dead=null;r.Sample(unsure);r.Sample(b);Check(!HasGate(r,"left2"),"unknown death state cannot authenticate gate");
    r.End("fixture");r.Sample(a);r.Sample(Load(a,direction));r.Sample(Load(a,null,5));r.Sample(b);Check(!HasGate(r,"left2"),"pause interrupts witness");
    r.End("fixture");r.Sample(a);r.Sample(Load(a,direction));var wrongLabel=Room("Tut_01",456);wrongLabel.CompletedDoor=new DoorTicket(0,"Tut_01","left3");r.Sample(wrongLabel);Check(!HasGate(r,"left2")&&!HasGate(r,"left3"),"same ticket ID but wrong arrival label rejected");
    r.End("fixture");r.Sample(a);r.Sample(Load(a,direction));r.Sample(null);r.Sample(b);Check(!HasGate(r,"left2"),"read gap clears doorway proof");
    r.End("fixture");r.Sample(a);r.Sample(Load(a,direction));var f=Room("Tut_01",456,999);f.CompletedDoor=direction;r.Sample(f);Check(!HasGate(r,"left2"),"reloaded or changed player identity never inherits proof");
    r.End("fixture");r.Sample(a);var reload=Room("Tut_02",999);var same=new DoorTicket(22,"Tut_02","left2");r.Sample(Load(a,same));reload.CompletedDoor=same;r.Sample(reload);Check(!HasGate(r,"left2"),"same-room reload no doorway");
    r.End("fixture");var na=Room("Tut_03");na.X=na.Y=null;r.Sample(na);Check(!Events(r).Contains("firstSample"),"unavailable first point omitted");na.X=12;na.Y=8;r.Sample(na);Check(!Events(r).Contains("firstSample"),"a later point never mutates earlier room evidence");
    r.End("fixture");var invalid=Room("Tut_04");invalid.RawRoom="Menu_Title";invalid.NativeWidth=float.NaN;invalid.NativeHeight=0;r.Sample(invalid);
    Check(!Events(r).Contains("rawSceneId")&&!Events(r).Contains("sceneWidth")&&!Events(r).Contains("firstSample")&&Events(r).Contains("\"id\":\"Tut_04\""),"bad stamp fields omitted without dropping room event");
    var one=Room("Tut_05");one.NativeWidth=-3;r.End("fixture");r.Sample(one);Check(!Events(r).Contains("sceneHeight")&&!Events(r).Contains("sceneWidth")&&!Events(r).Contains("firstSample"),"partial dimensions omitted without inventing coordinates");
    var pd=Room("Tut_06");pd.NativeHeight=20000;r.End("fixture");r.Sample(pd);Check(!Events(r).Contains("sceneHeight"),"oversize bounds omitted");
  }Console.WriteLine("PASS ROOM STAMPS "+n);
 }
}