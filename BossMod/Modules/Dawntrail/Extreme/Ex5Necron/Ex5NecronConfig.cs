namespace BossMod.Dawntrail.Extreme.Ex5Necron;

[ConfigKey("encounter.ex5necron")]
[ConfigDisplay(Order = 0x148, Parent = typeof(DawntrailConfig))]
sealed class Ex5NecronConfig() : ConfigNode()
{
    public enum WTFDIGMassMacabre
    {
        [PropertyDisplay("常规（1 队西，2 队东）")]
        Normal,

        [PropertyDisplay("近战贪输出（D1/D4 互换，近战踩北侧塔）")]
        Uptime
    }

    [PropertyDisplay("使用 WTFDIG 攻略站位（Hector，wtfdig.info/73/ex5）", tooltip: "为你绘制对应职能的站位并显示文字提示。需要先分配小队职能。")]
    public bool UseWTFDIG;

    [PropertyDisplay("WTFDIG 群体恐慌（MM2）", depends: nameof(UseWTFDIG))]
    public WTFDIGMassMacabre WTFDIGMassMacabreStrategy = WTFDIGMassMacabre.Normal;
}
