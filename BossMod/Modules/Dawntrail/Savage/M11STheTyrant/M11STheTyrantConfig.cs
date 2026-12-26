namespace BossMod.Dawntrail.Savage.M11STheTyrant;

[ConfigKey("encounter.m11sthetyrant")]
[ConfigDisplay(Order = 0x160, Parent = typeof(DawntrailConfig))]
public sealed class M11STheTyrantConfig : ConfigNode
{
    public enum WTFDIGStrat
    {
        [PropertyDisplay("Hector（美服）")]
        Hector,
        [PropertyDisplay("USB + WdZ + 固定（欧服）")]
        USBWdZ,
        [PropertyDisplay("Toxic Friends")]
        Toxic
    }

    public enum WTFDIGSplit
    {
        [PropertyDisplay("随所选攻略默认")]
        Default,
        [PropertyDisplay("Toxic")]
        Toxic,
        [PropertyDisplay("Kindred No Buddies")]
        NoBuddies,
        [PropertyDisplay("Hector No Buddies")]
        Hector,
        [PropertyDisplay("Honeyburger（WdZ）")]
        WdZ
    }

    public enum WTFDIGEcliptic
    {
        [PropertyDisplay("随所选攻略默认")]
        Default,
        [PropertyDisplay("Toxic")]
        Toxic,
        [PropertyDisplay("近战贪输出（IEH）")]
        Uptime,
        [PropertyDisplay("固定站位（3CJ）")]
        Fixed
    }

    [PropertyDisplay("使用 WTFDIG 攻略站位（wtfdig.info/74/m11s）", tooltip: "为你绘制所选攻略的站位并显示文字提示。需要先分配小队职能。")]
    public bool UseWTFDIG;

    [PropertyDisplay("WTFDIG 攻略", depends: nameof(UseWTFDIG))]
    public WTFDIGStrat WTFDIGStrategy = WTFDIGStrat.Hector;

    [PropertyDisplay("WTFDIG 场地分裂", depends: nameof(UseWTFDIG))]
    public WTFDIGSplit WTFDIGSplitStrategy = WTFDIGSplit.Default;

    [PropertyDisplay("WTFDIG 陨石狂奔", depends: nameof(UseWTFDIG))]
    public WTFDIGEcliptic WTFDIGEclipticStrategy = WTFDIGEcliptic.Default;

    public WTFDIGSplit Split => WTFDIGSplitStrategy != WTFDIGSplit.Default ? WTFDIGSplitStrategy : WTFDIGStrategy switch
    {
        WTFDIGStrat.Hector => WTFDIGSplit.Hector,
        WTFDIGStrat.USBWdZ => WTFDIGSplit.WdZ,
        _ => WTFDIGSplit.Toxic
    };

    public WTFDIGEcliptic Ecliptic => WTFDIGEclipticStrategy != WTFDIGEcliptic.Default ? WTFDIGEclipticStrategy : WTFDIGStrategy == WTFDIGStrat.USBWdZ ? WTFDIGEcliptic.Fixed : WTFDIGEcliptic.Toxic;
}
