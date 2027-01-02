using UnityEngine;
namespace Paws {
public sealed partial class Adventure {
    // 2x export from the approved Moon Trace HUD. Rects use top-left design coordinates.
    enum MoonBit {
        Shade, Aura, Hero, Progress, Pause, Tool, Gear,
        Key, Context, Paw, Orb, PowerKey, Enemy, Guardian,
        HeroLit, ProgressLit, PauseLit, ToolLit, GearLit, KeyLit, ContextLit,
        PawLit, OrbLit, PowerKeyLit, EnemyLit, GuardianLit, Fin0, Fin1,
        Fin2, Fin3, Fin4, Fin5, FullHeart, EmptyHeart, FindShard,
        Sealed, ToolCord, ShortCord, GearCord, SkillKey, OrbBase, OrbShine,
        Locked, Skill0, Skill1, Skill2, Skill3, Skill4, HoverSkill,
        HoverPower, InfoHp, InfoRun, InfoTips, InfoHint, InfoTool, InfoGear,
        InfoWorn, InfoKey, InfoSkill, InfoPower, InfoFoe, InfoBoss, InfoCrystal,
        CueOpen, CueWarn, Stud, Wing, TrackJade, StripJade, TrackGold,
        StripGold, TrackRed, StripRed,
    }
    static readonly RectInt[] moonSlices={
        new RectInt(496,1344,160,64), // Shade
        new RectInt(660,1344,64,64), // Aura
        new RectInt(2,630,428,106), // Hero
        new RectInt(434,630,464,106), // Progress
        new RectInt(86,1260,78,78), // Pause
        new RectInt(262,1414,64,62), // Tool
        new RectInt(168,1260,78,78), // Gear
        new RectInt(788,1481,42,42), // Key
        new RectInt(398,1414,174,54), // Context
        new RectInt(729,343,236,136), // Paw
        new RectInt(798,1159,80,80), // Orb
        new RectInt(172,1539,24,24), // PowerKey
        new RectInt(2,955,420,98), // Enemy
        new RectInt(426,955,560,98), // Guardian
        new RectInt(2,740,428,106), // HeroLit
        new RectInt(434,740,464,106), // ProgressLit
        new RectInt(250,1260,78,78), // PauseLit
        new RectInt(330,1414,64,62), // ToolLit
        new RectInt(332,1260,78,78), // GearLit
        new RectInt(834,1481,42,42), // KeyLit
        new RectInt(576,1414,174,54), // ContextLit
        new RectInt(2,490,236,136), // PawLit
        new RectInt(882,1159,80,80), // OrbLit
        new RectInt(200,1539,24,24), // PowerKeyLit
        new RectInt(2,1057,420,98), // EnemyLit
        new RectInt(426,1057,560,98), // GuardianLit
        new RectInt(2,1581,20,14), // Fin0
        new RectInt(26,1581,20,14), // Fin1
        new RectInt(50,1581,20,14), // Fin2
        new RectInt(74,1581,20,14), // Fin3
        new RectInt(98,1581,20,14), // Fin4
        new RectInt(122,1581,20,14), // Fin5
        new RectInt(92,1539,36,34), // FullHeart
        new RectInt(132,1539,36,34), // EmptyHeart
        new RectInt(280,1539,18,18), // FindShard
        new RectInt(302,1539,18,18), // Sealed
        new RectInt(314,2,14,172), // ToolCord
        new RectInt(242,490,14,130), // ShortCord
        new RectInt(818,1581,180,4), // GearCord
        new RectInt(256,1539,20,20), // SkillKey
        new RectInt(414,1260,70,70), // OrbBase
        new RectInt(2,1260,80,80), // OrbShine
        new RectInt(228,1539,24,24), // Locked
        new RectInt(754,1414,54,54), // Skill0
        new RectInt(812,1414,54,54), // Skill1
        new RectInt(870,1414,54,54), // Skill2
        new RectInt(928,1414,54,54), // Skill3
        new RectInt(2,1481,54,54), // Skill4
        new RectInt(496,850,100,100), // HoverSkill
        new RectInt(600,850,100,100), // HoverPower
        new RectInt(260,490,218,126), // InfoHp
        new RectInt(2,2,308,337), // InfoRun
        new RectInt(332,2,436,150), // InfoTips
        new RectInt(2,1159,436,97), // InfoHint
        new RectInt(728,1344,200,63), // InfoTool
        new RectInt(488,1260,284,69), // InfoGear
        new RectInt(482,490,284,125), // InfoWorn
        new RectInt(442,1159,352,93), // InfoKey
        new RectInt(2,343,352,143), // InfoSkill
        new RectInt(358,343,367,142), // InfoPower
        new RectInt(2,1414,256,63), // InfoFoe
        new RectInt(2,1344,490,66), // InfoBoss
        new RectInt(2,850,490,101), // InfoCrystal
        new RectInt(60,1481,360,54), // CueOpen
        new RectInt(424,1481,360,54), // CueWarn
        new RectInt(880,1481,86,38), // Stud
        new RectInt(2,1539,86,38), // Wing
        new RectInt(324,1539,228,16), // TrackJade
        new RectInt(146,1581,220,8), // StripJade
        new RectInt(556,1539,228,16), // TrackGold
        new RectInt(370,1581,220,8), // StripGold
        new RectInt(788,1539,228,16), // TrackRed
        new RectInt(594,1581,220,8), // StripRed
    };
}
}
