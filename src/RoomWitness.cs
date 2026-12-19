using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
namespace SilkTrailLive {
 // Narrow scope: no process identifiers, object addresses, or scene-position guesses enter the log.
 internal sealed class DoorTicket {
   public readonly int Id;public readonly string Destination, Gate;
   public DoorTicket(int id,string dest,string gate){Id=id;Destination=dest;Gate=gate;}
   public bool Valid{get{return Id>=0&&RoomWitness.IsName(Destination)&&RoomWitness.IsDoor(Gate);}}
   public bool Matches(DoorTicket b){return b!=null&&Valid&&b.Valid&&Id==b.Id&&Destination.Equals(b.Destination,StringComparison.OrdinalIgnoreCase)&&Gate.Equals(b.Gate,StringComparison.Ordinal);}
 }
 internal static class RoomWitness {
   static readonly Regex scene=new Regex(@"^[A-Za-z][A-Za-z0-9 _'./-]{0,63}$",RegexOptions.CultureInvariant);
   static readonly Regex door=new Regex(@"^(?:left|right|top|bottom|bot|door)[0-9]{1,3}$",RegexOptions.CultureInvariant);
   internal static bool IsName(string s){return s!=null&&s.Length<=64&&scene.IsMatch(s)&&!s.StartsWith("Menu_",StringComparison.OrdinalIgnoreCase)&&!s.StartsWith("Cinematic",StringComparison.OrdinalIgnoreCase)&&s!="Quit_To_Menu"&&s!="PermaDeath"&&s!="Opening_Sequence";}
   internal static bool IsDoor(string s){return s!=null&&s.Length<=12&&door.IsMatch(s);}
   internal static bool Bounded(float? f){return f.HasValue&&!float.IsNaN(f.Value)&&!float.IsInfinity(f.Value)&&f.Value>=1f&&f.Value<=10000f;}
   internal static bool Position(Sample a){return a!=null&&a.RoomNativeIdentity!=0&&a.X.HasValue&&a.Y.HasValue&&Bounded(a.NativeWidth)&&Bounded(a.NativeHeight)&&a.X.Value>=-5&&a.Y.Value>=-5&&a.X.Value<=a.NativeWidth.Value+5&&a.Y.Value<=a.NativeHeight.Value+5;}
   internal static Dictionary<string,object> Metadata(Sample a,string gate) {
       var ev=new Dictionary<string,object>{{"gameVersion","1.1.33404"},{"coordinateSystem","world-room"}};
       if(a==null||a.RoomNativeIdentity==0||!IsName(a.RawRoom))return ev;
       ev["rawSceneId"]=a.RawRoom;
       if(Bounded(a.NativeWidth)&&Bounded(a.NativeHeight)){ev["sceneWidth"]=Math.Round(a.NativeWidth.Value,4);
       ev["sceneHeight"]=Math.Round(a.NativeHeight.Value,4);}
       if(IsDoor(gate))ev["entryGateName"]=gate;
       if(Position(a))ev["firstSample"]=new Dictionary<string,object>{{"x",Math.Round(a.X.Value,2)},{"y",Math.Round(a.Y.Value,2)}};
       return ev;
   }
 }
 // A cached transform can be numerically inside both rooms after a transition.
 // Require a witnessed update inside the settled room before presenting coordinates.
 internal sealed class PositionWitness {
   long identity;string raw;float bx,by;bool baseline,moving;
   public void Reset(){identity=0;raw=null;baseline=moving=false;}
   public bool Accept(long id,string room,float x,float y) {
      if(id==0||!RoomWitness.IsName(room)||float.IsNaN(x)||float.IsInfinity(x)||float.IsNaN(y)||float.IsInfinity(y)){Reset();return false;}
      if(identity!=id||raw!=room){Reset();identity=id;raw=room;}
      if(!baseline){baseline=true;bx=x;by=y;return false;}
      if(Math.Abs(x-bx)>=.001f||Math.Abs(y-by)>=.001f)moving=true;
      return moving;
   }
 }
}