namespace BossMod.Dawntrail.Extreme.Ex6GuardianArkveld;

[ConfigKey("encounter.ex6guardianarkveld")]
[ConfigDisplay(Order = 0x150, Parent = typeof(DawntrailConfig))]
public class Ex6GuardianArkveldConfig : ConfigNode
{
    public enum LimitCutStrategy
    {
        [PropertyDisplay("Take turns at cardinals (1 W/E)")]
        Circle,
        [PropertyDisplay("Even numbers north, odd numbers south")]
        EvenNorth,
    }

    [PropertyDisplay("使用 WTFDIG 攻略站位（Hector，wtfdig.info/73/ex6）", tooltip: "为你绘制对应职能的站位并显示文字提示。需要先分配小队职能。启用时麻将机制固定采用正点打法。")]
    public bool UseWTFDIG;

    [PropertyDisplay("Limit cut positioning hints")]
    public LimitCutStrategy LimitCutHints = LimitCutStrategy.Circle;

    public LimitCutStrategy LimitCut => UseWTFDIG ? LimitCutStrategy.Circle : LimitCutHints;
}
