namespace BossMod.Dawntrail.Extreme.Ex7Doomtrain;

[ConfigKey("encounter.ex7doomtrain")]
[ConfigDisplay(Order = 0x158, Parent = typeof(DawntrailConfig))]
sealed class Ex7DoomtrainConfig() : ConfigNode()
{
    public enum WTFDIGStrat
    {
        [PropertyDisplay("Hector（美服）")]
        Hector,

        [PropertyDisplay("Game8（日服）")]
        Game8
    }

    public enum WTFDIGIntermission
    {
        [PropertyDisplay("随所选攻略默认")]
        Default,

        [PropertyDisplay("Hector（滑步 30）")]
        Hector,

        [PropertyDisplay("滑步 6")]
        Slide6,

        [PropertyDisplay("固定（治疗和近战无视列车朝向）")]
        Static,

        [PropertyDisplay("Game8")]
        Game8
    }

    public enum WTFDIGArcane
    {
        [PropertyDisplay("随所选攻略默认")]
        Default,

        [PropertyDisplay("常规")]
        Normal,

        [PropertyDisplay("2/6 逃课（无视移动 AOE）")]
        Cheese
    }

    [PropertyDisplay("使用 WTFDIG 攻略站位（wtfdig.info/74/ex7）", tooltip: "为你绘制所选攻略的站位并显示文字提示。需要先分配小队职能。")]
    public bool UseWTFDIG;

    [PropertyDisplay("WTFDIG 攻略", depends: nameof(UseWTFDIG))]
    public WTFDIGStrat WTFDIGStrategy = WTFDIGStrat.Hector;

    [PropertyDisplay("WTFDIG 转场阶段", depends: nameof(UseWTFDIG))]
    public WTFDIGIntermission WTFDIGIntermissionStrategy = WTFDIGIntermission.Default;

    [PropertyDisplay("WTFDIG 魔法阵展开", depends: nameof(UseWTFDIG))]
    public WTFDIGArcane WTFDIGArcaneStrategy = WTFDIGArcane.Default;

    public WTFDIGIntermission Intermission => WTFDIGIntermissionStrategy != WTFDIGIntermission.Default ? WTFDIGIntermissionStrategy
        : WTFDIGStrategy == WTFDIGStrat.Game8 ? WTFDIGIntermission.Game8 : WTFDIGIntermission.Hector;
    public bool ArcaneCheese => WTFDIGArcaneStrategy != WTFDIGArcane.Default ? WTFDIGArcaneStrategy == WTFDIGArcane.Cheese : WTFDIGStrategy == WTFDIGStrat.Game8;
}
