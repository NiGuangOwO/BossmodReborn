namespace BossMod.Dawntrail.Savage.M08SHowlingBlade;

[ConfigKey("encounter.m08showlingblade")]
[ConfigDisplay(Order = 0x130, Parent = typeof(DawntrailConfig))]
public sealed class M08SHowlingBladeConfig() : ConfigNode()
{
    public enum WTFDIGStrat
    {
        [PropertyDisplay("Pastebin + Rinon（美服）")]
        PastebinRinon,
        [PropertyDisplay("Pastebin")]
        Pastebin,
        [PropertyDisplay("84d + DOG（欧服）")]
        Dog,
        [PropertyDisplay("Toxic Friends")]
        Toxic
    }

    public enum WTFDIGDecay
    {
        [PropertyDisplay("随所选攻略默认")]
        Default,
        [PropertyDisplay("Fering（美服）")]
        Fering,
        [PropertyDisplay("Toxic Friends（欧服）")]
        Toxic
    }

    public enum WTFDIGTerrestrial
    {
        [PropertyDisplay("随所选攻略默认")]
        Default,
        [PropertyDisplay("八方站位（美服）")]
        Clock,
        [PropertyDisplay("Toxic Friends")]
        Toxic,
        [PropertyDisplay("DN")]
        DN,
        [PropertyDisplay("Full Rinon（欧服）")]
        FullRinon,
        [PropertyDisplay("Half Rinon")]
        HalfRinon
    }

    public enum WTFDIGMoonlight
    {
        [PropertyDisplay("随所选攻略默认")]
        Default,
        [PropertyDisplay("Quad（美/欧服）")]
        Quad,
        [PropertyDisplay("Toxic Friends")]
        Toxic
    }

    public enum WTFDIGTwofold
    {
        [PropertyDisplay("随所选攻略默认")]
        Default,
        [PropertyDisplay("原版")]
        Original,
        [PropertyDisplay("法系东南（欧服）")]
        CasterSE
    }

    public enum WTFDIGLament
    {
        [PropertyDisplay("随所选攻略默认")]
        Default,
        [PropertyDisplay("Rinon（美服）")]
        Rinon,
        [PropertyDisplay("Toxic Friends（欧服）")]
        Toxic
    }

    public enum WTFDIGLastRay
    {
        [PropertyDisplay("随所选攻略默认")]
        Default,
        [PropertyDisplay("Rinon（美服）")]
        Rinon,
        [PropertyDisplay("Toxic Friends（欧服）")]
        Toxic
    }

    [PropertyDisplay("使用 WTFDIG 攻略站位（wtfdig.info/72/m8s）", tooltip: "为你绘制所选攻略的站位并显示文字提示。需要先分配小队职能。")]
    public bool UseWTFDIG;

    [PropertyDisplay("WTFDIG 攻略", depends: nameof(UseWTFDIG))]
    public WTFDIGStrat WTFDIGStrategy = WTFDIGStrat.PastebinRinon;

    [PropertyDisplay("WTFDIG 千年风化", depends: nameof(UseWTFDIG))]
    public WTFDIGDecay WTFDIGDecayStrategy = WTFDIGDecay.Default;

    [PropertyDisplay("WTFDIG 大地之怒", depends: nameof(UseWTFDIG))]
    public WTFDIGTerrestrial WTFDIGTerrestrialStrategy = WTFDIGTerrestrial.Default;

    [PropertyDisplay("WTFDIG 幻狼召唤", depends: nameof(UseWTFDIG))]
    public WTFDIGMoonlight WTFDIGMoonlightStrategy = WTFDIGMoonlight.Default;

    [PropertyDisplay("WTFDIG 双牙暴风击", depends: nameof(UseWTFDIG))]
    public WTFDIGTwofold WTFDIGTwofoldStrategy = WTFDIGTwofold.Default;

    [PropertyDisplay("WTFDIG 独狼的诅咒", depends: nameof(UseWTFDIG))]
    public WTFDIGLament WTFDIGLamentStrategy = WTFDIGLament.Default;

    [PropertyDisplay("WTFDIG 魔光 4", depends: nameof(UseWTFDIG))]
    public WTFDIGLastRay WTFDIGLastRayStrategy = WTFDIGLastRay.Default;

    public WTFDIGDecay Decay => WTFDIGDecayStrategy != WTFDIGDecay.Default ? WTFDIGDecayStrategy : WTFDIGStrategy is WTFDIGStrat.PastebinRinon or WTFDIGStrat.Pastebin ? WTFDIGDecay.Fering : WTFDIGDecay.Toxic;

    public WTFDIGTerrestrial Terrestrial => WTFDIGTerrestrialStrategy != WTFDIGTerrestrial.Default ? WTFDIGTerrestrialStrategy : WTFDIGStrategy switch
    {
        WTFDIGStrat.Dog => WTFDIGTerrestrial.FullRinon,
        WTFDIGStrat.Toxic => WTFDIGTerrestrial.Toxic,
        _ => WTFDIGTerrestrial.Clock
    };

    public WTFDIGMoonlight Moonlight => WTFDIGMoonlightStrategy != WTFDIGMoonlight.Default ? WTFDIGMoonlightStrategy : WTFDIGStrategy is WTFDIGStrat.Toxic ? WTFDIGMoonlight.Toxic : WTFDIGMoonlight.Quad;

    public WTFDIGTwofold Twofold => WTFDIGTwofoldStrategy != WTFDIGTwofold.Default ? WTFDIGTwofoldStrategy : WTFDIGStrategy is WTFDIGStrat.PastebinRinon ? WTFDIGTwofold.Original : WTFDIGTwofold.CasterSE;

    public WTFDIGLament Lament => WTFDIGLamentStrategy != WTFDIGLament.Default ? WTFDIGLamentStrategy : WTFDIGStrategy is WTFDIGStrat.PastebinRinon ? WTFDIGLament.Rinon : WTFDIGLament.Toxic;

    public WTFDIGLastRay LastRay => WTFDIGLastRayStrategy != WTFDIGLastRay.Default ? WTFDIGLastRayStrategy : WTFDIGStrategy is WTFDIGStrat.PastebinRinon ? WTFDIGLastRay.Rinon : WTFDIGLastRay.Toxic;

    [PropertyDisplay("Show platform numbers")]
    public bool ShowPlatformNumbers = true;

    [PropertyDisplay("Platform number colors:")]
    [AllowTransparency]
    public Color[] PlatformNumberColors = [new(0xffffffff), new(0xffffffff), new(0xffffffff), new(0xffffffff), new(0xffffffff)];

    [PropertyDisplay("Platform number font size")]
    [PropertySlider(0.1f, 100, Speed = 1)]
    public float PlatformNumberFontSize = 22;

    public enum ReignStrategy
    {
        [PropertyDisplay("Show both safespots for current role")]
        Any,
        [PropertyDisplay("Assume G1 left, G2 right when looking at boss from arena center")]
        Standard,
        [PropertyDisplay("Assume G1 right, G2 left when looking at boss from arena center")]
        Inverse,
        [PropertyDisplay("None")]
        Disabled
    }

    [PropertyDisplay("Revolutionary/Eminent Reign positioning hints")]
    public ReignStrategy ReignHints = ReignStrategy.Standard;

    [PropertyDisplay("Show Rinon/Toxic Friends tower spots for Lone Wolf's Lament")]
    public bool LoneWolfsLamentHints = true;
}
