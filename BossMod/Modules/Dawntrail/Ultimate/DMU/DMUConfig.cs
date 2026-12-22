namespace BossMod.Dawntrail.Ultimate.DMU;

[ConfigKey("encounter.dmu")]
[ConfigDisplay(Order = 0x400, Parent = typeof(DawntrailConfig))]
public sealed class DMUConfig : ConfigNode
{
    [SectionStart("Strategy Settings")]
    [PropertyDisplay("使用 WTFDIG 打法（Kefkabin 或 LPDU）", tooltip: "覆盖下方的策略和分工设置。需要先分配小队职责。")]
    public bool UseNAUR;

    public enum NAURArrows
    {
        [PropertyDisplay("Merry-Go-Round （大方框，顺时针）")]
        MerryGoRound,

        [PropertyDisplay("Filipino （四个斜角各一个小方框）")]
        Filipino,

        [PropertyDisplay("Static Freaky （大方框，在箭头圈内分摊击退）")]
        StaticFreaky,
    }

    public enum NAURForsaken
    {
        [PropertyDisplay("Kroxy-Rinon （AAABBBBA，坦克和近战机动）")]
        KroxyRinon,

        [PropertyDisplay("South Adjust （AAABBBBA，塔内后排玩家机动）")]
        SouthAdjust,

        [PropertyDisplay("p3Z / Meow （AAABBBBA，第一组分摊跟随搭档）")]
        P3Z,

        [PropertyDisplay("LPDU （AAABBBBA，第一组固定，近战机动）")]
        LPDU,
    }

    public enum NAURBowels
    {
        [PropertyDisplay("用 LB3 硬吃")]
        LB3Cheese,

        [PropertyDisplay("SG3K （不用 LB）")]
        SG3K,

        [PropertyDisplay("Eq0 （场边死）")]
        Eq0,

        [PropertyDisplay("LPDU （场中死）")]
        LPDU,
    }

    public enum NAURBlackHole
    {
        [PropertyDisplay("D>S>A（旧版）")]
        DSA,

        [PropertyDisplay("DSA 双接（第 1、4 组各由一人接双线）")]
        DSADouble,

        [PropertyDisplay("S>D>A")]
        SDA,

        [PropertyDisplay("LPDU （D>S>A，按职责踩塔）")]
        LPDU,
    }

    [PropertyDisplay("WTFDIG P1 箭头", depends: nameof(UseNAUR))]
    public NAURArrows NAURArrowsStrategy = NAURArrows.MerryGoRound;

    [PropertyDisplay("WTFDIG P2 遗弃末世", depends: nameof(UseNAUR))]
    public NAURForsaken NAURForsakenStrategy = NAURForsaken.KroxyRinon;

    [PropertyDisplay("WTFDIG P3 水晶（Bowels/LC）", depends: nameof(UseNAUR))]
    public NAURBowels NAURBowelsStrategy = NAURBowels.LB3Cheese;

    [PropertyDisplay("WTFDIG P3 黑洞", depends: nameof(UseNAUR))]
    public NAURBlackHole NAURBlackHoleStrategy = NAURBlackHole.DSA;

    [PropertyDisplay("P1 众神之像1 策略", separator: true)]
    public P1GravenImage1Strategy P1GravenImage1 = P1GravenImage1Strategy.GravenImage1LPDU;

    public enum P1GravenImage1Strategy
    {
        [PropertyDisplay("无")]
        GravenImage1None,

        [PropertyDisplay("LPDU / Kefka Bin（北美）")]
        GravenImage1LPDU,
    }

    [PropertyDisplay("P1 波动炮排队优先级", tooltip: "排队顺序为从西到东")]
    [GroupDetails(["1", "2", "3", "4", "5", "6", "7", "8"])]
    [GroupPreset("HHTTMMRR", [3, 2, 1, 0, 4, 5, 6, 7])]
    [GroupPreset("H2 H1 MT OT M1 M2 R1 R2", [2, 3, 1, 0, 4, 5, 6, 7])]
    public GroupAssignmentUnique P1WaveCannonAssignment = new() { Assignments = [3, 2, 1, 0, 4, 5, 6, 7] };

    [PropertyDisplay("P1 波动炮安全站位提示", tooltip: "显示引导攻击时的大致站位")]
    public bool P1WaveCannonHints = true;

    [PropertyDisplay("P1 众神之像1 击退前站位提示", tooltip: "除击退后的落点外，也显示击退前的站位")]
    public bool P1GravenImage1KnockbackAdditionalHints = true;

    public enum P1DoubleTroubleStrategy
    {
        [PropertyDisplay("无")]
        DoubleTroubleNone,

        [PropertyDisplay("LPDU")]
        DoubleTroubleLPDU,

        [PropertyDisplay("Kefka Bin（北美）")]
        DoubleTroubleKefkaBin
    }

    [PropertyDisplay("P1 连环环陷阱策略")]
    public P1DoubleTroubleStrategy P1DoubleTrouble = P1DoubleTroubleStrategy.DoubleTroubleLPDU;

    [PropertyDisplay("P1 连环环陷阱击退安全站位提示", tooltip: "显示分摊时的大致站位，仍可能需要自行调整")]
    public bool P1DoubleTroubleKnockbackHints = true;

    public enum P1GravenImage2Strategy
    {
        [PropertyDisplay("无")]
        GravenImage2None,

        [PropertyDisplay("LPDU - 无损众神之像2")]
        GravenImage2LPDUUptime,

        [PropertyDisplay("Kefka Bin（北美）")]
        GravenImage2KefkaBin,
    }

    [PropertyDisplay("P1 众神之像2 策略")]
    public P1GravenImage2Strategy P1GravenImage2 = P1GravenImage2Strategy.GravenImage2LPDUUptime;

    public enum P1TeleTrouncingStrategy
    {
        [PropertyDisplay("无")]
        TeleTrouncingNone,

        [PropertyDisplay("改良 Xolo")]
        Modified_Xolo,

        [PropertyDisplay("Freaky arrow 顺时针 box（Merry Go Round）")]
        Freaky_Arrow,

        [PropertyDisplay("Static Freaky （顺时针方框，在箭头圈内分摊击退）")]
        Static_Freaky,

        [PropertyDisplay("Filipino （四个斜角各一个小方框，固定接线位置）")]
        Filipino_Box,
    }

    [PropertyDisplay("P1 唰啦啦传送 策略")]
    public P1TeleTrouncingStrategy P1TeleTrouncing = P1TeleTrouncingStrategy.Freaky_Arrow;

    [PropertyDisplay("P1 唰啦啦传送 固定站位")]
    public bool P1TeleTrouncingStaticSpots = true;

    [PropertyDisplay("P1 众神之像3 策略")]
    public P1GravenImage3Strategy P1GravenImage3 = P1GravenImage3Strategy.GravenImage3LPDU;

    public enum P1GravenImage3Strategy
    {
        [PropertyDisplay("无")]
        GravenImage3None,

        [PropertyDisplay("LPDU")]
        GravenImage3LPDU,

        [PropertyDisplay("Kefka Bin（北美）")]
        GravenImage3KefkaBin,
    }

    public enum P2ForsakenStrategy
    {
        [PropertyDisplay("无")]
        ForsakenNone,

        [PropertyDisplay("欧服 meow 无脑策略（使用无标记）")]
        Meow_Markerless,

        [PropertyDisplay("欧服 meow 无脑策略（使用 DN ZENITH 标记）")]
        Meow_DN_ZENITH_Markers,

        [PropertyDisplay("美服 Kroxy-Rinon（341 近战机动）")]
        Kroxy_Rinon_Melee_Flex,

        [PropertyDisplay("美服 South Adjust（塔内后排玩家机动）")]
        South_Adjust,

        [PropertyDisplay("LPDU （第一组固定，近战机动）")]
        LPDU,
    }

    [PropertyDisplay("P2 遗弃末世 策略")]
    public P2ForsakenStrategy P2Forsaken = P2ForsakenStrategy.Meow_Markerless;

    public enum P2ForsakenFinalBaitStrategy
    {
        [PropertyDisplay("以第8组中点为基准")]
        RelativeToSet8Midpoint,

        [PropertyDisplay("在场地标记 A（WTFDIG）")]
        AtWaymarkA,
    }

    [PropertyDisplay("P2 遗弃末世最后一次引导（第9组）")]
    public P2ForsakenFinalBaitStrategy P2ForsakenFinalBait = P2ForsakenFinalBaitStrategy.RelativeToSet8Midpoint;

    public enum P2TrineStrategy
    {
        [PropertyDisplay("无")]
        TrineNone,

        [PropertyDisplay("中场异三角（A 顺时针第一个／1 逆时针第一个）")]
        MidTrines,
    }

    [PropertyDisplay("P2 异三角策略")]
    public P2TrineStrategy P2Trine = P2TrineStrategy.MidTrines;

    [PropertyDisplay("P3 决战交换坦克分工", tooltip: "交换分工后，OT 去混沌，MT 去艾克斯迪司")]
    public bool P3DecisiveBattleSwapTanks = false;

    public enum P3CrystalsStrategy
    {
        [PropertyDisplay("无")]
        CrystalsNone,

        [PropertyDisplay("美服 Kefka Bin（八人分摊，坦克 LB3）")]
        KefkaBinLB3,

        [PropertyDisplay("欧服 LPDU（场中死）")]
        LPDU,

        [PropertyDisplay("SG3K （不用 LB）")]
        SG3K,

        [PropertyDisplay("欧服 Eq0（场边死）")]
        Eq0,
    }

    [PropertyDisplay("P3 水晶策略")]
    public P3CrystalsStrategy P3Crystals = P3CrystalsStrategy.KefkaBinLB3;

    public enum P3BlackHoleStrategy
    {
        [PropertyDisplay("无")]
        BlackHoleNone,

        [PropertyDisplay("D > S > A（美服 Kefka Bin／旧版黑洞打法）")]
        DSA,

        [PropertyDisplay("S>D>A")]
        SDA,

        [PropertyDisplay("DSA 双接（第一名 DPS 接第 1 组双线，第三名坦克或治疗接第 4 组双线）")]
        DSADouble,
    }

    [PropertyDisplay("P3 黑洞顺序")]
    public P3BlackHoleStrategy P3BlackHole = P3BlackHoleStrategy.DSA;

    public enum P3BlackHoleAimStrategy
    {
        [PropertyDisplay("顺时针")]
        Clockwise,

        [PropertyDisplay("逆时针")]
        CounterClockwise,

        [PropertyDisplay("朝外")]
        Outward,
    }

    [PropertyDisplay("P3 黑洞激光引导方向")]
    public P3BlackHoleAimStrategy P3BlackHoleAim = P3BlackHoleAimStrategy.Clockwise;

    public enum P3StompAMoleStrategy
    {
        [PropertyDisplay("无")]
        StompAMoleNone,

        [PropertyDisplay("美服 Kefka Bin（G1 左／G2 右）")]
        KefkaBinSplit,

        [PropertyDisplay("欧服 LPDU（坦克和近战左／治疗和远程右）")]
        LPDURole,
    }

    [PropertyDisplay("P3 踩塔／冰魔法策略")]
    public P3StompAMoleStrategy P3StompAMole = P3StompAMoleStrategy.KefkaBinSplit;

    [PropertyDisplay("P4 凯夫卡真假读条提示")]
    public bool P4KefkaSaysHints = true;

    public enum P5Strategy
    {
        [PropertyDisplay("无")]
        P5None,

        [PropertyDisplay("美服 Kefka Bin")]
        KefkaBin,

        [PropertyDisplay("欧服 LPDU")]
        LPDU,
    }

    [PropertyDisplay("P5 策略")]
    public P5Strategy P5Strat = P5Strategy.KefkaBin;

    [PropertyDisplay("P5 狂乱交响曲第二轮引导优先级（左 → 中 → 右）")]
    [GroupDetails(["1", "2", "3", "4", "5", "6", "7", "8"])]
    [GroupPreset("H1 H2 M1 M2 R1 R2 (Left->Right)", [6, 7, 0, 1, 2, 3, 4, 5])]
    public GroupAssignmentUnique P5MaddeningOrchestraPriority = new() { Assignments = [6, 7, 0, 1, 2, 3, 4, 5] };

    [SectionStart("AI Settings")]
    [PropertyDisplay("P1 恶狠狠毁荡始终以场地正北为基准", tooltip: "用于 AI 和死刑提示")]
    public bool P1RevoltingRuinIIIAlwaysAroundTrueNorth = true;

    [PropertyDisplay("P1 恶狠狠毁荡首次引导", tooltip: "负责引导开场恶狠狠毁荡的坦克")]
    [PropertyCombo("MT", "OT")]
    public bool P1RevoltingRuinIIIBait1OT = false;

    [PropertyDisplay("P1 超驱动始终以场地正北为基准", tooltip: "用于 AI 和死刑提示")]
    public bool P1HyperDriveAlwaysAroundTrueNorth = true;

    [PropertyDisplay("P1 超驱动首次引导", tooltip: "负责引导第一次超驱动的坦克")]
    [PropertyCombo("MT", "OT")]
    public bool P1HyperDriveBait1OT = false;

    [PropertyDisplay("P1 超驱动第二次引导", tooltip: "负责引导第二次超驱动的坦克")]
    [PropertyCombo("MT", "OT")]
    public bool P1HyperDriveBait2OT = false;

    public P1GravenImage1Strategy GravenImage1 => UseNAUR ? P1GravenImage1Strategy.GravenImage1LPDU : P1GravenImage1;
    public GroupAssignmentUnique WaveCannonAssignment => UseNAUR ? DMUNaur.WaveCannon : P1WaveCannonAssignment;
    public P1DoubleTroubleStrategy DoubleTrouble => UseNAUR ? P1DoubleTroubleStrategy.DoubleTroubleKefkaBin : P1DoubleTrouble;
    public P1GravenImage2Strategy GravenImage2 => UseNAUR ? P1GravenImage2Strategy.GravenImage2KefkaBin : P1GravenImage2;
    public P1TeleTrouncingStrategy TeleTrouncing => !UseNAUR ? P1TeleTrouncing : NAURArrowsStrategy switch
    {
        NAURArrows.Filipino => P1TeleTrouncingStrategy.Filipino_Box,
        NAURArrows.StaticFreaky => P1TeleTrouncingStrategy.Static_Freaky,
        _ => P1TeleTrouncingStrategy.Freaky_Arrow
    };
    public bool TeleTrouncingStaticSpots => UseNAUR || P1TeleTrouncingStaticSpots || P1TeleTrouncing == P1TeleTrouncingStrategy.Filipino_Box;
    public P1GravenImage3Strategy GravenImage3 => UseNAUR ? P1GravenImage3Strategy.GravenImage3KefkaBin : P1GravenImage3;
    public P2ForsakenStrategy Forsaken => !UseNAUR ? P2Forsaken : NAURForsakenStrategy switch
    {
        NAURForsaken.SouthAdjust => P2ForsakenStrategy.South_Adjust,
        NAURForsaken.P3Z => P2ForsakenStrategy.Meow_Markerless,
        NAURForsaken.LPDU => P2ForsakenStrategy.LPDU,
        _ => P2ForsakenStrategy.Kroxy_Rinon_Melee_Flex
    };
    public P2ForsakenFinalBaitStrategy ForsakenFinalBait => UseNAUR ? P2ForsakenFinalBaitStrategy.AtWaymarkA : P2ForsakenFinalBait;
    public P2TrineStrategy Trine => UseNAUR ? P2TrineStrategy.MidTrines : P2Trine;
    public bool DecisiveBattleSwapTanks => !UseNAUR && P3DecisiveBattleSwapTanks;
    public P3CrystalsStrategy Crystals => !UseNAUR ? P3Crystals : NAURBowelsStrategy switch
    {
        NAURBowels.SG3K => P3CrystalsStrategy.SG3K,
        NAURBowels.Eq0 => P3CrystalsStrategy.Eq0,
        NAURBowels.LPDU => P3CrystalsStrategy.LPDU,
        _ => P3CrystalsStrategy.KefkaBinLB3
    };
    public P3BlackHoleStrategy BlackHole => !UseNAUR ? P3BlackHole : NAURBlackHoleStrategy switch
    {
        NAURBlackHole.DSADouble => P3BlackHoleStrategy.DSADouble,
        NAURBlackHole.SDA => P3BlackHoleStrategy.SDA,
        _ => P3BlackHoleStrategy.DSA
    };
    public P3BlackHoleAimStrategy BlackHoleAim => UseNAUR ? P3BlackHoleAimStrategy.Clockwise : P3BlackHoleAim;
    public P3StompAMoleStrategy StompAMole => !UseNAUR ? P3StompAMole : NAURBlackHoleStrategy == NAURBlackHole.LPDU ? P3StompAMoleStrategy.LPDURole : P3StompAMoleStrategy.KefkaBinSplit;
    public P5Strategy FinalPhaseStrat => UseNAUR ? P5Strategy.KefkaBin : P5Strat;
    public GroupAssignmentUnique MaddeningOrchestraPriority => UseNAUR ? DMUNaur.MaddeningOrchestra : P5MaddeningOrchestraPriority;

    public override bool IsFieldEnabled(string fieldName) => !UseNAUR || fieldName switch
    {
        nameof(P1GravenImage1) or nameof(P1WaveCannonAssignment) or nameof(P1DoubleTrouble) or nameof(P1GravenImage2) or nameof(P1TeleTrouncing) or nameof(P1TeleTrouncingStaticSpots)
            or nameof(P1GravenImage3) or nameof(P2Forsaken) or nameof(P2ForsakenFinalBait) or nameof(P2Trine) or nameof(P3DecisiveBattleSwapTanks) or nameof(P3Crystals)
            or nameof(P3BlackHole) or nameof(P3BlackHoleAim) or nameof(P3StompAMole) or nameof(P5Strat) or nameof(P5MaddeningOrchestraPriority) => false,
        _ => true
    };
}
