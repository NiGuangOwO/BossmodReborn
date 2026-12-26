namespace BossMod.Dawntrail.Extreme.Ex1Valigarmanda;

[ConfigKey("encounter.ex1valigarmanda")]
[ConfigDisplay(Order = 0x008, Parent = typeof(DawntrailConfig))]
sealed class Ex1ValigarmandaConfig() : ConfigNode()
{
    [PropertyDisplay("使用 WTFDIG 攻略站位（Hector，wtfdig.info/70/ex1）", tooltip: "为你绘制对应职能的站位并显示文字提示。需要先分配小队职能。")]
    public bool UseWTFDIG;
}
