namespace BossMod.Dawntrail.Extreme.Ex4Zelenia;

[ConfigKey("encounter.ex4zelenia")]
[ConfigDisplay(Order = 0x140, Parent = typeof(DawntrailConfig))]
public sealed class Ex4ZeleniaConfig() : ConfigNode()
{
    public enum WTFDIGStrat
    {
        [PropertyDisplay("Raidplan（-Wj9 & k9Vc）")]
        Raidplan,

        [PropertyDisplay("Hector")]
        Hector,

        [PropertyDisplay("Mrhappy")]
        Mrhappy,

        [PropertyDisplay("Yukizuri（ST 东，H2 南）")]
        Yukizuri
    }

    public enum WTFDIGWitchHunt
    {
        [PropertyDisplay("随所选攻略默认")]
        Default,

        [PropertyDisplay("T奶先引导")]
        SupportsFirst,

        [PropertyDisplay("DPS 先引导")]
        DPSFirst,

        [PropertyDisplay("DPS 先站内圈")]
        DPSIn
    }

    public enum WTFDIGBloom3
    {
        [PropertyDisplay("随所选攻略默认")]
        Default,

        [PropertyDisplay("相对北（单个内圈格子为新正北）")]
        Relative,

        [PropertyDisplay("颜色分组（真北）")]
        Colors
    }

    public enum WTFDIGEscelonsFall2
    {
        [PropertyDisplay("随所选攻略默认")]
        Default,

        [PropertyDisplay("脑死（八方站位）")]
        Clocks,

        [PropertyDisplay("T奶北，DPS 南")]
        NorthSouth,

        [PropertyDisplay("T奶西，DPS 东")]
        WestEast
    }

    public enum WTFDIGBloom4
    {
        [PropertyDisplay("随所选攻略默认")]
        Default,

        [PropertyDisplay("相对北（四个空格子为新正南）")]
        Relative,

        [PropertyDisplay("真北")]
        TrueNorth
    }

    public enum WTFDIGBloom6
    {
        [PropertyDisplay("随所选攻略默认")]
        Default,

        [PropertyDisplay("坦克 3 段极限技")]
        TankLB3,

        [PropertyDisplay("1 队北，2 队南")]
        NorthSouth,

        [PropertyDisplay("1 队西，2 队东")]
        WestEast
    }

    [PropertyDisplay("使用 WTFDIG 攻略站位（wtfdig.info/72/ex4）", tooltip: "为你绘制所选攻略的站位并显示文字提示。需要先分配小队职能。")]
    public bool UseWTFDIG;

    [PropertyDisplay("WTFDIG 攻略", depends: nameof(UseWTFDIG))]
    public WTFDIGStrat WTFDIGStrategy = WTFDIGStrat.Raidplan;

    [PropertyDisplay("WTFDIG 凌空错 1/3", depends: nameof(UseWTFDIG))]
    public WTFDIGWitchHunt WTFDIGWitchHuntStrategy = WTFDIGWitchHunt.Default;

    [PropertyDisplay("WTFDIG 魔法阵展开·三式", depends: nameof(UseWTFDIG))]
    public WTFDIGBloom3 WTFDIGBloom3Strategy = WTFDIGBloom3.Default;

    [PropertyDisplay("WTFDIG 凌空错 2", depends: nameof(UseWTFDIG))]
    public WTFDIGEscelonsFall2 WTFDIGEscelonsFall2Strategy = WTFDIGEscelonsFall2.Default;

    [PropertyDisplay("WTFDIG 魔法阵展开·四式", depends: nameof(UseWTFDIG))]
    public WTFDIGBloom4 WTFDIGBloom4Strategy = WTFDIGBloom4.Default;

    [PropertyDisplay("WTFDIG 魔法阵展开·六式", depends: nameof(UseWTFDIG))]
    public WTFDIGBloom6 WTFDIGBloom6Strategy = WTFDIGBloom6.Default;

    [PropertyDisplay("Dangerous rose tile color:")]
    [AllowTransparency]
    public Color RoseTileColor = new(0x80008080);

    public WTFDIGWitchHunt WitchHunt => WTFDIGWitchHuntStrategy != WTFDIGWitchHunt.Default ? WTFDIGWitchHuntStrategy
        : WTFDIGStrategy == WTFDIGStrat.Hector ? WTFDIGWitchHunt.DPSIn : WTFDIGWitchHunt.SupportsFirst;
    public WTFDIGBloom3 Bloom3 => WTFDIGBloom3Strategy != WTFDIGBloom3.Default ? WTFDIGBloom3Strategy
        : WTFDIGStrategy is WTFDIGStrat.Raidplan or WTFDIGStrat.Hector ? WTFDIGBloom3.Relative : WTFDIGBloom3.Colors;
    public WTFDIGEscelonsFall2 EscelonsFall2 => WTFDIGEscelonsFall2Strategy != WTFDIGEscelonsFall2.Default ? WTFDIGEscelonsFall2Strategy
        : WTFDIGStrategy is WTFDIGStrat.Raidplan or WTFDIGStrat.Yukizuri ? WTFDIGEscelonsFall2.NorthSouth : WTFDIGEscelonsFall2.WestEast;
    public WTFDIGBloom4 Bloom4 => WTFDIGBloom4Strategy != WTFDIGBloom4.Default ? WTFDIGBloom4Strategy
        : WTFDIGStrategy == WTFDIGStrat.Hector ? WTFDIGBloom4.TrueNorth : WTFDIGBloom4.Relative;
    public WTFDIGBloom6 Bloom6 => WTFDIGBloom6Strategy != WTFDIGBloom6.Default ? WTFDIGBloom6Strategy : WTFDIGStrategy switch
    {
        WTFDIGStrat.Raidplan => WTFDIGBloom6.TankLB3,
        WTFDIGStrat.Hector => WTFDIGBloom6.WestEast,
        _ => WTFDIGBloom6.NorthSouth
    };
}
