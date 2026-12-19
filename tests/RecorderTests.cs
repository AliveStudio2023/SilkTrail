using System;using System.IO;using System.Linq;using SilkTrailLive;
class Tests{
 static int n;static void Check(bool x,string name){if(!x)throw new Exception(name);Console.WriteLine("PASS "+name);n++;}
 static Sample S(string room,int count,int slot=1,long ptr=55){var a=new Sample{Room=room,Slot=slot,RunObject=ptr,Time=10,State=4,Ending=0,X=1,Y=1};a.Inventory["geo"]=count;return a;}
 static string[] Lines(string f){using(var r=new StreamReader(new FileStream(f,FileMode.Open,FileAccess.Read,FileShare.ReadWrite)))return r.ReadToEnd().Split(new[]{Environment.NewLine},StringSplitOptions.RemoveEmptyEntries);}
 static void Main(string[] args){
   var root=args[0];using(var r=new Recorder(root)){r.Sample(null);Check(!Directory.Exists(root),"no synthetic empty logs");
    r.Sample(S("A",8));string a=r.FileName;Check(Lines(a).Length==3,"baseline writes session,room,point only");
    r.Sample(S("A",8));Check(r.Visits==1&&r.Changes==0,"stable room and no duplicates");
    r.Sample(S("A",10));Check(r.Changes==1,"money is positive net delta");
    r.Sample(S("A",6));Check(r.Changes==1,"spending not pickup");
    var b=S("B",7);r.Sample(b);Check(Lines(a).Last(e=>e.Contains("\"kind\":\"currency\"")).IndexOf("\"room\"")==-1,"cross-room location unknown");
    r.Sample(S("A",7));Check(r.Visits==3,"A B A preserved");
    r.Sample(new Sample{State=3});r.Sample(S("A",7));Check(r.Visits==4,"same room revisit after transition");
    r.Sample(null);r.Sample(S("A",21));Check(r.FileName!=a&&r.Changes==2,"uncertain read splits without historical pickup");
    r.Sample(S("A",22,2));Check(r.Changes==2,"slot switch resets baseline");
    string from=r.FileName;r.Sample(S("A",23,2,99));Check(r.FileName!=from&&r.Changes==2,"new player object not merged");
    var back=S("A",40,2,99);back.Time=1; r.Sample(back);Check(r.Changes==2,"rewind state is not inventory gain");
    var d=S("A",40,2,99);d.Time=2;d.Ending=2;r.Sample(d);
    Check(Lines(r.FileName).Any(e=>e.Contains("\"id\":\"ending-2\"")),"new ending appears separately");
    r.Sample(new Sample{State=7,Slot=2,RunObject=99,Ending=10});Check(Lines(r.FileName).Any(e=>e.Contains("\"id\":\"ending-8\"")&&!e.Contains("\"room\"")),"cutscene ending known, location unknown");
   }Console.WriteLine("PASS TOTAL "+n);
 }
}