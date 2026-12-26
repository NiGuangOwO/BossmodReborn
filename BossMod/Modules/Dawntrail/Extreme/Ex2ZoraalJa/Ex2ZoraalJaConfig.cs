namespace BossMod.Dawntrail.Extreme.Ex2ZoraalJa;

[ConfigKey("encounter.ex2zoraalja")]
[ConfigDisplay(Order = 0x00C, Parent = typeof(DawntrailConfig))]
sealed class Ex2ZoraalJaConfig() : ConfigNode()
{
    [PropertyDisplay("使用 WTFDIG 攻略站位（Conga/Hector，wtfdig.info/70/ex2）", tooltip: "为你绘制对应职能的站位并显示文字提示。需要先分配小队职能。")]
    public bool UseWTFDIG;
}
