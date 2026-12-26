namespace BossMod.Dawntrail.Savage.M05SDancingGreen;

[ConfigKey("encounter.m05sdancinggreen")]
[ConfigDisplay(Order = 0x100, Parent = typeof(DawntrailConfig))]
public sealed class M05SDancingGreenConfig() : ConfigNode()
{
    public enum WTFDIGStrat
    {
        [PropertyDisplay("Hector（美/欧服）")]
        Hector,
        [PropertyDisplay("Game8/Nukemaru（日服）")]
        Game8,
        [PropertyDisplay("MR（澳服）")]
        MR,
        [PropertyDisplay("Latte")]
        Latte,
        [PropertyDisplay("Toxic Friends")]
        Toxic
    }

    [PropertyDisplay("使用 WTFDIG 攻略站位（wtfdig.info/72/m5s）", tooltip: "为你绘制所选攻略的站位并显示文字提示。需要先分配小队职能。")]
    public bool UseWTFDIG;

    [PropertyDisplay("WTFDIG 攻略", depends: nameof(UseWTFDIG))]
    public WTFDIGStrat WTFDIGStrategy = WTFDIGStrat.Hector;

    [PropertyDisplay("Draw moving exaflare pattern", tooltip: "If disabled the full Ride the Waves exaflare pattern is drawn from the beginning. Otherwise it will move like in normal mode.")]
    public bool MovingExaflares = true;

    [PropertyDisplay("Show all spotlight positions of same order", tooltip: "If enabled all spotlight positions are shown that match your own order.")]
    public bool ShowFromSameOrder = true;
    [PropertyDisplay("Show all spotlight positions of different order", tooltip: "If enabled all spotlight positions are shown that do not match your own order.")]
    public bool ShowFromDifferentOrder = false;

    [PropertyDisplay("Time left before spotlights get drawn")]
    [PropertySlider(0.1f, 34, Speed = 1)]
    public float SpotlightTimer = 34;
}
