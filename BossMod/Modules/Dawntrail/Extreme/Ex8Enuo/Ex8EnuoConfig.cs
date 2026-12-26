namespace BossMod.Dawntrail.Extreme.Ex8Enuo;

[ConfigKey("encounter.ex8enuo")]
[ConfigDisplay(Order = 0x160, Parent = typeof(DawntrailConfig))]
sealed class Ex8EnuoConfig() : ConfigNode()
{
    public enum WTFDIGStrat
    {
        [PropertyDisplay("Hector（双人分摊在斜点）")]
        Hector,

        [PropertyDisplay("魔改版（1L_，双人分摊在正点）")]
        Modified
    }

    public enum WTFDIGIntermission
    {
        [PropertyDisplay("随所选攻略默认")]
        Default,

        [PropertyDisplay("Hector（原配对，同侧最北/最南）")]
        Hector,

        [PropertyDisplay("Snake（1 队西，2 队东）")]
        Snake,

        [PropertyDisplay("A-CW（从正北起顺时针）")]
        ACW
    }

    public enum WTFDIGHunts
    {
        [PropertyDisplay("随所选攻略默认")]
        Default,

        [PropertyDisplay("顺时针接顺时针")]
        CWCW,

        [PropertyDisplay("顺时针接逆时针")]
        CWCCW
    }

    [PropertyDisplay("使用 WTFDIG 攻略站位（wtfdig.info/75/ex8）", tooltip: "为你绘制所选攻略的站位并显示文字提示。需要先分配小队职能。")]
    public bool UseWTFDIG;

    [PropertyDisplay("WTFDIG 攻略", depends: nameof(UseWTFDIG))]
    public WTFDIGStrat WTFDIGStrategy = WTFDIGStrat.Hector;

    [PropertyDisplay("WTFDIG 转场阶段", depends: nameof(UseWTFDIG))]
    public WTFDIGIntermission WTFDIGIntermissionStrategy = WTFDIGIntermission.Default;

    [PropertyDisplay("WTFDIG 无之追踪", depends: nameof(UseWTFDIG))]
    public WTFDIGHunts WTFDIGHuntsStrategy = WTFDIGHunts.Default;

    public WTFDIGIntermission Intermission => WTFDIGIntermissionStrategy != WTFDIGIntermission.Default ? WTFDIGIntermissionStrategy
        : WTFDIGStrategy == WTFDIGStrat.Modified ? WTFDIGIntermission.Snake : WTFDIGIntermission.Hector;
    public bool SecondHuntCCW => WTFDIGHuntsStrategy != WTFDIGHunts.Default ? WTFDIGHuntsStrategy == WTFDIGHunts.CWCCW : WTFDIGStrategy == WTFDIGStrat.Modified;
}
