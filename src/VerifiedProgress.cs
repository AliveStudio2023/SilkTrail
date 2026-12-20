using System;
using System.Collections.Generic;

namespace SilkTrailLive {
internal sealed class VerifiedProgressSpec {
    internal readonly string Kind, Label, Category, Confidence;
    internal VerifiedProgressSpec(string kind,string label,string category,string confidence) {
        Kind=kind; Label=label; Category=category; Confidence=confidence;
    }
}

internal static class VerifiedProgressCatalog {
    // Exact native 1.1.33404 fields, not boss-presence, encounters or loadout state.
    internal static readonly Dictionary<string,VerifiedProgressSpec> Specs =
        new Dictionary<string,VerifiedProgressSpec>(StringComparer.Ordinal) {
            {"defeatedKelpPirateCrew",new VerifiedProgressSpec("boss","\u51fb\u8d25 Dreadclaw",null,"observed-victory-flag")},
            {"defeatedCoralDrillerSolo",new VerifiedProgressSpec("boss","\u51fb\u8d25 Raging Conchfly",null,"observed-victory-flag")},
            {"UnlockedBaySubmersible",new VerifiedProgressSpec("progress","\u89e3\u9501\u6f5c\u6c34\u8247","transport","observed-unlock-flag")},
            {"hasNeedolin",new VerifiedProgressSpec("progress","\u83b7\u5f97 Needolin","skill","observed-acquired-flag")},
            {"HasMelodyArchitect",new VerifiedProgressSpec("progress","\u5b66\u4f1a\u5efa\u7b51\u5e08\u65cb\u5f8b","skill","observed-acquired-flag")},
            {"HasMelodyConductor",new VerifiedProgressSpec("progress","\u5b66\u4f1a\u6307\u6325\u5bb6\u65cb\u5f8b","skill","observed-acquired-flag")},
            {"tamedGiantFlea",new VerifiedProgressSpec("progress","\u9a6f\u670d\u5de8\u86a4","quest","observed-event-flag")}
        };
}

internal sealed class VerifiedProgressBank {
    readonly HashSet<string> seenTrue=new HashSet<string>(StringComparer.Ordinal);
    Dictionary<string,bool> previous;
    DateTime previousUtc;
    long previousTick, previousNativeRoom, runObject;
    int slot;
    float gameTime;
    string previousRoom, previousRaw;
    bool? previousDead;

    // A file/observation gap is not by itself a new gameplay identity.
    internal void Gap() {
        previous=null; previousRoom=previousRaw=null; previousNativeRoom=0; previousDead=null;
    }

    // Call on a lost process attachment epoch or verified gameplay identity change.
    internal void Reset() {
        Gap(); seenTrue.Clear(); runObject=0; slot=0; gameTime=0;
    }

    internal void Observe(Sample a,long tick,DateTime now,Action<string,DateTime,string,string> write) {
        if(a==null||a.State!=4||a.Slot<1||a.Slot>4||a.RunObject==0||String.IsNullOrEmpty(a.Room)||
           float.IsNaN(a.Time)||float.IsInfinity(a.Time)||a.Time<0) {Gap();return;}
        if(runObject!=a.RunObject||slot!=a.Slot||gameTime>a.Time+.15f) {
            Reset(); runObject=a.RunObject; slot=a.Slot;
        }
        gameTime=a.Time;
        bool adjacent=previous!=null&&tick>previousTick&&tick-previousTick<=3500&&now>=previousUtc;
        bool sameRoom=adjacent&&previousDead==false&&a.Dead==false&&previousNativeRoom!=0&&
            previousNativeRoom==a.RoomNativeIdentity&&!String.IsNullOrEmpty(previousRaw)&&
            String.Equals(previousRaw,a.RawRoom,StringComparison.Ordinal)&&
            String.Equals(previousRoom,a.Room,StringComparison.Ordinal);
        var next=new Dictionary<string,bool>(StringComparer.Ordinal);
        foreach(string id in VerifiedProgressCatalog.Specs.Keys) {
            bool value,old;
            if(!a.VerifiedProgress.TryGetValue(id,out value))continue;
            next[id]=value;
            // The first known true is history if not witnessed as an adjacent rising edge.
            if(value&&seenTrue.Add(id)&&adjacent&&previous.TryGetValue(id,out old)&&!old)
                write(id,previousUtc,sameRoom?a.Room:null,sameRoom?a.Region:null);
        }
        previous=next; previousTick=tick; previousUtc=now; previousNativeRoom=a.RoomNativeIdentity;
        previousRoom=a.Room; previousRaw=a.RawRoom; previousDead=a.Dead;
    }
}
}
