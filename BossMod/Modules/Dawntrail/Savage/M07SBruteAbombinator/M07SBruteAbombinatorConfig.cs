namespace BossMod.Dawntrail.Savage.M07SBruteAbombinator;

[ConfigKey("encounter.m07sbruteabombinator")]
[ConfigDisplay(Order = 0x120, Parent = typeof(DawntrailConfig))]
public sealed class M07SBruteAbombinatorConfig() : ConfigNode()
{
    public enum WTFDIGStrat
    {
        [PropertyDisplay("Toxic Friends（美/欧服）")]
        Toxic,
        [PropertyDisplay("Kindred（近战贪输出种子）")]
        Kindred,
        [PropertyDisplay("Game8（日服）")]
        Game8,
        [PropertyDisplay("MR（澳服）")]
        MR
    }

    public enum WTFDIGPhase2
    {
        [PropertyDisplay("随所选攻略默认")]
        Default,
        [PropertyDisplay("锁定位置（美/欧服）")]
        Locked,
        [PropertyDisplay("固定站位")]
        Fixed,
        [PropertyDisplay("Game8（日服）")]
        Game8,
        [PropertyDisplay("MR（澳服）")]
        MR
    }

    public enum WTFDIGPhase3
    {
        [PropertyDisplay("随所选攻略默认")]
        Default,
        [PropertyDisplay("Toxic Friends（美/欧服）")]
        Toxic,
        [PropertyDisplay("Hector")]
        Hector,
        [PropertyDisplay("Game8（日服）")]
        Game8,
        [PropertyDisplay("MR（澳服）")]
        MR
    }

    [PropertyDisplay("使用 WTFDIG 攻略站位（wtfdig.info/72/m7s）", tooltip: "为你绘制所选攻略的站位并显示文字提示。需要先分配小队职能。")]
    public bool UseWTFDIG;

    [PropertyDisplay("WTFDIG 攻略", depends: nameof(UseWTFDIG))]
    public WTFDIGStrat WTFDIGStrategy = WTFDIGStrat.Toxic;

    [PropertyDisplay("WTFDIG P2/种子", depends: nameof(UseWTFDIG))]
    public WTFDIGPhase2 WTFDIGPhase2Strategy = WTFDIGPhase2.Default;

    [PropertyDisplay("WTFDIG P3", depends: nameof(UseWTFDIG))]
    public WTFDIGPhase3 WTFDIGPhase3Strategy = WTFDIGPhase3.Default;

    public WTFDIGPhase2 P2 => WTFDIGPhase2Strategy != WTFDIGPhase2.Default ? WTFDIGPhase2Strategy : WTFDIGStrategy switch
    {
        WTFDIGStrat.Game8 => WTFDIGPhase2.Game8,
        WTFDIGStrat.MR => WTFDIGPhase2.MR,
        _ => WTFDIGPhase2.Locked
    };

    public WTFDIGPhase3 P3 => WTFDIGPhase3Strategy != WTFDIGPhase3.Default ? WTFDIGPhase3Strategy : WTFDIGStrategy switch
    {
        WTFDIGStrat.Game8 => WTFDIGPhase3.Game8,
        WTFDIGStrat.MR => WTFDIGPhase3.MR,
        _ => WTFDIGPhase3.Toxic
    };

    [PropertyDisplay("Enable seed AOE prediction")]
    public bool EnableSeedPrediction = true;

    [PropertyDisplay("Enable lariat prediction")]
    public bool EnableLariatPrediction = true;
}
