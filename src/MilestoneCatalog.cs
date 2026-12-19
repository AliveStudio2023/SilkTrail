using System;
using System.Collections.Generic;
namespace SilkTrailLive {
internal static class MilestoneCatalog {
    // Explicit per-boss flags, checked against Silksong's 1.1.33404 PlayerData
    // and the upstream speedrun timers. Never match guesses by field-name suffix.
    internal static readonly Dictionary<string,string> Boss = new Dictionary<string,string>(StringComparer.Ordinal) {
       {"defeatedMossMother","苔藓之母 (Moss Mother)"},{"defeatedBellBeast","钟道兽 (Bell Beast)"},
       {"defeatedLace1","蕾丝（首次）"},{"defeatedSongGolem","第四合唱团 (Fourth Chorus)"},
       {"defeatedDockForemen","Forebrothers Signis & Gron"},
       {"defeatedVampireGnatBoss","沼翼 (Moorwing)"},{"defeatedSplinterQueen","Sister Splinter"},
       {"spinnerDefeated","寡妇 (Widow)"},{"defeatedLastJudge","末代裁决者 (Last Judge)"},
       {"defeatedPhantom","幻影 (Phantom)"},{"defeatedFirstWeaver","First Sinner"},
       {"defeatedCogworkDancers","Cogwork Dancers"},{"defeatedTrobbio","特罗比奥 (Trobbio)"},
       {"defeatedTormentedTrobbio","折磨特罗比奥 (Tormented Trobbio)"},{"wardBossDefeated","The Unravelled"},
       {"defeatedLaceTower","蕾丝（塔上）"},{"defeatedFlowerQueen","Nyleth"},
       {"defeatedCoralKing","Crust King Khann"},{"DefeatedSwampShaman","Groal the Great"},
       {"defeatedBayGull","海湾海鸥（DLC）"},{"defeatedCrowCourt","Crawfather"},
       {"garmondBlackThreadDefeated","Lost Garmond"}
    };
    internal static readonly HashSet<string> Skills = new HashSet<string>(StringComparer.Ordinal) {
       "hasNeedleThrow","hasThreadSphere","hasParry","hasSilkCharge","hasSilkBomb","hasSilkBossNeedle","hasDash","hasWalljump","hasDoubleJump","hasHarpoonDash","hasChargeSlash","hasSuperJump","hasBrolly"
    };
    static readonly string[] Keys = {null,null,"PATH_OF_BONE","GREYMOOR","SHELLWOOD_THICKET","RED_CORAL_GORGE","CITY_OF_SONG","THE_SLAB","GLOOM","DUSTPENS","BELLTOWN","HUNTERS_NEST","BONETOWN","MOSS_CAVE","PHARLOOM_BAY","DOCKS","WILDS","WEAVER_SHRINE","BONECHURCH","MOSSTOWN","LIBRARY","CLOVER","UNDERSTORE","COG_CORE","PEAK","DUST_MAZE","WARD","HANG","ARBORIUM","CRADLE","PILGRIMS_REST","HALFWAY_HOUSE","JUDGE_STEPS","MEMORY","CRAWLSPACE","WISP","SWAMP","ABYSS","AQUEDUCT","SURFACE","FRONT_GATE","CORAL_CAVERNS","KELP_FOREST","BAY_FORT","UNDERSEA"};
    internal static string Area(int i) { return i>=2 && i<Keys.Length ? Keys[i] : null; }
}
}